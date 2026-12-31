using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using Microsoft.EntityFrameworkCore;
using System.Data;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>Reserva la renovación con las condiciones vigentes y bloqueo por cuenta.</summary>
public sealed class RenewalReservationRepository(AppDbContext db, PaymentCardOptions options) : IRenewalReservationRepository
{
    /// <summary>Aplica una renovación cubierta al cien por ciento sin crear un intento ni un pago.</summary>
#pragma warning disable S3776
    public async Task<SubscriptionPeriod> ApplyFreeAsync(Guid reservationId, string termsVersion, DateTime nowUtc, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (reservationId == Guid.Empty || (!options.PublishedRenewal() || options.RenewalTermsVersion != termsVersion))
        {
            return null;
        }

        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message043);
        }

        var accountId = await db.Set<RenewalReservation>().AsNoTracking().Where(x => x.PublicId == reservationId).Select(x => (int?)x.AccountId).FirstOrDefaultAsync(cancellationToken);
        if (accountId is null)
        {
            return null;
        }

        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken) : null;
        var account = db.Database.IsSqlServer()
            ? await db.Accounts.FromSql($"SELECT * FROM [Platform].[Account] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {accountId.Value}").AsNoTracking().SingleOrDefaultAsync(cancellationToken)
            : await db.Accounts.AsNoTracking().SingleOrDefaultAsync(x => x.Id == accountId.Value, cancellationToken);
        var reservation = await db.Set<RenewalReservation>().AsNoTracking().Include(x => x.RenewalAuthorization).ThenInclude(x => x.PaymentCard)
            .Include(x => x.SourcePeriod).ThenInclude(x => x.Subscription)
            .Include(x => x.SourcePeriod).ThenInclude(x => x.CustomProposal).ThenInclude(x => x.Request).SingleOrDefaultAsync(x => x.PublicId == reservationId && x.AccountId == accountId.Value, cancellationToken);
        if (account is not { Active: true } || reservation is null)
        {
            return null;
        }

        var previousOrder = await db.Set<SubscriptionOrder>().AsNoTracking().FirstOrDefaultAsync(x => x.AccountId == account.Id && x.IdempotencyKey == reservation.PublicId, cancellationToken);
        if (previousOrder is not null)
        {
            return await db.Set<SubscriptionPeriod>().AsNoTracking().FirstOrDefaultAsync(x => x.AccountId == account.Id && x.ChangeOrderWithoutChargeId == previousOrder.Id && previousOrder.SourcePeriodId == reservation.SourcePeriodId, cancellationToken);
        }

        var authorization = reservation.RenewalAuthorization;
        var source = reservation.SourcePeriod;
        if (reservation.PaymentAttemptId is not null || reservation.Amount != 0 || authorization is null || authorization.RevokedAt is not null || authorization.AcceptedAt > nowUtc || authorization.TermsVersion != termsVersion || authorization.ConditionFingerprint != options.RenewalConditionFingerprint()
            || authorization.AccountId != account.Id || authorization.SubscriptionPeriodId != reservation.SourcePeriodId || authorization.PaymentCard is not { Status: PaymentCardStatus.Active, ProtectedCard: not null } || authorization.PaymentCard.AccountId != account.Id
            || source is null || source.AccountId != account.Id || source.BlockedByPayment || source.Subscription.Status != SubscriptionStatus.Active || source.Subscription.StartDate != source.Start || source.Subscription.EndDate != source.End
            || source.Start > nowUtc || source.End <= nowUtc || source.End != reservation.ProposedStart || source.PlanCode != authorization.PlanCode || source.Cycle != authorization.Cycle || source.Currency != authorization.Currency || authorization.Currency != "PEN")
        {
            return null;
        }

        var holder = await db.UserAccounts.AsNoTracking().FirstOrDefaultAsync(x => x.AccountId == account.Id && x.IsOwner && x.User.Active && x.User.PublicId == authorization.AcceptedBy, cancellationToken);
        var later = await db.Set<SubscriptionPeriod>().AnyAsync(x => x.AccountId == account.Id && x.Id != source.Id && x.End > nowUtc && x.Start >= source.End, cancellationToken);
        var pending = await db.Set<PaymentAttempt>().AnyAsync(x => x.Status != PaymentAttemptStatus.ClosedWithoutPayment && x.Order.AccountId == account.Id && !db.Set<VerifiedPayment>().Any(p => p.PaymentAttemptId == x.Id && db.Set<SubscriptionPeriod>().Any(t => t.VerifiedPaymentId == p.Id)), cancellationToken);
        var voucher = await db.Set<TransferVoucher>().AnyAsync(x => x.AccountId == account.Id && x.ReviewPending, cancellationToken);
        if (holder is null || later || pending || voucher || !Enum.IsDefined(source.Cycle))
        {
            return null;
        }

        var planId = source.Subscription.PlanId;
        var plan = db.Database.IsSqlServer()
            ? await db.Plans.FromSql($"SELECT * FROM [Platform].[SubscriptionPlan] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {planId}").AsNoTracking().SingleOrDefaultAsync(cancellationToken)
            : await db.Plans.AsNoTracking().SingleOrDefaultAsync(x => x.Id == planId, cancellationToken);
        if (plan is null || !plan.Active || plan.Code != authorization.PlanCode
            || source.CustomProposalId is null && (plan.MaxCompanies != source.MaxCompanies || plan.MaxUsers != source.MaxUsers || plan.MaxMonthlyDocuments != source.MaxMonthlyDocuments || plan.AllowsApi != source.AllowsApi))
        {
            return null;
        }

        var negotiatedPrice = source.CustomProposalId is null ? (decimal?)null : CustomRenewalTerms.Price(source, authorization.AcceptedBy);
        if (source.CustomProposalId is not null && negotiatedPrice is null)
        {
            return null;
        }

        var price = negotiatedPrice ?? (source.Cycle == BillingCycle.Monthly ? plan.MonthlyPrice : plan.AnnualPrice);
        var end = source.Cycle == BillingCycle.Monthly ? source.End.AddMonths(1) : source.End.AddYears(1);
        var promotion = await new CouponRepository(db).GetPeriodPromotionAsync(account.Id, source.Id, cancellationToken);
        if (price <= 0 || promotion is null || price != reservation.PeriodPrice || reservation.Discount != price || reservation.ProposedEnd != end
            || CouponDiscountCalculation.CalculatePeriod(promotion.Percentage, promotion.DurationDays, promotion.DurationMonths, price, promotion.StartUtc, source.End, end).Discount != price)
        {
            return null;
        }

        var order = new SubscriptionOrder { AccountId = account.Id, PlanId = plan.Id, PlanCode = plan.Code, PlanName = source.PlanName, Cycle = source.Cycle.ToString(), Amount = 0, IdempotencyKey = reservation.PublicId, SourcePeriodId = source.Id, ChangeOnFinish = true, ProposedStart = reservation.ProposedStart, ProposedEnd = end, ProposedCredit = 0, ProposedCost = price, ProposedPeriodPrice = price, PromoDiscount = price, QuoteExpiresAt = source.End, ChangeAcceptedBy = authorization.AcceptedBy, ChangeAcceptedAt = authorization.AcceptedAt, MaxCompanies = source.MaxCompanies, MaxUsers = source.MaxUsers, MaxMonthlyDocuments = source.MaxMonthlyDocuments, AllowsApi = source.AllowsApi };
        var subscription = new Subscription { AccountId = account.Id, PlanId = plan.Id, Status = SubscriptionStatus.Active, StartDate = source.End, EndDate = end };
        var period = new SubscriptionPeriod { AccountId = account.Id, CustomProposalId = source.CustomProposalId, ChangeOrderWithoutCharge = order, Subscription = subscription, PlanCode = plan.Code, PlanName = source.PlanName, Cycle = source.Cycle, Amount = 0, ValueForCredit = 0, CycleReferencePrice = price, Currency = authorization.Currency, MaxCompanies = source.MaxCompanies, MaxUsers = source.MaxUsers, MaxMonthlyDocuments = source.MaxMonthlyDocuments, AllowsApi = source.AllowsApi, Start = source.End, End = end };
        db.Set<SubscriptionPeriod>().Add(period);
        db.Audits.Add(new AuditLog { AccountId = account.Id, UserId = holder.UserId, Action = "subscription.renewal.free", Entity = nameof(RenewalReservation), EntityId = reservation.PublicId.ToString(), Date = nowUtc });
        await db.SaveChangesAsync(cancellationToken);
        var currentAuthorization = db.Set<RenewalAuthorization>().Where(x => x.Id == authorization.Id && x.AccountId == account.Id && x.SubscriptionPeriodId == source.Id && x.RevokedAt == null);
        if (db.Database.IsRelational())
        {
            await currentAuthorization.ExecuteUpdateAsync(x => x.SetProperty(a => a.SubscriptionPeriodId, period.Id), cancellationToken);
        }
        else
        {
            var tracking = await currentAuthorization.SingleOrDefaultAsync(cancellationToken);
            if (tracking is not null)
            {
                tracking.SubscriptionPeriodId = period.Id;
                await db.SaveChangesAsync(cancellationToken);
            }
        }

        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return period;
    }

    /// <summary>Lista candidatos con paginación por cursor sin incluir intentos ya tomados.</summary>
    public async Task<IReadOnlyList<RenewalCandidate>> ListCandidatesAsync(long afterOf, int size, string termsVersion, DateTime nowUtc, TimeSpan advance, CancellationToken cancellationToken = default)
    {
        if (afterOf < 0 || size is < 1 or > 100 || (!options.PublishedRenewal() || options.RenewalTermsVersion != termsVersion) || advance <= TimeSpan.Zero || advance > TimeSpan.FromDays(31))
        {
            return [];
        }

        var fingerprint = options.RenewalConditionFingerprint();
        var limit = nowUtc.Add(advance);
        return await db.Set<RenewalAuthorization>().AsNoTracking()
            .Where(x => x.Id > afterOf && x.RevokedAt == null && x.TermsVersion == termsVersion && x.ConditionFingerprint == fingerprint && x.Account.Active
                && x.PaymentCard.Status == PaymentCardStatus.Active && x.SubscriptionPeriod.Start <= nowUtc && x.SubscriptionPeriod.End > nowUtc && x.SubscriptionPeriod.End <= limit
                && (!db.Set<RenewalReservation>().Any(r => r.SourcePeriodId == x.SubscriptionPeriodId)
                    || db.Set<RenewalReservation>().Any(r => r.SourcePeriodId == x.SubscriptionPeriodId && r.RenewalAuthorizationId == x.Id && (r.PaymentAttemptId == null || r.PaymentAttempt.Status == PaymentAttemptStatus.Reserved))))
            .OrderBy(x => x.Id).Take(size).Select(x => new RenewalCandidate(x.Id, x.PublicId)).ToListAsync(cancellationToken);
    }

    /// <summary>Toma el intento una sola vez para envío tras comprobar nuevamente la autorización.</summary>
#pragma warning disable S3776
    public async Task<ReservedRenewalSubmission> TakeForSubmissionAsync(Guid reservationId, string termsVersion, DateTime nowUtc, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (reservationId == Guid.Empty || (!options.PublishedRenewal() || options.RenewalTermsVersion != termsVersion))
        {
            return null;
        }

        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message044);
        }

        var accountId = await db.Set<RenewalReservation>().AsNoTracking().Where(x => x.PublicId == reservationId).Select(x => (int?)x.AccountId).FirstOrDefaultAsync(cancellationToken);
        if (accountId is null)
        {
            return null;
        }

        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken) : null;
        var account = db.Database.IsSqlServer()
            ? await db.Accounts.FromSql($"SELECT * FROM [Platform].[Account] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {accountId.Value}").AsNoTracking().SingleOrDefaultAsync(cancellationToken)
            : await db.Accounts.AsNoTracking().SingleOrDefaultAsync(x => x.Id == accountId.Value, cancellationToken);
        var reservation = await db.Set<RenewalReservation>().AsNoTracking().Include(x => x.PaymentAttempt).ThenInclude(x => x.Order)
            .Include(x => x.RenewalAuthorization).ThenInclude(x => x.PaymentCard)
            .Include(x => x.SourcePeriod).ThenInclude(x => x.Subscription)
            .Include(x => x.SourcePeriod).ThenInclude(x => x.CustomProposal).ThenInclude(x => x.Request).SingleOrDefaultAsync(x => x.PublicId == reservationId && x.AccountId == accountId.Value, cancellationToken);
        var authorization = reservation?.RenewalAuthorization;
        var period = reservation?.SourcePeriod;
        var attempt = reservation?.PaymentAttempt;
        if (account is not { Active: true } || reservation is null || attempt is not { Method: PaymentAttemptMethod.RecurringCharge, Status: PaymentAttemptStatus.Reserved, ProviderReference: null }
            || authorization is null || authorization.RevokedAt is not null || authorization.AcceptedAt > nowUtc || authorization.TermsVersion != termsVersion || authorization.ConditionFingerprint != options.RenewalConditionFingerprint() || authorization.AccountId != account.Id
            || authorization.SubscriptionPeriodId != reservation.SourcePeriodId || authorization.PaymentCard is not { Status: PaymentCardStatus.Active, ProtectedCard: not null } || authorization.PaymentCard.AccountId != account.Id
            || period is null || period.AccountId != account.Id || period.BlockedByPayment || period.Subscription.Status != SubscriptionStatus.Active || period.Subscription.StartDate != period.Start || period.Subscription.EndDate != period.End
            || period.Start > nowUtc || period.End <= nowUtc || period.End != reservation.ProposedStart || period.PlanCode != authorization.PlanCode || period.Cycle != authorization.Cycle || period.Currency != authorization.Currency || authorization.Currency != "PEN"
            || reservation.Amount <= 0 || reservation.Amount > authorization.MaxAmount || attempt.Order is null || attempt.Order.AccountId != account.Id || attempt.Order.Amount != reservation.Amount || attempt.Order.SourcePeriodId != period.Id
            || attempt.Order.PlanCode != authorization.PlanCode || attempt.Order.Cycle != authorization.Cycle.ToString() || attempt.Order.PlanId != period.Subscription.PlanId || attempt.Order.ChangeOnFinish != true
            || attempt.Order.ProposedStart != reservation.ProposedStart || attempt.Order.ProposedEnd != reservation.ProposedEnd || attempt.Order.ChangeAcceptedBy != authorization.AcceptedBy || attempt.AcceptedBy != authorization.AcceptedBy)
        {
            return null;
        }

        var holder = await db.UserAccounts.AsNoTracking().Include(x => x.User).FirstOrDefaultAsync(x => x.AccountId == account.Id && x.IsOwner && x.User.Active && x.User.PublicId == authorization.AcceptedBy, cancellationToken);
        var later = await db.Set<SubscriptionPeriod>().AnyAsync(x => x.AccountId == account.Id && x.Id != period.Id && x.End > nowUtc && x.Start >= period.End, cancellationToken);
        var otherPayment = await db.Set<PaymentAttempt>().AnyAsync(x => x.Id != attempt.Id && x.Status != PaymentAttemptStatus.ClosedWithoutPayment && x.Order.AccountId == account.Id && !db.Set<VerifiedPayment>().Any(p => p.PaymentAttemptId == x.Id && db.Set<SubscriptionPeriod>().Any(t => t.VerifiedPaymentId == p.Id)), cancellationToken);
        var voucher = await db.Set<TransferVoucher>().AnyAsync(x => x.AccountId == account.Id && x.ReviewPending, cancellationToken);
        if (holder is null || string.IsNullOrWhiteSpace(holder.User.Email) || holder.User.Email.Length > 50 || later || otherPayment || voucher)
        {
            return null;
        }

        var planId = period.Subscription.PlanId;
        var plan = db.Database.IsSqlServer()
            ? await db.Plans.FromSql($"SELECT * FROM [Platform].[SubscriptionPlan] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {planId}").AsNoTracking().SingleOrDefaultAsync(cancellationToken)
            : await db.Plans.AsNoTracking().SingleOrDefaultAsync(x => x.Id == planId, cancellationToken);
        if (plan is null || !plan.Active || plan.Code != authorization.PlanCode || !Enum.IsDefined(period.Cycle)
            || period.CustomProposalId is null && (plan.MaxCompanies != period.MaxCompanies || plan.MaxUsers != period.MaxUsers || plan.MaxMonthlyDocuments != period.MaxMonthlyDocuments || plan.AllowsApi != period.AllowsApi)
            || attempt.Order.PlanName != period.PlanName || attempt.Order.MaxCompanies != period.MaxCompanies || attempt.Order.MaxUsers != period.MaxUsers || attempt.Order.MaxMonthlyDocuments != period.MaxMonthlyDocuments || attempt.Order.AllowsApi != period.AllowsApi)
        {
            return null;
        }

        var negotiatedPrice = period.CustomProposalId is null ? (decimal?)null : CustomRenewalTerms.Price(period, authorization.AcceptedBy);
        if (period.CustomProposalId is not null && negotiatedPrice is null)
        {
            return null;
        }

        var price = negotiatedPrice ?? (period.Cycle == BillingCycle.Monthly ? plan.MonthlyPrice : plan.AnnualPrice);
        var end = period.Cycle == BillingCycle.Monthly ? period.End.AddMonths(1) : period.End.AddYears(1);
        var promotion = await new CouponRepository(db).GetPeriodPromotionAsync(account.Id, period.Id, cancellationToken);
        var discount = promotion is null ? 0 : CouponDiscountCalculation.CalculatePeriod(promotion.Percentage, promotion.DurationDays, promotion.DurationMonths, price, promotion.StartUtc, period.End, end).Discount;
        if (price != reservation.PeriodPrice || discount != reservation.Discount || price - discount != reservation.Amount || end != reservation.ProposedEnd
            || attempt.Order.ProposedPeriodPrice != price || attempt.Order.ProposedCost != price || attempt.Order.PromoDiscount != discount)
        {
            return null;
        }

        if (db.Database.IsRelational())
        {
            var updated = await db.Set<PaymentAttempt>().Where(x => x.Id == attempt.Id && x.Status == PaymentAttemptStatus.Reserved && x.ProviderReference == null)
                .ExecuteUpdateAsync(x => x.SetProperty(t => t.Status, PaymentAttemptStatus.Preparing), cancellationToken);
            if (updated != 1)
            {
                return null;
            }
        }
        else
        {
            var tracking = await db.Set<PaymentAttempt>().SingleAsync(x => x.Id == attempt.Id, cancellationToken);
            tracking.Status = PaymentAttemptStatus.Preparing;
        }
        db.Audits.Add(new AuditLog { AccountId = account.Id, UserId = holder.UserId, Action = "subscription.renewal.take-submission", Entity = nameof(RenewalReservation), EntityId = reservation.PublicId.ToString(), Date = nowUtc });
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return new ReservedRenewalSubmission(attempt.Id, attempt.Order.PublicId, account.Id, authorization.PaymentCard.PublicId, authorization.PaymentCard.ProtectedCard, reservation.Amount, holder.User.Email);
    }

    /// <summary>Prepara una única orden e intento tras volver a validar las condiciones vigentes.</summary>
#pragma warning disable S3776
    public async Task<(PaymentAttempt Attempt, bool Created)> PrepareAttemptAsync(Guid reservationId, string termsVersion, DateTime nowUtc, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (reservationId == Guid.Empty || (!options.PublishedRenewal() || options.RenewalTermsVersion != termsVersion))
        {
            return (null, false);
        }

        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message045);
        }

        var accountId = await db.Set<RenewalReservation>().AsNoTracking().Where(x => x.PublicId == reservationId).Select(x => (int?)x.AccountId).FirstOrDefaultAsync(cancellationToken);
        if (accountId is null)
        {
            return (null, false);
        }

        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken) : null;
        var account = db.Database.IsSqlServer()
            ? await db.Accounts.FromSql($"SELECT * FROM [Platform].[Account] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {accountId.Value}").SingleOrDefaultAsync(cancellationToken)
            : await db.Accounts.SingleOrDefaultAsync(x => x.Id == accountId.Value, cancellationToken);
        var reservation = await db.Set<RenewalReservation>().Include(x => x.PaymentAttempt).ThenInclude(x => x.Order)
            .Include(x => x.RenewalAuthorization).ThenInclude(x => x.PaymentCard)
            .Include(x => x.SourcePeriod).ThenInclude(x => x.Subscription).Include(x => x.SourcePeriod).ThenInclude(x => x.CustomProposal).ThenInclude(x => x.Request).SingleOrDefaultAsync(x => x.PublicId == reservationId && x.AccountId == accountId.Value, cancellationToken);
        if (reservation?.PaymentAttempt is not null)
        {
            return (reservation.PaymentAttempt, false);
        }

        var authorization = reservation?.RenewalAuthorization;
        var period = reservation?.SourcePeriod;
        if (account is not { Active: true } || reservation is null || authorization is null || authorization.RevokedAt is not null || authorization.AcceptedAt > nowUtc || authorization.TermsVersion != termsVersion || authorization.ConditionFingerprint != options.RenewalConditionFingerprint()
            || authorization.AccountId != account.Id || authorization.SubscriptionPeriodId != reservation.SourcePeriodId || authorization.PaymentCard is not { Status: PaymentCardStatus.Active, ProtectedCard: not null } || authorization.PaymentCard.AccountId != account.Id
            || period is null || period.AccountId != account.Id || period.BlockedByPayment || period.Subscription.Status != SubscriptionStatus.Active || period.Subscription.StartDate != period.Start || period.Subscription.EndDate != period.End
            || period.Start > nowUtc || period.End <= nowUtc || period.End != reservation.ProposedStart || reservation.ProposedEnd <= reservation.ProposedStart || period.PlanCode != authorization.PlanCode || period.Cycle != authorization.Cycle || period.Currency != authorization.Currency || authorization.Currency != "PEN"
            || reservation.Amount <= 0 || reservation.Amount > authorization.MaxAmount)
        {
            return (null, false);
        }

        var holder = await db.UserAccounts.AsNoTracking().Include(x => x.User).FirstOrDefaultAsync(x => x.AccountId == account.Id && x.IsOwner && x.User.Active && x.User.PublicId == authorization.AcceptedBy, cancellationToken);
        var later = await db.Set<SubscriptionPeriod>().AnyAsync(x => x.AccountId == account.Id && x.Id != period.Id && x.End > nowUtc && x.Start >= period.End, cancellationToken);
        var pendingPayment = await db.Set<PaymentAttempt>().AnyAsync(x => x.Status != PaymentAttemptStatus.ClosedWithoutPayment && x.Order.AccountId == account.Id && !db.Set<VerifiedPayment>().Any(p => p.PaymentAttemptId == x.Id && db.Set<SubscriptionPeriod>().Any(t => t.VerifiedPaymentId == p.Id)), cancellationToken);
        var pendingVoucher = await db.Set<TransferVoucher>().AnyAsync(x => x.AccountId == account.Id && x.ReviewPending, cancellationToken);
        if (holder is null || later || pendingPayment || pendingVoucher)
        {
            return (null, false);
        }

        var planId = period.Subscription.PlanId;
        var plan = db.Database.IsSqlServer()
            ? await db.Plans.FromSql($"SELECT * FROM [Platform].[SubscriptionPlan] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {planId}").AsNoTracking().SingleOrDefaultAsync(cancellationToken)
            : await db.Plans.AsNoTracking().SingleOrDefaultAsync(x => x.Id == planId, cancellationToken);
        if (plan is null || !plan.Active || plan.Code != authorization.PlanCode || !Enum.IsDefined(period.Cycle)
            || period.CustomProposalId is null && (plan.MaxCompanies != period.MaxCompanies || plan.MaxUsers != period.MaxUsers || plan.MaxMonthlyDocuments != period.MaxMonthlyDocuments || plan.AllowsApi != period.AllowsApi))
        {
            return (null, false);
        }

        var negotiatedPrice = period.CustomProposalId is null ? (decimal?)null : CustomRenewalTerms.Price(period, authorization.AcceptedBy);
        if (period.CustomProposalId is not null && negotiatedPrice is null)
        {
            return (null, false);
        }

        var price = negotiatedPrice ?? (period.Cycle == BillingCycle.Monthly ? plan.MonthlyPrice : plan.AnnualPrice);
        var end = period.Cycle == BillingCycle.Monthly ? period.End.AddMonths(1) : period.End.AddYears(1);
        var promotion = await new CouponRepository(db).GetPeriodPromotionAsync(account.Id, period.Id, cancellationToken);
        var discount = promotion is null ? 0 : CouponDiscountCalculation.CalculatePeriod(promotion.Percentage, promotion.DurationDays, promotion.DurationMonths, price, promotion.StartUtc, period.End, end).Discount;
        if (price != reservation.PeriodPrice || discount != reservation.Discount || price - discount != reservation.Amount || end != reservation.ProposedEnd)
        {
            return (null, false);
        }

        var order = new SubscriptionOrder { AccountId = account.Id, PlanId = plan.Id, PlanCode = plan.Code, PlanName = period.CustomProposalId is null ? plan.Name : period.PlanName, Cycle = period.Cycle.ToString(), Amount = reservation.Amount, IdempotencyKey = reservation.PublicId, SourcePeriodId = period.Id, ChangeOnFinish = true, ProposedStart = reservation.ProposedStart, ProposedEnd = reservation.ProposedEnd, ProposedCredit = 0, ProposedCost = price, ProposedPeriodPrice = price, PromoDiscount = discount, QuoteExpiresAt = period.End, ChangeAcceptedBy = authorization.AcceptedBy, ChangeAcceptedAt = authorization.AcceptedAt, MaxCompanies = period.CustomProposalId is null ? plan.MaxCompanies : period.MaxCompanies, MaxUsers = period.CustomProposalId is null ? plan.MaxUsers : period.MaxUsers, MaxMonthlyDocuments = period.CustomProposalId is null ? plan.MaxMonthlyDocuments : period.MaxMonthlyDocuments, AllowsApi = period.CustomProposalId is null ? plan.AllowsApi : period.AllowsApi };
        var attempt = new PaymentAttempt { Order = order, Method = PaymentAttemptMethod.RecurringCharge, Status = PaymentAttemptStatus.Reserved, ExpiresAt = period.End, AcceptedBy = authorization.AcceptedBy, AcceptedAt = nowUtc };
        reservation.PaymentAttempt = attempt;
        db.Audits.Add(new AuditLog { AccountId = account.Id, UserId = holder.UserId, Action = "subscription.renewal.prepare", Entity = nameof(RenewalReservation), EntityId = reservation.PublicId.ToString(), Date = nowUtc });
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return (attempt, true);
    }

    /// <summary>Reserva el cálculo validando autorización, tarjeta, plan y límite bajo el bloqueo de cuenta.</summary>
#pragma warning disable S3776
    public async Task<RenewalReservation> ReserveAsync(Guid authorizationId, string termsVersion, DateTime nowUtc, TimeSpan advance, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (authorizationId == Guid.Empty || (!options.PublishedRenewal() || options.RenewalTermsVersion != termsVersion) || advance <= TimeSpan.Zero || advance > TimeSpan.FromDays(31))
        {
            return null;
        }

        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message046);
        }

        var accountId = await db.Set<RenewalAuthorization>().AsNoTracking().Where(x => x.PublicId == authorizationId).Select(x => (int?)x.AccountId).FirstOrDefaultAsync(cancellationToken);
        if (accountId is null)
        {
            return null;
        }

        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken) : null;
        var account = db.Database.IsSqlServer()
            ? await db.Accounts.FromSql($"SELECT * FROM [Platform].[Account] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {accountId.Value}").SingleOrDefaultAsync(cancellationToken)
            : await db.Accounts.SingleOrDefaultAsync(x => x.Id == accountId.Value, cancellationToken);
        var authorization = await db.Set<RenewalAuthorization>().AsNoTracking().Include(x => x.PaymentCard).Include(x => x.SubscriptionPeriod).ThenInclude(x => x.Subscription).ThenInclude(x => x.Plan).Include(x => x.SubscriptionPeriod).ThenInclude(x => x.CustomProposal).ThenInclude(x => x.Request)
            .SingleOrDefaultAsync(x => x.PublicId == authorizationId && x.AccountId == accountId.Value, cancellationToken);
        var period = authorization?.SubscriptionPeriod;
        if (account is null || !account.Active || authorization is null || authorization.RevokedAt is not null || authorization.AcceptedAt > nowUtc || authorization.TermsVersion != termsVersion || authorization.ConditionFingerprint != options.RenewalConditionFingerprint()
            || authorization.PaymentCard is not { Status: PaymentCardStatus.Active, ProtectedCard: not null } || authorization.PaymentCard.AccountId != account.Id
            || period is null || period.AccountId != account.Id || period.BlockedByPayment || period.Subscription.Status != SubscriptionStatus.Active
            || period.Subscription.StartDate != period.Start || period.Subscription.EndDate != period.End || period.Start > nowUtc || period.End <= nowUtc || period.End - nowUtc > advance
            || period.PlanCode != authorization.PlanCode || period.Cycle != authorization.Cycle || period.Currency != authorization.Currency)
        {
            return null;
        }

        var activeHolder = await db.UserAccounts.AnyAsync(x => x.AccountId == account.Id && x.IsOwner && x.User.PublicId == authorization.AcceptedBy && x.User.Active, cancellationToken);
        var later = await db.Set<SubscriptionPeriod>().AnyAsync(x => x.AccountId == account.Id && x.Id != period.Id && x.End > nowUtc && x.Start >= period.End, cancellationToken);
        var pendingPayment = await db.Set<PaymentAttempt>().AnyAsync(x => x.Status != PaymentAttemptStatus.ClosedWithoutPayment && x.Order.AccountId == account.Id && !db.Set<VerifiedPayment>().Any(p => p.PaymentAttemptId == x.Id && db.Set<SubscriptionPeriod>().Any(t => t.VerifiedPaymentId == p.Id)), cancellationToken);
        var pendingVoucher = await db.Set<TransferVoucher>().AnyAsync(x => x.AccountId == account.Id && x.ReviewPending, cancellationToken);
        if (!activeHolder || later || pendingVoucher)
        {
            return null;
        }

        var existing = await db.Set<RenewalReservation>().AsNoTracking().FirstOrDefaultAsync(x => x.SourcePeriodId == period.Id, cancellationToken);
        if (existing is not null)
        {
            return existing.RenewalAuthorizationId == authorization.Id ? existing : null;
        }

        if (pendingPayment)
        {
            return null;
        }

        var planId = period.Subscription.PlanId;
        var plan = db.Database.IsSqlServer()
            ? await db.Plans.FromSql($"SELECT * FROM [Platform].[SubscriptionPlan] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {planId}").AsNoTracking().SingleOrDefaultAsync(cancellationToken)
            : await db.Plans.AsNoTracking().SingleOrDefaultAsync(x => x.Id == planId, cancellationToken);
        if (plan is null || !plan.Active || plan.Code != authorization.PlanCode)
        {
            return null;
        }

        var negotiatedPrice = period.CustomProposalId is null ? (decimal?)null : CustomRenewalTerms.Price(period, authorization.AcceptedBy);
        if (period.CustomProposalId is not null && negotiatedPrice is null)
        {
            return null;
        }

        var price = negotiatedPrice ?? (period.Cycle == BillingCycle.Monthly ? plan.MonthlyPrice : plan.AnnualPrice);
        if (price <= 0 || !Enum.IsDefined(period.Cycle))
        {
            return null;
        }

        var end = period.Cycle == BillingCycle.Monthly ? period.End.AddMonths(1) : period.End.AddYears(1);
        var promotion = await new CouponRepository(db).GetPeriodPromotionAsync(account.Id, period.Id, cancellationToken);
        var discount = promotion is null ? 0 : CouponDiscountCalculation.CalculatePeriod(promotion.Percentage, promotion.DurationDays, promotion.DurationMonths, price, promotion.StartUtc, period.End, end).Discount;
        var amount = price - discount;
        if (amount < 0 || amount > authorization.MaxAmount)
        {
            return null;
        }

        var reservation = new RenewalReservation { AccountId = account.Id, RenewalAuthorizationId = authorization.Id, SourcePeriodId = period.Id, ProposedStart = period.End, ProposedEnd = end, PeriodPrice = price, Discount = discount, Amount = amount, ReservedAt = nowUtc };
        db.Add(reservation);
        db.Audits.Add(new AuditLog { AccountId = account.Id, Action = "subscription.renewal.reserve", Entity = nameof(RenewalReservation), EntityId = reservation.PublicId.ToString(), Date = nowUtc });
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return reservation;
    }
}