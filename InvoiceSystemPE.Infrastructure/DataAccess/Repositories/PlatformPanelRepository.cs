using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Sunat;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>Indicadores operativos sin cargar datos de tarjetas ni evidencias.</summary>
public sealed class PlatformPanelRepository(AppDbContext db) : IPlatformPanelRepository
{
    /// <summary>Lista pagos verificados de una cuenta, sin datos del medio de pago.</summary>
    public async Task<(bool Exists, IReadOnlyList<PlatformAccountPaymentDetail> Items, int Total)> ListAccountPaymentsAsync(Guid accountId, int pageNumber, int size, CancellationToken cancellationToken = default)
    {
        var exists = await db.Accounts.AsNoTracking().AnyAsync(c => c.PublicId == accountId, cancellationToken);
        if (!exists)
        {
            return (false, [], 0);
        }

        var query = db.Set<VerifiedPayment>().AsNoTracking().Where(p => p.PaymentAttempt.Order.Account.PublicId == accountId);
        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(p => p.VerifiedAt).ThenByDescending(p => p.Id).Skip((pageNumber - 1) * size).Take(size)
            .Select(p => new PlatformAccountPaymentDetail(p.PublicId, p.PaymentAttempt.Order.PublicId, p.PaymentAttempt.Method, p.Amount, p.Currency, p.VerifiedAt, db.Set<SubscriptionPeriod>().Any(period => period.VerifiedPaymentId == p.Id), p.ReturnedCents, p.DisputeDetected, p.ReversalDetected, p.RequiredReview)).ToListAsync(cancellationToken);

        return (true, items, total);
    }

    /// <summary>Lista períodos contratados de una cuenta existente, sin referencias de pago.</summary>
    public async Task<(bool Exists, IReadOnlyList<PlatformAccountPeriodDetail> Items, int Total)> ListAccountPeriodsAsync(Guid accountId, int pageNumber, int size, CancellationToken cancellationToken = default)
    {
        var exists = await db.Accounts.AsNoTracking().AnyAsync(c => c.PublicId == accountId, cancellationToken);
        if (!exists)
        {
            return (false, [], 0);
        }

        var query = db.Set<SubscriptionPeriod>().AsNoTracking().Where(p => p.Account.PublicId == accountId);
        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(p => p.Start).ThenByDescending(p => p.Id).Skip((pageNumber - 1) * size).Take(size)
            .Select(p => new PlatformAccountPeriodDetail(p.PlanCode, p.PlanName, p.Cycle, p.Amount, p.Currency, p.Start, p.End, p.BlockedByPayment, p.MaxCompanies, p.MaxUsers, p.MaxMonthlyDocuments, p.AllowsApi)).ToListAsync(cancellationToken);

        return (true, items, total);
    }

    /// <summary>Lista operaciones de tarjeta sin resolver sin exponer referencias protegidas.</summary>
    public async Task<(IReadOnlyList<PendingCardDetail> Items, int Total)> ListPendingCardsAsync(int pageNumber, int size, CancellationToken cancellationToken = default)
    {
        var query = db.Set<PaymentCard>().AsNoTracking().Where(x => x.Status == PaymentCardStatus.Preparing || x.Status == PaymentCardStatus.UnknownResult || x.RequestedDeletionAt != null && x.ConfirmedDeletionAt == null);
        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderBy(x => x.CreatedAt).ThenBy(x => x.Id).Skip((pageNumber - 1) * size).Take(size)
            .Select(x => new PendingCardDetail(x.PublicId, x.Account.PublicId, x.Account.Name, x.Status, x.CreatedAt, x.RequestedDeletionAt, x.ProtectedCustomer != null, x.ProtectedCard != null)).ToListAsync(cancellationToken);
        return (items, total);
    }

    /// <summary>Lista intentos sin período aplicado para su seguimiento administrativo.</summary>
    public async Task<(IReadOnlyList<PendingAttemptDetail> Items, int Total)> ListPendingAttemptsAsync(int pageNumber, int size, CancellationToken cancellationToken = default)
    {
        var query = db.Set<PaymentAttempt>().AsNoTracking().Where(x => x.Status != PaymentAttemptStatus.ClosedWithoutPayment && !db.Set<VerifiedPayment>().Any(p => p.PaymentAttemptId == x.Id && db.Set<SubscriptionPeriod>().Any(period => period.VerifiedPaymentId == p.Id)));
        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderBy(x => x.CreatedAt).ThenBy(x => x.Id).Skip((pageNumber - 1) * size).Take(size)
            .Select(x => new PendingAttemptDetail(x.PublicId, x.Order.PublicId, x.Order.Account.PublicId, x.Order.Account.Name, x.Method, x.Status, x.Order.Amount, x.CreatedAt, x.ExpiresAt, x.ProviderReference != null)).ToListAsync(cancellationToken);
        return (items, total);
    }

    /// <summary>Lista incidencias pendientes sin datos de tarjeta.</summary>
    public async Task<(IReadOnlyList<PaymentIncidentDetail> Items, int Total)> ListIncidentsAsync(int pageNumber, int size, CancellationToken cancellationToken = default)
    {
        var query = db.Set<VerifiedPayment>().AsNoTracking().Where(p => p.RequiredReview);
        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(p => p.VerifiedAt).ThenByDescending(p => p.Id)
            .Skip((pageNumber - 1) * size).Take(size)
            .Select(p => new PaymentIncidentDetail(p.PublicId, p.PaymentAttempt.Order.Account.PublicId, p.PaymentAttempt.Order.Account.Name, p.Amount, p.Currency, p.ReturnedCents, p.DisputeDetected, p.ReversalDetected, p.VerifiedAt))
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    /// <summary>Lista cuentas activas y su suscripción actual, con filtros operativos.</summary>
#pragma warning disable S3776
    public async Task<(IReadOnlyList<PlatformAccountDetail> Items, int Total)> ListAccountsAsync(string text, PlatformAccountStatus? status, int? expireInDays, int pageNumber, int size, DateTime nowUtc, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        var accounts = db.Accounts.AsNoTracking().Where(c => c.Active);
        if (!string.IsNullOrEmpty(text))
        {
            accounts = accounts.Where(c => c.Name.Contains(text) || c.ContactEmail.Contains(text));
        }

        var query = accounts.Select(c => new
        {
            c.Id,
            c.PublicId,
            c.Name,
            c.ContactEmail,
            SubscriptionStatus = db.Subscriptions.Where(s => s.AccountId == c.Id && s.StartDate <= nowUtc).OrderByDescending(s => s.StartDate).ThenByDescending(s => s.Id).Select(s => (SubscriptionStatus?)s.Status).FirstOrDefault(),
            Blocked = db.Subscriptions.Where(s => s.AccountId == c.Id && s.StartDate <= nowUtc).OrderByDescending(s => s.StartDate).ThenByDescending(s => s.Id).Select(s => s.SubscriptionPeriod != null && s.SubscriptionPeriod.BlockedByPayment).FirstOrDefault(),
            ExpiresAt = db.Subscriptions.Where(s => s.AccountId == c.Id && s.StartDate <= nowUtc).OrderByDescending(s => s.StartDate).ThenByDescending(s => s.Id).Select(s => s.Status == SubscriptionStatus.Test ? s.TestEnd : s.EndDate).FirstOrDefault(),
            PlanCode = db.Subscriptions.Where(s => s.AccountId == c.Id && s.StartDate <= nowUtc).OrderByDescending(s => s.StartDate).ThenByDescending(s => s.Id).Select(s => s.SubscriptionPeriod != null ? s.SubscriptionPeriod.PlanCode : s.Plan.Code).FirstOrDefault(),
            PlanName = db.Subscriptions.Where(s => s.AccountId == c.Id && s.StartDate <= nowUtc).OrderByDescending(s => s.StartDate).ThenByDescending(s => s.Id).Select(s => s.SubscriptionPeriod != null ? s.SubscriptionPeriod.PlanName : s.Plan.Name).FirstOrDefault(),
            Vouchers = db.Set<TransferVoucher>().Count(v => v.AccountId == c.Id && v.ReviewPending)
        }).Select(x => new
        {
            x.Id,
            x.PublicId,
            x.Name,
            x.ContactEmail,
            x.PlanCode,
            x.PlanName,
            x.ExpiresAt,
            x.Vouchers,
            Status = x.SubscriptionStatus == null ? PlatformAccountStatus.WithoutSubscription
                : x.Blocked || x.SubscriptionStatus == SubscriptionStatus.Suspended ? PlatformAccountStatus.Suspended
                : x.SubscriptionStatus == SubscriptionStatus.Canceled ? PlatformAccountStatus.Canceled
                : x.SubscriptionStatus == SubscriptionStatus.Expired || x.SubscriptionStatus == SubscriptionStatus.Test && x.ExpiresAt == null || x.ExpiresAt != null && x.ExpiresAt <= nowUtc ? PlatformAccountStatus.Expired
                : x.SubscriptionStatus == SubscriptionStatus.Test ? PlatformAccountStatus.Test
                : x.SubscriptionStatus == SubscriptionStatus.Active ? PlatformAccountStatus.Active
                : PlatformAccountStatus.Unknown
        });

        if (status is not null)
        {
            query = query.Where(x => x.Status == status.Value);
        }

        if (expireInDays is not null)
        {
            var limit = nowUtc.AddDays(expireInDays.Value);
            query = query.Where(x => (x.Status == PlatformAccountStatus.Test || x.Status == PlatformAccountStatus.Active) && x.ExpiresAt != null && x.ExpiresAt > nowUtc && x.ExpiresAt <= limit);
        }

        var total = await query.CountAsync(cancellationToken);
        var page = await query.OrderBy(x => x.Name).ThenBy(x => x.Id).Skip((pageNumber - 1) * size).Take(size).ToListAsync(cancellationToken);
        var items = page.Select(x => new PlatformAccountDetail(x.PublicId, x.Name, x.ContactEmail, x.Status, x.PlanCode, x.PlanName, x.ExpiresAt, x.Vouchers)).ToList();

        return (items, total);
    }

    /// <summary>Consulta estados e importes aplicados sin exponer información de tarjetas.</summary>
#pragma warning disable S3776
    public async Task<PlatformSummary> GetAsync(DateTime nowUtc, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        var accounts = db.Accounts.AsNoTracking().Where(c => c.Active).Select(c => new
        {
            Status = db.Subscriptions.Where(s => s.AccountId == c.Id && s.StartDate <= nowUtc).OrderByDescending(s => s.StartDate).ThenByDescending(s => s.Id).Select(s => (SubscriptionStatus?)s.Status).FirstOrDefault(),
            TestEnd = db.Subscriptions.Where(s => s.AccountId == c.Id && s.StartDate <= nowUtc).OrderByDescending(s => s.StartDate).ThenByDescending(s => s.Id).Select(s => s.TestEnd).FirstOrDefault(),
            EndDate = db.Subscriptions.Where(s => s.AccountId == c.Id && s.StartDate <= nowUtc).OrderByDescending(s => s.StartDate).ThenByDescending(s => s.Id).Select(s => s.EndDate).FirstOrDefault(),
            Blocked = db.Subscriptions.Where(s => s.AccountId == c.Id && s.StartDate <= nowUtc).OrderByDescending(s => s.StartDate).ThenByDescending(s => s.Id).Select(s => s.SubscriptionPeriod != null && s.SubscriptionPeriod.BlockedByPayment).FirstOrDefault()
        });
        var total = await accounts.CountAsync(cancellationToken);
        var test = await accounts.CountAsync(c => !c.Blocked && c.Status == SubscriptionStatus.Test && c.TestEnd != null && c.TestEnd > nowUtc, cancellationToken);
        var activeItems = await accounts.CountAsync(c => !c.Blocked && c.Status == SubscriptionStatus.Active && (c.EndDate == null || c.EndDate > nowUtc), cancellationToken);
        var expiredItems = await accounts.CountAsync(c => !c.Blocked && (c.Status == SubscriptionStatus.Expired || c.Status == SubscriptionStatus.Test && (c.TestEnd == null || c.TestEnd <= nowUtc) || c.Status == SubscriptionStatus.Active && c.EndDate != null && c.EndDate <= nowUtc), cancellationToken);
        var canceled = await accounts.CountAsync(c => !c.Blocked && c.Status == SubscriptionStatus.Canceled, cancellationToken);
        var suspended = await accounts.CountAsync(c => c.Blocked || c.Status == SubscriptionStatus.Suspended, cancellationToken);
        var withoutSubscription = await accounts.CountAsync(c => c.Status == null, cancellationToken);
        var vouchers = await db.Set<TransferVoucher>().CountAsync(x => x.ReviewPending, cancellationToken);
        var withoutApply = await db.Set<PaymentAttempt>().CountAsync(x => !db.Set<VerifiedPayment>().Any(p => p.PaymentAttemptId == x.Id && db.Set<SubscriptionPeriod>().Any(period => period.VerifiedPaymentId == p.Id)), cancellationToken);
        var ambiguous = await db.Set<PaymentAttempt>().CountAsync(x => x.Status == PaymentAttemptStatus.UnknownResult, cancellationToken);
        var monthStart = new DateTime(nowUtc.Year, nowUtc.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var monthEnd = monthStart.AddMonths(1);
        var periods = db.Set<SubscriptionPeriod>().Where(x => x.Start >= monthStart && x.Start < monthEnd && x.Start <= nowUtc && x.Currency == "PEN");
        var periodQuantity = await periods.CountAsync(cancellationToken);
        var periodAmount = await periods.SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0;

        return new PlatformSummary(nowUtc, total, test, activeItems, expiredItems, canceled, suspended, withoutSubscription, vouchers, withoutApply, ambiguous, periodQuantity, periodAmount);
    }

    /// <summary>Indicadores por mes calendario de Perú, del más antiguo al actual (incluido, hasta la fecha).</summary>
    public async Task<IReadOnlyList<PlatformMonthlyTrend>> TrendsAsync(int months, DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        var peruNow = nowUtc + PeruTime.DifferenceUtc;
        var firstMonth = new DateTime(peruNow.Year, peruNow.Month, 1, 0, 0, 0, DateTimeKind.Unspecified).AddMonths(1 - months);
        var fromUtc = DateTime.SpecifyKind(firstMonth - PeruTime.DifferenceUtc, DateTimeKind.Utc);

        var newAccounts = await db.Accounts.AsNoTracking().Where(c => c.CreatedAt >= fromUtc && c.CreatedAt <= nowUtc).Select(c => c.CreatedAt).ToListAsync(cancellationToken);
        var periods = db.Set<SubscriptionPeriod>().AsNoTracking();
        var byAccount = await periods.GroupBy(p => p.AccountId)
            .Select(g => new { First = g.Min(p => p.Start), Last = g.Max(p => p.End) })
            .Where(x => x.First >= fromUtc || x.Last >= fromUtc)
            .ToListAsync(cancellationToken);
        var appliedItems = await periods.Where(p => p.Currency == "PEN" && p.Start >= fromUtc && p.Start <= nowUtc).Select(p => new { p.Start, p.Amount }).ToListAsync(cancellationToken);
        var payments = await db.Set<VerifiedPayment>().AsNoTracking().Where(p => p.Currency == "PEN" && p.VerifiedAt >= fromUtc && p.VerifiedAt <= nowUtc)
            .Select(p => new { p.VerifiedAt, p.Amount, p.ReturnedCents }).ToListAsync(cancellationToken);

        // Mes de Perú (año * 12 + mes) de una fecha UTC.
        static int PeruMonth(DateTime utc)
        {
            var date = utc + PeruTime.DifferenceUtc;
            return date.Year * 12 + date.Month;
        }

        var result = new List<PlatformMonthlyTrend>(months);
        for (var i = 0; i < months; i++)
        {
            var month = firstMonth.AddMonths(i);
            var password = month.Year * 12 + month.Month;
            var monthPeriods = appliedItems.Where(p => PeruMonth(p.Start) == password).ToList();
            result.Add(new PlatformMonthlyTrend(month.Year, month.Month,
                newAccounts.Count(c => PeruMonth(c) == password),
                byAccount.Count(c => c.First <= nowUtc && PeruMonth(c.First) == password),
                byAccount.Count(c => c.Last <= nowUtc && PeruMonth(c.Last) == password),
                monthPeriods.Count,
                monthPeriods.Sum(p => p.Amount),
                payments.Where(p => PeruMonth(p.VerifiedAt) == password).Sum(p => p.Amount - p.ReturnedCents / 100m)));
        }

        return result;
    }
}