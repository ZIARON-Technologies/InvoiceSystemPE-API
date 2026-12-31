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

/// <summary>Serializa la recepción de vouchers frente a otros pagos de la misma cuenta.</summary>
public sealed class TransferVoucherRepository(AppDbContext db, IFileStorage storage, ICurrentClient client = null) : ITransferVoucherRepository
{
    /// <summary>Obtiene el identificador de un destino, incluso si ya no admite pagos nuevos.</summary>
    public Task<int?> GetDestinationAsync(Guid destinationId, CancellationToken cancellationToken = default)
    {
        return db.Set<TransferDestination>().AsNoTracking().Where(x => x.PublicId == destinationId).Select(x => (int?)x.Id).SingleOrDefaultAsync(cancellationToken);
    }

    /// <summary>Resuelve una revisión y aplica la suscripción en la misma transacción cuando se aprueba.</summary>
#pragma warning disable S3776
    public async Task<VoucherResolutionResult> ResolveAsync(Guid publicId, Guid operatorId, bool approve, string reason, int? financialInstitutionId, string referenceHash, decimal? confirmedAmount, DateTime nowUtc, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message058);
        }

        var accountId = await db.Set<TransferVoucher>().AsNoTracking().Where(x => x.PublicId == publicId).Select(x => (int?)x.AccountId).SingleOrDefaultAsync(cancellationToken);
        if (accountId is null)
        {
            return VoucherResolutionResult.NotFound;
        }

        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken) : null;
        var account = db.Database.IsSqlServer()
            ? await db.Accounts.FromSql($"SELECT * FROM [Platform].[Account] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {accountId.Value}").SingleOrDefaultAsync(cancellationToken)
            : await db.Accounts.SingleOrDefaultAsync(x => x.Id == accountId, cancellationToken);
        var voucher = await db.Set<TransferVoucher>().Include(x => x.TransferDestination).Include(x => x.Order).ThenInclude(x => x.CustomProposal).ThenInclude(x => x.Request).SingleOrDefaultAsync(x => x.PublicId == publicId && x.AccountId == accountId, cancellationToken);
        var operatorName = await db.Users.SingleOrDefaultAsync(x => x.PublicId == operatorId && x.Active && x.MfaEnabled, cancellationToken);
        var authorized = operatorName is not null && await db.Set<PlatformUserPermission>().AnyAsync(x => x.UserId == operatorName.Id && x.User.Active && x.User.MfaEnabled && x.Active && x.Code == PlatformPermissions.PaymentsResolve && (x.ExpiresAt == null || x.ExpiresAt > DateTime.UtcNow), cancellationToken);
        if (account is null || !account.Active || voucher is null || !voucher.ReviewPending || !authorized || voucher.SentBy == operatorId || voucher.Order.AccountId != accountId)
        {
            return VoucherResolutionResult.Conflict;
        }

        if (approve)
        {
            var order = voucher.Order;
            var redemption = await db.Set<CouponRedemption>().SingleOrDefaultAsync(x => x.OrderId == order.Id, cancellationToken);
            if (redemption is not null && (order.SourcePeriodId is not null || redemption.AccountId != accountId || redemption.Status != CouponRedemptionStatus.Reserved || redemption.ReservationExpiresAt is null || voucher.CreatedAt >= redemption.ReservationExpiresAt))
            {
                return VoucherResolutionResult.Conflict;
            }

            var current = await db.Subscriptions.Where(x => x.AccountId == accountId && x.StartDate <= nowUtc).OrderByDescending(x => x.StartDate).ThenByDescending(x => x.Id).FirstOrDefaultAsync(cancellationToken);
            if (order.CustomProposalId is not null && (!CustomOrderValidator.Matches(order, voucher.SentBy, voucher.CreatedAt) || redemption is not null)
                || current is null || confirmedAmount != order.Amount || order.Amount <= 0 || string.IsNullOrEmpty(referenceHash) || financialInstitutionId is null
                || voucher.TransferDestination?.FinancialInstitutionId != financialInstitutionId || !await db.Set<FinancialInstitution>().AnyAsync(x => x.Id == financialInstitutionId, cancellationToken)
                || !Enum.TryParse<BillingCycle>(order.Cycle, out var cycle) || !Enum.IsDefined(cycle)
                || await db.Set<TransferVoucher>().AnyAsync(x => x.BankReferenceHash == referenceHash, cancellationToken))
            {
                return VoucherResolutionResult.Conflict;
            }

            DateTime start;
            DateTime end;
            if (order.SourcePeriodId is null)
            {
                if (current.Status != SubscriptionStatus.Test || await db.Subscriptions.AnyAsync(x => x.AccountId == accountId && x.Status == SubscriptionStatus.Active && (x.EndDate == null || x.EndDate > nowUtc), cancellationToken))
                {
                    return VoucherResolutionResult.Conflict;
                }

                start = nowUtc;
                end = cycle == BillingCycle.Monthly ? start.AddMonths(1) : start.AddYears(1);
            }
            else
            {
                var source = await db.Set<SubscriptionPeriod>().Include(x => x.Subscription).FirstOrDefaultAsync(x => x.Id == order.SourcePeriodId && x.AccountId == accountId, cancellationToken);
                if (source is null || source.BlockedByPayment || source.Subscription.Status != SubscriptionStatus.Active
                    || order.CustomProposalId is not null && !CustomOrderValidator.MatchesWithPeriod(order, source)
                    || source.Subscription.StartDate != source.Start || source.Subscription.EndDate != source.End
                    || order.ChangeAcceptedBy != voucher.SentBy || order.ChangeAcceptedAt is null || order.QuoteExpiresAt is null
                    || order.ChangeAcceptedAt > voucher.CreatedAt || voucher.CreatedAt >= order.QuoteExpiresAt
                    || order.ChangeOnFinish is null || order.ProposedStart is null || order.ProposedEnd is null
                    || order.ProposedStart >= order.ProposedEnd || await db.Subscriptions.AnyAsync(x => x.AccountId == accountId && x.StartDate > source.Start, cancellationToken))
                {
                    return VoucherResolutionResult.Conflict;
                }

                if (order.ChangeOnFinish == false && await new SubscriptionRepository(db).ObservedCreditAsync(accountId.Value, source.Id, cancellationToken))
                {
                    return VoucherResolutionResult.Conflict;
                }

                start = order.ProposedStart.Value;
                end = order.ProposedEnd.Value;
                if (order.ChangeOnFinish == true ? start != source.End || nowUtc > start : start < source.Start || start > nowUtc || start >= source.End || end != source.End || nowUtc >= end)
                {
                    return VoucherResolutionResult.Conflict;
                }

                if (order.ChangeOnFinish == false)
                {
                    source.Subscription.EndDate = start;
                }
            }

            var subscription = new Subscription { AccountId = accountId.Value, PlanId = order.PlanId, Status = SubscriptionStatus.Active, StartDate = start, EndDate = end };
            db.Set<SubscriptionPeriod>().Add(new SubscriptionPeriod { AccountId = accountId.Value, CustomProposalId = order.CustomProposalId, TransferVoucherId = voucher.Id, Subscription = subscription, PlanCode = order.PlanCode, PlanName = order.PlanName, Cycle = cycle, Amount = order.Amount, ValueForCredit = order.ChangeOnFinish == true ? order.Amount : order.ProposedCost ?? order.Amount, CycleReferencePrice = order.ProposedPeriodPrice ?? order.Amount + (redemption?.Discount ?? 0), Currency = "PEN", MaxCompanies = order.MaxCompanies, MaxUsers = order.MaxUsers, MaxMonthlyDocuments = order.MaxMonthlyDocuments, AllowsApi = order.AllowsApi, Start = start, End = end });
            voucher.BankReferenceHash = referenceHash;
            voucher.FinancialInstitutionId = financialInstitutionId;
            if (redemption is not null)
            {
                redemption.Status = CouponRedemptionStatus.Applied;
                db.Audits.Add(new AuditLog { AccountId = accountId, UserId = operatorName.Id, Action = "subscription.coupon.apply", Entity = nameof(SubscriptionOrder), EntityId = order.PublicId.ToString(), Date = nowUtc });
            }
        }

        voucher.ReviewPending = false;
        voucher.Approved = approve;
        voucher.ResolvedBy = operatorId;
        voucher.ResolvedAt = nowUtc;
        voucher.ResolutionReason = reason;
        db.Audits.Add(new AuditLog { AccountId = accountId, UserId = operatorName.Id, Action = approve ? "platform.vouchers.approve" : "platform.vouchers.rechazar", Entity = nameof(TransferVoucher), EntityId = publicId.ToString(), Date = nowUtc, Ip = client?.Ip is { Length: > 45 } ip ? ip[..45] : client?.Ip });

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }
        }
        catch (DbUpdateException ex) when (ex.InnerException is Microsoft.Data.SqlClient.SqlException sql && sql.Number is 2601 or 2627)
        {
            return VoucherResolutionResult.Conflict;
        }

        return VoucherResolutionResult.Resolved;
    }

    /// <summary>Lista revisiones resueltas con filtros opcionales, sin cargar el archivo.</summary>
    public async Task<(IReadOnlyList<TransferVoucher> Items, int Total)> ListResolvedAsync(Guid? accountId, bool? approved, int pageNumber, int size, CancellationToken cancellationToken = default)
    {
        var query = db.Set<TransferVoucher>().AsNoTracking().Where(x => !x.ReviewPending && x.Approved != null);
        if (accountId is not null)
        {
            query = query.Where(x => x.Account.PublicId == accountId.Value);
        }

        if (approved is not null)
        {
            query = query.Where(x => x.Approved == approved.Value);
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query.Include(x => x.Account).Include(x => x.Order).Include(x => x.TransferDestination).ThenInclude(x => x.FinancialInstitution).OrderByDescending(x => x.ResolvedAt).ThenByDescending(x => x.Id)
            .Skip((pageNumber - 1) * size).Take(size).ToListAsync(cancellationToken);

        return (items, total);
    }

    /// <summary>Lista vouchers pendientes para la revisión operativa de plataforma.</summary>
    public async Task<(IReadOnlyList<TransferVoucher> Items, int Total)> ListPendingAsync(int pageNumber, int size, CancellationToken cancellationToken = default)
    {
        var query = db.Set<TransferVoucher>().AsNoTracking().Where(x => x.ReviewPending);
        var total = await query.CountAsync(cancellationToken);
        var items = await query.Include(x => x.Account).Include(x => x.Order).Include(x => x.TransferDestination).ThenInclude(x => x.FinancialInstitution).OrderBy(x => x.CreatedAt).ThenBy(x => x.Id).Skip((pageNumber - 1) * size).Take(size).ToListAsync(cancellationToken);

        return (items, total);
    }

    /// <summary>Obtiene un voucher pendiente por su identificador público para revisión.</summary>
    public Task<TransferVoucher> GetPendingAsync(Guid publicId, CancellationToken cancellationToken = default)
    {
        return db.Set<TransferVoucher>().AsNoTracking().Include(x => x.TransferDestination).FirstOrDefaultAsync(x => x.PublicId == publicId && x.ReviewPending, cancellationToken);
    }

    /// <summary>Busca el voucher de una orden dentro de su cuenta titular.</summary>
    public Task<TransferVoucher> GetAsync(int accountId, long orderId, CancellationToken cancellationToken = default)
    {
        return db.Set<TransferVoucher>().AsNoTracking().Include(x => x.TransferDestination).FirstOrDefaultAsync(x => x.AccountId == accountId && x.SubscriptionOrderId == orderId, cancellationToken);
    }

    /// <summary>Registra un voucher privado si no hay otro pago pendiente en la cuenta.</summary>
#pragma warning disable S3776
    public async Task<TransferVoucher> RegisterAsync(TransferVoucher voucher, byte[] content, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message059);
        }

        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken) : null;
        var account = db.Database.IsSqlServer()
            ? await db.Accounts.FromSql($"SELECT * FROM [Platform].[Account] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {voucher.AccountId}").SingleOrDefaultAsync(cancellationToken)
            : await db.Accounts.SingleOrDefaultAsync(x => x.Id == voucher.AccountId, cancellationToken);
        var order = await db.Set<SubscriptionOrder>().AsNoTracking().Include(x => x.CustomProposal).ThenInclude(x => x.Request).FirstOrDefaultAsync(x => x.Id == voucher.SubscriptionOrderId && x.AccountId == voucher.AccountId, cancellationToken);
        var currentOwner = await db.UserAccounts.AnyAsync(x => x.AccountId == voucher.AccountId && x.IsOwner && x.User.Active && x.User.PublicId == voucher.SentBy, cancellationToken);
        if (account is null || !account.Active || order is null || !currentOwner)
        {
            return null;
        }

        var redemption = await db.Set<CouponRedemption>().AsNoTracking().FirstOrDefaultAsync(x => x.OrderId == order.Id && x.AccountId == voucher.AccountId, cancellationToken);
        PromoCoupon coupon = null;
        if (redemption is not null)
        {
            coupon = db.Database.IsSqlServer()
                ? await db.Set<PromoCoupon>().FromSql($"SELECT * FROM [Platform].[PromoCoupon] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {redemption.CouponId}").AsNoTracking().SingleOrDefaultAsync(cancellationToken)
                : await db.Set<PromoCoupon>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == redemption.CouponId, cancellationToken);
        }

        var existing = await GetAsync(voucher.AccountId, voucher.SubscriptionOrderId, cancellationToken);
        if (existing is not null)
        {
            return existing.HashSha256 == voucher.HashSha256 && existing.TransferDestinationId == voucher.TransferDestinationId ? existing : null;
        }

        var destinationId = voucher.TransferDestinationId;
        var destinationExists = destinationId > 0 && (db.Database.IsSqlServer()
            ? await db.Set<TransferDestination>().FromSql($"SELECT * FROM [Platform].[TransferDestination] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {destinationId}").AnyAsync(cancellationToken)
            : await db.Set<TransferDestination>().AnyAsync(x => x.Id == destinationId, cancellationToken));
        if (!destinationExists)
        {
            return null;
        }

        var current = await db.Subscriptions.AsNoTracking().Include(x => x.SubscriptionPeriod).Where(x => x.AccountId == voucher.AccountId).OrderByDescending(x => x.StartDate).ThenByDescending(x => x.Id).FirstOrDefaultAsync(cancellationToken);
        var pendingTransfer = await db.Set<TransferVoucher>().AnyAsync(x => x.AccountId == voucher.AccountId && x.ReviewPending, cancellationToken);
        var pendingPayment = await db.Set<PaymentAttempt>().AnyAsync(x => x.Status != PaymentAttemptStatus.ClosedWithoutPayment && x.Order.AccountId == voucher.AccountId && !db.Set<VerifiedPayment>().Any(p => p.PaymentAttemptId == x.Id && db.Set<SubscriptionPeriod>().Any(period => period.VerifiedPaymentId == p.Id)), cancellationToken);
        if (order.ChangeOnFinish == false && order.SourcePeriodId is { } sourceId && await new SubscriptionRepository(db).ObservedCreditAsync(voucher.AccountId, sourceId, cancellationToken))
        {
            return null;
        }

        var now = DateTime.UtcNow;
        var plan = await db.Plans.AsNoTracking().FirstOrDefaultAsync(x => x.Id == order.PlanId && x.Active, cancellationToken);
        var price = order.Cycle == BillingCycle.Monthly.ToString() ? plan?.MonthlyPrice : plan?.AnnualPrice;
        var validInitialPlan = order.SourcePeriodId is not null || order.CustomProposalId is not null || redemption is not null
            || Enum.TryParse<BillingCycle>(order.Cycle, out var initialCycle) && Enum.IsDefined(initialCycle) && plan is not null && price == order.Amount && plan.Code == order.PlanCode;
        var validChange = order.SourcePeriodId is not null && order.ChangeAcceptedBy == voucher.SentBy && order.ChangeAcceptedAt is not null
            && order.ChangeAcceptedAt <= now && order.QuoteExpiresAt > now && current?.Status == SubscriptionStatus.Active
            && current.SubscriptionPeriod is { BlockedByPayment: false } period && period.Id == order.SourcePeriodId
            && current.StartDate == period.Start && current.EndDate == period.End && period.End > now
            && (order.CustomProposalId is not null ? CustomOrderValidator.Matches(order, voucher.SentBy, now) && CustomOrderValidator.MatchesWithPeriod(order, period)
                : plan is not null && plan.Code == order.PlanCode && plan.Name == order.PlanName && price == order.ProposedPeriodPrice
                    && plan.MaxCompanies == order.MaxCompanies && plan.MaxUsers == order.MaxUsers && plan.MaxMonthlyDocuments == order.MaxMonthlyDocuments && plan.AllowsApi == order.AllowsApi);
        var validPromotion = redemption is null || order.SourcePeriodId is null && redemption.Status == CouponRedemptionStatus.Reserved
            && redemption.ReservationExpiresAt > now && coupon is { Active: true }
            && (coupon.AccountId == null || coupon.AccountId == voucher.AccountId) && (coupon.PlanId == null || coupon.PlanId == order.PlanId)
            && plan is not null && price == order.Amount + redemption.Discount && plan.Code == order.PlanCode
            && plan.MaxCompanies == order.MaxCompanies && plan.MaxUsers == order.MaxUsers && plan.MaxMonthlyDocuments == order.MaxMonthlyDocuments && plan.AllowsApi == order.AllowsApi;
        if (order.CustomProposalId is not null && (!CustomOrderValidator.Matches(order, voucher.SentBy, now) || redemption is not null)
            || !validInitialPlan || !validPromotion || current is null || (order.SourcePeriodId is null ? current.Status != SubscriptionStatus.Test : !validChange) || pendingTransfer || pendingPayment)
        {
            return null;
        }

        // El nombre es aleatorio y privado; si la base falla después de guardar, el archivo queda huérfano para limpieza operativa.
        voucher.CreatedAt = now;
        await storage.SaveAsync(voucher.Path, content, cancellationToken);
        db.Set<TransferVoucher>().Add(voucher);
        var sender = await db.Users.Where(x => x.PublicId == voucher.SentBy).Select(x => (int?)x.Id).FirstOrDefaultAsync(cancellationToken);
        db.Audits.Add(new AuditLog { AccountId = voucher.AccountId, UserId = sender, Action = AuditActions.RegisteredVoucher, Entity = nameof(SubscriptionOrder), EntityId = order.PublicId.ToString(), Date = now, Ip = client?.Ip is { Length: > 45 } ip ? ip[..45] : client?.Ip });
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return voucher;
    }
}