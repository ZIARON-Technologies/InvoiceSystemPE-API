using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using Microsoft.EntityFrameworkCore;
using System.Data;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>Aplica pagos serializando los cambios de una misma cuenta en SQL Server.</summary>
public sealed class PaymentApplicationRepository(AppDbContext db) : IPaymentApplicationRepository
{
    /// <summary>Aplica una propuesta gratuita aceptada sin registrar un pago.</summary>
#pragma warning disable S3776
    public async Task<SubscriptionPeriod> ApplyFreeProposalAsync(int accountId, Guid orderId, Guid ownerId, DateTime nowUtc, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message021);
        }

        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken) : null;
        var account = db.Database.IsSqlServer()
            ? await db.Accounts.FromSql($"SELECT * FROM [Platform].[Account] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {accountId}").SingleOrDefaultAsync(cancellationToken)
            : await db.Accounts.SingleOrDefaultAsync(x => x.Id == accountId, cancellationToken);
        var user = await db.UserAccounts.Where(x => x.AccountId == accountId && x.IsOwner && x.User.PublicId == ownerId && x.User.Active).Select(x => x.User).FirstOrDefaultAsync(cancellationToken);
        var order = await db.Set<SubscriptionOrder>().AsNoTracking().Include(x => x.CustomProposal).ThenInclude(x => x.Request).FirstOrDefaultAsync(x => x.PublicId == orderId && x.AccountId == accountId, cancellationToken);
        if (account is not { Active: true } || user is null || order is null || order.CustomProposal?.AcceptedBy != ownerId)
        {
            return null;
        }

        var previous = await db.Set<SubscriptionPeriod>().FirstOrDefaultAsync(x => x.ChangeOrderWithoutChargeId == order.Id && x.AccountId == accountId, cancellationToken);
        if (previous is not null)
        {
            return previous;
        }

        var current = await db.Subscriptions.Include(x => x.SubscriptionPeriod).Where(x => x.AccountId == accountId && x.StartDate <= nowUtc).OrderByDescending(x => x.StartDate).ThenByDescending(x => x.Id).FirstOrDefaultAsync(cancellationToken);
        if (order.Amount != 0 || !CustomOrderValidator.Matches(order, ownerId, nowUtc, true) || current is null
            || !Enum.TryParse<BillingCycle>(order.Cycle, out var cycle) || !Enum.IsDefined(cycle)
            || await db.Set<TransferVoucher>().AnyAsync(x => x.AccountId == accountId && x.ReviewPending, cancellationToken)
            || await db.Set<PaymentAttempt>().AnyAsync(x => x.Status != PaymentAttemptStatus.ClosedWithoutPayment && x.Order.AccountId == accountId && !db.Set<VerifiedPayment>().Any(p => p.PaymentAttemptId == x.Id && db.Set<SubscriptionPeriod>().Any(pc => pc.VerifiedPaymentId == p.Id)), cancellationToken))
        {
            return null;
        }

        DateTime start;
        if (order.SourcePeriodId is null)
        {
            if (current.Status != SubscriptionStatus.Test || await db.Subscriptions.AnyAsync(x => x.AccountId == accountId && x.Status == SubscriptionStatus.Active && (x.EndDate == null || x.EndDate > nowUtc), cancellationToken))
            {
                return null;
            }

            start = nowUtc;
        }
        else
        {
            var source = current.SubscriptionPeriod;
            if (current.Status != SubscriptionStatus.Active || source is null || source.Id != order.SourcePeriodId || source.BlockedByPayment
                || source.Start > nowUtc || source.End <= nowUtc || current.StartDate != source.Start || current.EndDate != source.End
                || !CustomOrderValidator.MatchesWithPeriod(order, source)
                || order.ChangeOnFinish == false && (order.ProposedStart is null || order.ProposedStart > nowUtc)
                || await db.Subscriptions.AnyAsync(x => x.AccountId == accountId && x.StartDate > source.Start, cancellationToken))
            {
                return null;
            }

            if (order.ChangeOnFinish == false && await new SubscriptionRepository(db).ObservedCreditAsync(accountId, source.Id, cancellationToken))
            {
                return null;
            }

            start = order.ChangeOnFinish == true ? source.End : order.ProposedStart.Value;
            if (order.ChangeOnFinish == false)
            {
                current.EndDate = start;
            }
        }

        DateTime end;
        if (order.ChangeOnFinish == false)
        {
            end = order.ProposedEnd.Value;
        }
        else
        {
            end = cycle == BillingCycle.Monthly ? start.AddMonths(1) : start.AddYears(1);
        }
        var subscription = new Subscription { AccountId = accountId, PlanId = order.PlanId, Status = SubscriptionStatus.Active, StartDate = start, EndDate = end };
        var period = new SubscriptionPeriod { AccountId = accountId, CustomProposalId = order.CustomProposalId, ChangeOrderWithoutChargeId = order.Id, Subscription = subscription, PlanCode = order.PlanCode, PlanName = order.PlanName, Cycle = cycle, Amount = 0, ValueForCredit = order.ChangeOnFinish == false ? order.ProposedCost : 0, CycleReferencePrice = order.ChangeOnFinish == false ? order.ProposedPeriodPrice : 0, Currency = order.CustomProposal.Currency, MaxCompanies = order.MaxCompanies, MaxUsers = order.MaxUsers, MaxMonthlyDocuments = order.MaxMonthlyDocuments, AllowsApi = order.AllowsApi, Start = start, End = end };
        db.Set<SubscriptionPeriod>().Add(period);
        db.Audits.Add(new AuditLog { AccountId = accountId, UserId = user.Id, Action = "subscription.custom-plan.apply-free", Entity = nameof(SubscriptionOrder), EntityId = order.PublicId.ToString(), Date = nowUtc });
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return period;
    }

    /// <summary>Activa de forma idempotente una orden cuyo cupón cubre el importe íntegro.</summary>
#pragma warning disable S3776
    public async Task<SubscriptionPeriod> ApplyCouponWithoutChargeAsync(int accountId, Guid orderId, Guid ownerId, DateTime nowUtc, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message022);
        }

        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken) : null;
        var account = db.Database.IsSqlServer()
            ? await db.Accounts.FromSql($"SELECT * FROM [Platform].[Account] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {accountId}").SingleOrDefaultAsync(cancellationToken)
            : await db.Accounts.SingleOrDefaultAsync(x => x.Id == accountId, cancellationToken);
        var user = await db.UserAccounts.Where(x => x.AccountId == accountId && x.IsOwner && x.User.PublicId == ownerId && x.User.Active).Select(x => x.User).FirstOrDefaultAsync(cancellationToken);
        var order = await db.Set<SubscriptionOrder>().AsNoTracking().FirstOrDefaultAsync(x => x.PublicId == orderId && x.AccountId == accountId, cancellationToken);
        if (account is not { Active: true } || user is null || order is null)
        {
            return null;
        }

        var previous = await db.Set<SubscriptionPeriod>().FirstOrDefaultAsync(x => x.ChangeOrderWithoutChargeId == order.Id && x.AccountId == accountId, cancellationToken);
        if (previous is not null)
        {
            return previous;
        }

        var redemption = await db.Set<CouponRedemption>().FirstOrDefaultAsync(x => x.OrderId == order.Id && x.AccountId == accountId, cancellationToken);
        if (redemption is null)
        {
            return null;
        }

        var coupon = db.Database.IsSqlServer()
            ? await db.Set<PromoCoupon>().FromSql($"SELECT * FROM [Platform].[PromoCoupon] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {redemption.CouponId}").AsNoTracking().SingleOrDefaultAsync(cancellationToken)
            : await db.Set<PromoCoupon>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == redemption.CouponId, cancellationToken);
        var plan = await db.Plans.AsNoTracking().FirstOrDefaultAsync(x => x.Id == order.PlanId && x.Active, cancellationToken);
        var current = await db.Subscriptions.AsNoTracking().Where(x => x.AccountId == accountId).OrderByDescending(x => x.StartDate).ThenByDescending(x => x.Id).FirstOrDefaultAsync(cancellationToken);
        if (order.Amount != 0 || order.SourcePeriodId is not null || redemption.Status != CouponRedemptionStatus.Reserved || redemption.ReservationExpiresAt is null || redemption.ReservationExpiresAt <= nowUtc
            || coupon is not { Active: true } || (coupon.AccountId is not null && coupon.AccountId != accountId) || (coupon.PlanId is not null && coupon.PlanId != order.PlanId)
            || plan is null || plan.Code != order.PlanCode || plan.MaxCompanies != order.MaxCompanies || plan.MaxUsers != order.MaxUsers
            || plan.MaxMonthlyDocuments != order.MaxMonthlyDocuments || plan.AllowsApi != order.AllowsApi
            || !Enum.TryParse<BillingCycle>(order.Cycle, out var cycle) || !Enum.IsDefined(cycle)
            || (cycle == BillingCycle.Monthly ? plan.MonthlyPrice : plan.AnnualPrice) != redemption.Discount
            || current?.Status != SubscriptionStatus.Test
            || await db.Set<TransferVoucher>().AnyAsync(x => x.AccountId == accountId && x.ReviewPending, cancellationToken)
            || await db.Set<PaymentAttempt>().AnyAsync(x => x.Status != PaymentAttemptStatus.ClosedWithoutPayment && x.Order.AccountId == accountId && !db.Set<VerifiedPayment>().Any(p => p.PaymentAttemptId == x.Id && db.Set<SubscriptionPeriod>().Any(pc => pc.VerifiedPaymentId == p.Id)), cancellationToken))
        {
            return null;
        }

        var end = cycle == BillingCycle.Monthly ? nowUtc.AddMonths(1) : nowUtc.AddYears(1);
        var subscription = new Subscription { AccountId = accountId, PlanId = order.PlanId, Status = SubscriptionStatus.Active, StartDate = nowUtc, EndDate = end };
        var period = new SubscriptionPeriod { AccountId = accountId, CustomProposalId = order.CustomProposalId, ChangeOrderWithoutChargeId = order.Id, Subscription = subscription, PlanCode = order.PlanCode, PlanName = order.PlanName, Cycle = cycle, Amount = 0, ValueForCredit = 0, CycleReferencePrice = redemption.Discount, Currency = "PEN", MaxCompanies = order.MaxCompanies, MaxUsers = order.MaxUsers, MaxMonthlyDocuments = order.MaxMonthlyDocuments, AllowsApi = order.AllowsApi, Start = nowUtc, End = end };
        redemption.Status = CouponRedemptionStatus.Applied;
        db.Set<SubscriptionPeriod>().Add(period);
        db.Audits.Add(new AuditLog { AccountId = accountId, UserId = user.Id, Action = "subscription.coupon.apply", Entity = nameof(SubscriptionOrder), EntityId = order.PublicId.ToString(), Date = nowUtc });
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return period;
    }

    /// <summary>Aplica de forma idempotente un cambio aceptado cuyo importe sea cero.</summary>
#pragma warning disable S3776
    public async Task<SubscriptionPeriod> ApplyChangeWithoutChargeAsync(int accountId, Guid orderId, Guid ownerId, DateTime nowUtc, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message023);
        }

        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken) : null;
        var account = db.Database.IsSqlServer()
            ? await db.Accounts.FromSql($"SELECT * FROM [Platform].[Account] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {accountId}").SingleOrDefaultAsync(cancellationToken)
            : await db.Accounts.SingleOrDefaultAsync(x => x.Id == accountId, cancellationToken);
        var user = await db.UserAccounts.Where(x => x.AccountId == accountId && x.IsOwner && x.User.PublicId == ownerId && x.User.Active).Select(x => x.User).FirstOrDefaultAsync(cancellationToken);
        var order = await db.Set<SubscriptionOrder>().AsNoTracking().FirstOrDefaultAsync(x => x.PublicId == orderId && x.AccountId == accountId, cancellationToken);
        if (account is not { Active: true } || user is null || order is null)
        {
            return null;
        }

        var previous = await db.Set<SubscriptionPeriod>().FirstOrDefaultAsync(x => x.ChangeOrderWithoutChargeId == order.Id && x.AccountId == accountId, cancellationToken);
        if (previous is not null)
        {
            return previous;
        }

        var source = await db.Set<SubscriptionPeriod>().Include(x => x.Subscription).FirstOrDefaultAsync(x => x.Id == order.SourcePeriodId && x.AccountId == accountId, cancellationToken);
        var plan = await db.Plans.AsNoTracking().FirstOrDefaultAsync(x => x.Id == order.PlanId && x.Active, cancellationToken);
        if (order.ChangeOnFinish == true)
        {
            if (order.Amount != 0 || order.ChangeAcceptedBy != ownerId || order.ChangeAcceptedAt is null || order.ChangeAcceptedAt > nowUtc
                || order.QuoteExpiresAt is null || order.QuoteExpiresAt <= nowUtc || order.ProposedStart is null || order.ProposedEnd is null
                || source is null || source.BlockedByPayment || source.Subscription.Status != SubscriptionStatus.Active || source.Subscription.StartDate != source.Start
                || source.Subscription.EndDate != source.End || source.End <= nowUtc || order.ProposedStart != source.End
                || plan is null || plan.Code != source.PlanCode || plan.Code != order.PlanCode || plan.Name != order.PlanName
                || plan.MaxCompanies != order.MaxCompanies || plan.MaxUsers != order.MaxUsers || plan.MaxMonthlyDocuments != order.MaxMonthlyDocuments || plan.AllowsApi != order.AllowsApi
                || !Enum.TryParse<BillingCycle>(order.Cycle, out var renewalCycle) || !Enum.IsDefined(renewalCycle) || renewalCycle != source.Cycle
                || order.ProposedEnd != (renewalCycle == BillingCycle.Monthly ? source.End.AddMonths(1) : source.End.AddYears(1))
                || await db.Subscriptions.AnyAsync(x => x.AccountId == accountId && x.StartDate > source.Start, cancellationToken)
                || await db.Set<TransferVoucher>().AnyAsync(x => x.AccountId == accountId && x.ReviewPending, cancellationToken)
                || await db.Set<PaymentAttempt>().AnyAsync(x => x.Status != PaymentAttemptStatus.ClosedWithoutPayment && x.Order.AccountId == accountId && !db.Set<VerifiedPayment>().Any(p => p.PaymentAttemptId == x.Id && db.Set<SubscriptionPeriod>().Any(pc => pc.VerifiedPaymentId == p.Id)), cancellationToken))
            {
                return null;
            }

            var price = renewalCycle == BillingCycle.Monthly ? plan.MonthlyPrice : plan.AnnualPrice;
            var promotion = await new CouponRepository(db).GetPeriodPromotionAsync(accountId, source.Id, cancellationToken);
            if (price <= 0 || promotion is null || order.ProposedPeriodPrice != price || order.ProposedCost != price || order.ProposedCredit != 0
                || order.PromoDiscount != price || CouponDiscountCalculation.CalculatePeriod(promotion.Percentage, promotion.DurationDays, promotion.DurationMonths, price, promotion.StartUtc, source.End, order.ProposedEnd.Value).Discount != price)
            {
                return null;
            }

            var renewedSubscription = new Subscription { AccountId = accountId, PlanId = order.PlanId, Status = SubscriptionStatus.Active, StartDate = source.End, EndDate = order.ProposedEnd.Value };
            var renewal = new SubscriptionPeriod { AccountId = accountId, CustomProposalId = order.CustomProposalId, ChangeOrderWithoutChargeId = order.Id, Subscription = renewedSubscription, PlanCode = order.PlanCode, PlanName = order.PlanName, Cycle = renewalCycle, Amount = 0, ValueForCredit = 0, CycleReferencePrice = price, Currency = "PEN", MaxCompanies = order.MaxCompanies, MaxUsers = order.MaxUsers, MaxMonthlyDocuments = order.MaxMonthlyDocuments, AllowsApi = order.AllowsApi, Start = source.End, End = order.ProposedEnd.Value };
            db.Set<SubscriptionPeriod>().Add(renewal);
            db.Audits.Add(new AuditLog { AccountId = accountId, UserId = user.Id, Action = "subscription.renewal.without-charge", Entity = nameof(SubscriptionOrder), EntityId = order.PublicId.ToString(), Date = nowUtc });
            await db.SaveChangesAsync(cancellationToken);
            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }

            return renewal;
        }

        if (order.Amount != 0 || order.ChangeOnFinish != false || order.ChangeAcceptedBy != ownerId || order.ChangeAcceptedAt is null
            || order.QuoteExpiresAt is null || order.QuoteExpiresAt <= nowUtc || order.ProposedStart is null || order.ProposedEnd is null
            || source is null || source.BlockedByPayment || source.Subscription.Status != SubscriptionStatus.Active
            || source.Subscription.StartDate != source.Start || source.Subscription.EndDate != source.End
            || order.ProposedStart < source.Start || order.ProposedStart > nowUtc || order.ProposedEnd != source.End || source.End <= nowUtc
            || plan is null || plan.Code != order.PlanCode || plan.Name != order.PlanName || plan.MaxCompanies != order.MaxCompanies
            || plan.MaxUsers != order.MaxUsers || plan.MaxMonthlyDocuments != order.MaxMonthlyDocuments || plan.AllowsApi != order.AllowsApi
            || !Enum.TryParse<BillingCycle>(order.Cycle, out var cycle) || !Enum.IsDefined(cycle) || cycle != source.Cycle
            || (cycle == BillingCycle.Monthly ? plan.MonthlyPrice : plan.AnnualPrice) != order.ProposedPeriodPrice
            || await db.Subscriptions.AnyAsync(x => x.AccountId == accountId && x.StartDate > source.Start, cancellationToken)
            || await db.Set<TransferVoucher>().AnyAsync(x => x.AccountId == accountId && x.ReviewPending, cancellationToken)
            || await db.Set<PaymentAttempt>().AnyAsync(x => x.Status != PaymentAttemptStatus.ClosedWithoutPayment && x.Order.AccountId == accountId && !db.Set<VerifiedPayment>().Any(p => p.PaymentAttemptId == x.Id && db.Set<SubscriptionPeriod>().Any(pc => pc.VerifiedPaymentId == p.Id)), cancellationToken))
        {
            return null;
        }

        if (await new SubscriptionRepository(db).ObservedCreditAsync(accountId, source.Id, cancellationToken))
        {
            return null;
        }

        var proportion = (decimal)(source.End - order.ProposedStart.Value).Ticks / (source.End - source.Start).Ticks;
        var credit = decimal.Round((source.ValueForCredit ?? source.Amount) * proportion, 2, MidpointRounding.AwayFromZero);
        var cost = decimal.Round(order.ProposedPeriodPrice.Value * proportion, 2, MidpointRounding.AwayFromZero);
        if (credit > cost || order.ProposedCredit != credit || order.ProposedCost != cost || cost - credit != 0)
        {
            return null;
        }

        var start = order.ProposedStart.Value;
        source.Subscription.EndDate = start;
        var subscription = new Subscription { AccountId = accountId, PlanId = order.PlanId, Status = SubscriptionStatus.Active, StartDate = start, EndDate = source.End };
        var period = new SubscriptionPeriod { AccountId = accountId, CustomProposalId = order.CustomProposalId, ChangeOrderWithoutChargeId = order.Id, Subscription = subscription, PlanCode = order.PlanCode, PlanName = order.PlanName, Cycle = cycle, Amount = 0, ValueForCredit = cost, CycleReferencePrice = order.ProposedPeriodPrice, Currency = "PEN", MaxCompanies = order.MaxCompanies, MaxUsers = order.MaxUsers, MaxMonthlyDocuments = order.MaxMonthlyDocuments, AllowsApi = order.AllowsApi, Start = start, End = source.End };
        db.Set<SubscriptionPeriod>().Add(period);
        db.Audits.Add(new AuditLog { AccountId = accountId, UserId = user.Id, Action = "subscription.change.without-charge", Entity = nameof(SubscriptionOrder), EntityId = order.PublicId.ToString(), Date = nowUtc });
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return period;
    }

    /// <summary>Aplica un pago verificado a un cambio aceptado o lo deja para conciliación.</summary>
#pragma warning disable S3776
    public async Task<SubscriptionPeriod> ApplyChangeAsync(int accountId, long paymentId, DateTime nowUtc, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message024);
        }

        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken) : null;
        var account = db.Database.IsSqlServer()
            ? await db.Accounts.FromSql($"SELECT * FROM [Platform].[Account] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {accountId}").SingleOrDefaultAsync(cancellationToken)
            : await db.Accounts.SingleOrDefaultAsync(x => x.Id == accountId, cancellationToken);
        if (account is not { Active: true })
        {
            return null;
        }

        var previous = await db.Set<SubscriptionPeriod>().FirstOrDefaultAsync(x => x.VerifiedPaymentId == paymentId && x.AccountId == accountId, cancellationToken);
        if (previous is not null)
        {
            return previous;
        }

        var payment = await db.Set<VerifiedPayment>().AsNoTracking().Include(x => x.PaymentAttempt).ThenInclude(x => x.Order).ThenInclude(x => x.CustomProposal).ThenInclude(x => x.Request)
            .FirstOrDefaultAsync(x => x.Id == paymentId && x.PaymentAttempt.Order.AccountId == accountId, cancellationToken);
        var order = payment?.PaymentAttempt?.Order;
        if (order?.CustomProposalId is not null && (payment.PaymentAttempt.AcceptedBy is null || payment.PaymentAttempt.AcceptedAt is null || !CustomOrderValidator.Matches(order, payment.PaymentAttempt.AcceptedBy.Value, payment.PaymentAttempt.AcceptedAt.Value))
            || order?.SourcePeriodId is null || order.ChangeOnFinish is null || order.ChangeAcceptedBy is null || order.ChangeAcceptedAt is null
            || order.QuoteExpiresAt is null || order.ChangeAcceptedAt >= order.QuoteExpiresAt || payment.PaymentAttempt.AcceptedAt is null
            || payment.PaymentAttempt.AcceptedAt >= order.QuoteExpiresAt || payment.PaymentAttempt.AcceptedAt < order.ChangeAcceptedAt || payment.PaymentAttempt.AcceptedBy != order.ChangeAcceptedBy
            || payment.RequiredReview || payment.DisputeDetected || payment.ReversalDetected || payment.ReturnedCents != 0
            || payment.Amount != order.Amount || payment.Amount <= 0 || payment.Currency != "PEN" || order.ProposedStart is null || order.ProposedEnd is null
            || order.ProposedStart >= order.ProposedEnd || !Enum.TryParse<BillingCycle>(order.Cycle, out var cycle) || !Enum.IsDefined(cycle))
        {
            return null;
        }

        var source = await db.Set<SubscriptionPeriod>().Include(x => x.Subscription).Include(x => x.CustomProposal).ThenInclude(x => x.Request)
            .FirstOrDefaultAsync(x => x.Id == order.SourcePeriodId && x.AccountId == accountId, cancellationToken);
        if (source is null || source.BlockedByPayment || source.Subscription.Status != SubscriptionStatus.Active
            || order.CustomProposalId is not null && !CustomOrderValidator.MatchesWithPeriod(order, source)
            || source.Subscription.StartDate != source.Start || source.Subscription.EndDate != source.End
            || await db.Subscriptions.AnyAsync(x => x.AccountId == accountId && x.StartDate > source.Start, cancellationToken))
        {
            return null;
        }

        if (order.ChangeOnFinish == false && await new SubscriptionRepository(db).ObservedCreditAsync(accountId, source.Id, cancellationToken))
        {
            return null;
        }

        var periodProposalId = order.CustomProposalId;
        if (payment.PaymentAttempt.Method == PaymentAttemptMethod.RecurringCharge && source.CustomProposalId is not null)
        {
            var customReservation = await db.Set<RenewalReservation>().AsNoTracking().Include(x => x.RenewalAuthorization)
                .FirstOrDefaultAsync(x => x.PaymentAttemptId == payment.PaymentAttempt.Id && x.SourcePeriodId == source.Id && x.AccountId == accountId, cancellationToken);
            var authorization = customReservation?.RenewalAuthorization;
            var price = authorization is null ? null : CustomRenewalTerms.Price(source, authorization.AcceptedBy);
            if (authorization is null || authorization.AccountId != accountId || authorization.SubscriptionPeriodId != source.Id || authorization.AcceptedBy != payment.PaymentAttempt.AcceptedBy
                || price is null || price != customReservation.PeriodPrice || customReservation.Amount != payment.Amount || price - customReservation.Discount != payment.Amount
                || payment.Amount > authorization.MaxAmount || authorization.PlanCode != source.PlanCode || authorization.Cycle != source.Cycle || authorization.Currency != source.Currency
                || customReservation.Discount != order.PromoDiscount || order.ProposedPeriodPrice != price || order.ProposedCost != price
                || customReservation.ProposedStart != order.ProposedStart || customReservation.ProposedEnd != order.ProposedEnd
                || order.ChangeOnFinish != true || order.PlanId != source.Subscription.PlanId || order.PlanCode != source.PlanCode || order.PlanName != source.PlanName
                || cycle != source.Cycle || payment.Currency != source.Currency || order.MaxCompanies != source.MaxCompanies || order.MaxUsers != source.MaxUsers
                || order.MaxMonthlyDocuments != source.MaxMonthlyDocuments || order.AllowsApi != source.AllowsApi)
            {
                return null;
            }

            periodProposalId = source.CustomProposalId;
        }

        var start = order.ProposedStart.Value;
        var end = order.ProposedEnd.Value;
        if (order.ChangeOnFinish == true ? start != source.End || nowUtc > start : start < source.Start || start > nowUtc || start >= source.End || end != source.End || nowUtc >= end)
        {
            return null;
        }

        if (order.ChangeOnFinish == false)
        {
            source.Subscription.EndDate = start;
        }

        var subscription = new Subscription { AccountId = accountId, PlanId = order.PlanId, Status = SubscriptionStatus.Active, StartDate = start, EndDate = end };
        var period = new SubscriptionPeriod { AccountId = accountId, CustomProposalId = periodProposalId, VerifiedPaymentId = paymentId, Subscription = subscription, PlanCode = order.PlanCode, PlanName = order.PlanName, Cycle = cycle, Amount = payment.Amount, ValueForCredit = order.ChangeOnFinish == true ? payment.Amount : order.ProposedCost, CycleReferencePrice = order.ProposedPeriodPrice, Currency = payment.Currency, MaxCompanies = order.MaxCompanies, MaxUsers = order.MaxUsers, MaxMonthlyDocuments = order.MaxMonthlyDocuments, AllowsApi = order.AllowsApi, Start = start, End = end };
        db.Set<SubscriptionPeriod>().Add(period);
        db.Audits.Add(PaidPeriodAudit(accountId, order, payment, nowUtc, "change"));
        await db.SaveChangesAsync(cancellationToken);
        if (payment.PaymentAttempt.Method == PaymentAttemptMethod.RecurringCharge && order.ChangeOnFinish == true && source.PlanCode == order.PlanCode && source.Cycle == cycle)
        {
            var reservation = await db.Set<RenewalReservation>().AsNoTracking().FirstOrDefaultAsync(x => x.PaymentAttemptId == payment.PaymentAttempt.Id && x.SourcePeriodId == source.Id && x.AccountId == accountId, cancellationToken);
            if (reservation is not null)
            {
                var current = db.Set<RenewalAuthorization>().Where(x => x.Id == reservation.RenewalAuthorizationId && x.AccountId == accountId && x.SubscriptionPeriodId == source.Id && x.RevokedAt == null);
                if (db.Database.IsRelational())
                {
                    await current.ExecuteUpdateAsync(x => x.SetProperty(a => a.SubscriptionPeriodId, period.Id), cancellationToken);
                }
                else
                {
                    var tracking = await current.SingleOrDefaultAsync(cancellationToken);
                    if (tracking is not null)
                    {
                        tracking.SubscriptionPeriodId = period.Id;
                        await db.SaveChangesAsync(cancellationToken);
                    }
                }
            }
        }

        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return period;
    }

    /// <summary>Registra la revisión administrativa sin alterar el bloqueo del período.</summary>
    public async Task<bool> RegisterReviewAsync(Guid paymentId, int operatorId, string reason, DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message025);
        }

        var accountId = await db.Set<VerifiedPayment>().AsNoTracking().Where(p => p.PublicId == paymentId).Select(p => (int?)p.PaymentAttempt.Order.AccountId).FirstOrDefaultAsync(cancellationToken);
        if (accountId is null)
        {
            return false;
        }

        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken) : null;
        var account = db.Database.IsSqlServer()
            ? await db.Accounts.FromSql($"SELECT * FROM [Platform].[Account] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {accountId.Value}").SingleOrDefaultAsync(cancellationToken)
            : await db.Accounts.SingleOrDefaultAsync(x => x.Id == accountId, cancellationToken);
        var payment = await db.Set<VerifiedPayment>().FirstOrDefaultAsync(p => p.PublicId == paymentId && p.PaymentAttempt.Order.AccountId == accountId, cancellationToken);
        if (payment is not null)
        {
            await db.Entry(payment).ReloadAsync(cancellationToken);
        }

        if (account is null || payment is not { RequiredReview: true })
        {
            return false;
        }

        payment.RequiredReview = false;
        db.Audits.Add(new AuditLog { AccountId = accountId, UserId = operatorId, Action = "platform.payments.incident.review", Entity = nameof(VerifiedPayment), EntityId = payment.PublicId.ToString(), Date = nowUtc, Detail = System.Text.Json.JsonSerializer.Serialize(new { reason, payment.ReturnedCents, payment.DisputeDetected, payment.ReversalDetected }) });
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return true;
    }

    /// <summary>
    /// Levanta el bloqueo de los períodos vigentes de una cuenta cuando todas sus incidencias de pago ya fueron
    /// revisadas. Devuelve cuántos períodos se rehabilitaron (cero si no correspondía).
    /// </summary>
    public async Task<int> ReinstatePeriodsAsync(Guid accountId, int operatorId, string reason, DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message025);
        }

        var id = await db.Accounts.AsNoTracking().Where(c => c.PublicId == accountId).Select(c => (int?)c.Id).FirstOrDefaultAsync(cancellationToken);
        if (id is null)
        {
            return 0;
        }

        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken) : null;
        var account = db.Database.IsSqlServer()
            ? await db.Accounts.FromSql($"SELECT * FROM [Platform].[Account] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {id.Value}").SingleOrDefaultAsync(cancellationToken)
            : await db.Accounts.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (account is not { Active: true } || await db.Set<VerifiedPayment>().AnyAsync(p => p.RequiredReview && p.PaymentAttempt.Order.AccountId == id, cancellationToken))
        {
            return 0;
        }

        // Solo los períodos que aún no terminan; los pasados quedan como historial del bloqueo.
        var periods = await db.Set<SubscriptionPeriod>().Where(p => p.AccountId == id && p.BlockedByPayment && p.End > nowUtc).ToListAsync(cancellationToken);
        if (periods.Count == 0)
        {
            return 0;
        }

        foreach (var period in periods)
        {
            period.BlockedByPayment = false;
        }

        db.Audits.Add(new AuditLog { AccountId = id, UserId = operatorId, Action = "platform.periods.reinstate", Entity = nameof(SubscriptionPeriod), EntityId = accountId.ToString(), Date = nowUtc, Detail = System.Text.Json.JsonSerializer.Serialize(new { reason, periods = periods.Count }) });
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return periods.Count;
    }

    /// <summary>Registra una incidencia confirmada por el proveedor y suspende el período si corresponde.</summary>
#pragma warning disable S3776
    public async Task<bool> RegisterIncidentAsync(GatewayCharge charge, DateTime nowUtc, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (charge is null || charge.OrderId == Guid.Empty || string.IsNullOrWhiteSpace(charge.Id) || charge.Currency != "PEN" || charge.Cents <= 0
            || charge.ReturnedCents < 0 || charge.ReturnedCents > charge.Cents || charge.CurrentCents < 0 || charge.CurrentCents > charge.Cents
            || charge.CurrentCents != charge.Cents - charge.ReturnedCents)
        {
            return false;
        }

        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message025);
        }

        var accountId = await db.Set<PaymentAttempt>().AsNoTracking().Where(x => (x.Method == PaymentAttemptMethod.TokenizedCharge || x.Method == PaymentAttemptMethod.RecurringCharge) && x.ProviderReference == charge.Id && x.Order.PublicId == charge.OrderId).Select(x => (int?)x.Order.AccountId).FirstOrDefaultAsync(cancellationToken);
        if (accountId is null)
        {
            return false;
        }

        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken) : null;
        var account = db.Database.IsSqlServer()
            ? await db.Accounts.FromSql($"SELECT * FROM [Platform].[Account] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {accountId.Value}").SingleOrDefaultAsync(cancellationToken)
            : await db.Accounts.SingleOrDefaultAsync(x => x.Id == accountId, cancellationToken);
        var payment = await db.Set<VerifiedPayment>().Include(x => x.PaymentAttempt).ThenInclude(x => x.Order)
            .FirstOrDefaultAsync(x => x.ProviderReference == charge.Id && x.PaymentAttempt.Order.PublicId == charge.OrderId && x.PaymentAttempt.Order.AccountId == accountId, cancellationToken);
        if (payment is not null)
        {
            await db.Entry(payment).ReloadAsync(cancellationToken);
        }
        if (account is null || payment is null || charge.Cents != checked((long)(payment.Amount * 100)))
        {
            return false;
        }

        var returned = Math.Max(payment.ReturnedCents, charge.ReturnedCents);
        var dispute = payment.DisputeDetected || charge.InDispute;
        var reversion = payment.ReversalDetected || !charge.Captured || !charge.Paid;
        var incident = returned > 0 || dispute || reversion;
        var change = returned != payment.ReturnedCents || dispute != payment.DisputeDetected || reversion != payment.ReversalDetected;
        if (change)
        {
            payment.ReturnedCents = returned;
            payment.DisputeDetected = dispute;
            payment.ReversalDetected = reversion;
            payment.RequiredReview = incident;
            var period = await db.Set<SubscriptionPeriod>().FirstOrDefaultAsync(x => x.VerifiedPaymentId == payment.Id && x.AccountId == accountId, cancellationToken);
            if (period is not null && (dispute || reversion || returned >= charge.Cents))
            {
                period.BlockedByPayment = true;
                await BlockFinancedPeriodsAsync(accountId.Value, period.Id, cancellationToken);
            }

            db.Audits.Add(new AuditLog { AccountId = accountId, Action = "platform.payments.incident", Entity = nameof(VerifiedPayment), EntityId = payment.PublicId.ToString(), Date = nowUtc, Detail = System.Text.Json.JsonSerializer.Serialize(new { returnedCents = returned, dispute, reversion }) });
            await db.SaveChangesAsync(cancellationToken);
        }

        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return true;
    }

    /// <summary>Extiende la suspensión a mejoras inmediatas que utilizaron crédito del período afectado.</summary>
    private async Task BlockFinancedPeriodsAsync(int accountId, long sourcePeriodId, CancellationToken cancellationToken)
    {
        var visited = new HashSet<long> { sourcePeriodId };
        var pendingItems = new Queue<long>();
        pendingItems.Enqueue(sourcePeriodId);
        while (pendingItems.TryDequeue(out var sourceId))
        {
            var dependents = await db.Set<SubscriptionPeriod>().Where(p => p.AccountId == accountId &&
                (p.VerifiedPayment != null && p.VerifiedPayment.PaymentAttempt.Order.SourcePeriodId == sourceId && p.VerifiedPayment.PaymentAttempt.Order.ChangeOnFinish == false && p.VerifiedPayment.PaymentAttempt.Order.ProposedCredit > 0
                || p.TransferVoucher != null && p.TransferVoucher.Order.SourcePeriodId == sourceId && p.TransferVoucher.Order.ChangeOnFinish == false && p.TransferVoucher.Order.ProposedCredit > 0
                || p.ChangeOrderWithoutCharge != null && p.ChangeOrderWithoutCharge.SourcePeriodId == sourceId && p.ChangeOrderWithoutCharge.ChangeOnFinish == false && p.ChangeOrderWithoutCharge.ProposedCredit > 0)).ToListAsync(cancellationToken);
            foreach (var dependent in dependents.Where(dependent => visited.Add(dependent.Id)))
            {
                dependent.BlockedByPayment = true;
                pendingItems.Enqueue(dependent.Id);
            }
        }
    }

    /// <summary>Activa un período desde prueba o devuelve el período ya aplicado; null si requiere conciliación.</summary>
#pragma warning disable S3776
    public async Task<SubscriptionPeriod> ApplyFromTestAsync(int accountId, long paymentId, DateTime startUtc, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message024);
        }

        // La reserva de la cuenta serializa pagos distintos y reintentos antes de revisar la suscripción vigente.
        await using var transaction = db.Database.IsRelational()
            ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
            : null;
        var account = db.Database.IsSqlServer()
            ? await db.Accounts.FromSql($"SELECT * FROM [Platform].[Account] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {accountId}").SingleOrDefaultAsync(cancellationToken)
            : await db.Accounts.SingleOrDefaultAsync(x => x.Id == accountId, cancellationToken);
        if (account is null || !account.Active)
        {
            return null;
        }

        var payment = await db.Set<VerifiedPayment>().AsNoTracking()
            .Include(x => x.PaymentAttempt).ThenInclude(x => x.Order).ThenInclude(x => x.CustomProposal).ThenInclude(x => x.Request)
            .FirstOrDefaultAsync(x => x.Id == paymentId && x.PaymentAttempt.Order.AccountId == accountId, cancellationToken);
        if (payment is null)
        {
            return null;
        }

        var previous = await db.Set<SubscriptionPeriod>().FirstOrDefaultAsync(x => x.VerifiedPaymentId == paymentId && x.AccountId == accountId, cancellationToken);
        if (previous is not null)
        {
            return previous;
        }

        var order = payment.PaymentAttempt.Order;
        var redemption = await db.Set<CouponRedemption>().FirstOrDefaultAsync(x => x.OrderId == order.Id, cancellationToken);
        if (redemption is not null)
        {
            await db.Entry(redemption).ReloadAsync(cancellationToken);
        }

        if (order.CustomProposalId is not null && (payment.PaymentAttempt.Method is not (PaymentAttemptMethod.Order or PaymentAttemptMethod.TokenizedCharge or PaymentAttemptMethod.Izipay) || payment.PaymentAttempt.AcceptedBy is null || payment.PaymentAttempt.AcceptedAt is null || !CustomOrderValidator.Matches(order, payment.PaymentAttempt.AcceptedBy.Value, payment.PaymentAttempt.AcceptedAt.Value) || redemption is not null)
            || order.SourcePeriodId is not null || payment.RequiredReview || payment.DisputeDetected || payment.ReversalDetected || payment.ReturnedCents != 0 || payment.PaymentAttempt.AcceptedBy is null || payment.PaymentAttempt.AcceptedAt is null || payment.Amount != order.Amount || payment.Currency != "PEN" || !Enum.TryParse<BillingCycle>(order.Cycle, out var cycle) || !Enum.IsDefined(cycle)
            || redemption is not null && (redemption.AccountId != accountId || redemption.Status != CouponRedemptionStatus.Reserved || redemption.ReservationExpiresAt is null || payment.PaymentAttempt.AcceptedAt >= redemption.ReservationExpiresAt))
        {
            return null;
        }

        var current = await db.Subscriptions.Where(x => x.AccountId == accountId && x.StartDate <= startUtc).OrderByDescending(x => x.StartDate).ThenByDescending(x => x.Id).FirstOrDefaultAsync(cancellationToken);
        if (current is null || current.Status != SubscriptionStatus.Test || await db.Subscriptions.AnyAsync(x => x.AccountId == accountId && x.Status == SubscriptionStatus.Active && (x.EndDate == null || x.EndDate > startUtc), cancellationToken))
        {
            return null;
        }

        var end = cycle == BillingCycle.Monthly ? startUtc.AddMonths(1) : startUtc.AddYears(1);
        var subscription = new Subscription { AccountId = accountId, PlanId = order.PlanId, Status = SubscriptionStatus.Active, StartDate = startUtc, EndDate = end };
        var period = new SubscriptionPeriod { AccountId = accountId, CustomProposalId = order.CustomProposalId, VerifiedPaymentId = paymentId, Subscription = subscription, PlanCode = order.PlanCode, PlanName = order.PlanName, Cycle = cycle, Amount = payment.Amount, ValueForCredit = payment.Amount, CycleReferencePrice = order.Amount + (redemption?.Discount ?? 0), Currency = payment.Currency, MaxCompanies = order.MaxCompanies, MaxUsers = order.MaxUsers, MaxMonthlyDocuments = order.MaxMonthlyDocuments, AllowsApi = order.AllowsApi, Start = startUtc, End = end };
        db.Set<SubscriptionPeriod>().Add(period);
        db.Audits.Add(PaidPeriodAudit(accountId, order, payment, startUtc, "initial"));
        if (redemption is not null)
        {
            redemption.Status = CouponRedemptionStatus.Applied;
            db.Audits.Add(new AuditLog { AccountId = accountId, Action = "subscription.coupon.apply", Entity = nameof(SubscriptionOrder), EntityId = order.PublicId.ToString(), Date = startUtc });
        }
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return period;
    }

    /// <summary>
    /// Auditoría de un período activado por un pago verificado, sin referencias del proveedor ni datos de tarjeta.
    /// </summary>
    /// <param name="accountId">Cuenta.</param>
    /// <param name="order">Orden pagada.</param>
    /// <param name="payment">Pago verificado.</param>
    /// <param name="dateUtc">Fecha de aplicación.</param>
    /// <param name="type">inicial o cambio.</param>
    /// <returns>El registro de auditoría.</returns>
    private static AuditLog PaidPeriodAudit(int accountId, SubscriptionOrder order, VerifiedPayment payment, DateTime dateUtc, string type)
    {
        return new AuditLog
        {
            AccountId = accountId,
            Action = AuditActions.AppliedPaidPeriod,
            Entity = nameof(SubscriptionOrder),
            EntityId = order.PublicId.ToString(),
            Date = dateUtc,
            Detail = System.Text.Json.JsonSerializer.Serialize(new { Type = type, order.PlanCode, order.Cycle, payment.Amount, payment.Currency, Payment = payment.PublicId })
        };
    }
}