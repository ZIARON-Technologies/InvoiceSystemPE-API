using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>
/// Implementación de <see cref="ISubscriptionRepository"/> con Entity Framework Core.
/// </summary>
public sealed class SubscriptionRepository(AppDbContext db, TimeProvider clock = null) : ISubscriptionRepository
{
    /// <summary>Comprueba si el crédito propio o heredado de un período tiene una devolución registrada.</summary>
    public async Task<bool> ObservedCreditAsync(int accountId, long periodId, CancellationToken cancellationToken = default)
    {
        var visited = new HashSet<long>();
        while (periodId > 0 && visited.Add(periodId))
        {
            var period = await db.Set<SubscriptionPeriod>().AsNoTracking().Where(p => p.AccountId == accountId && p.Id == periodId)
                .Select(p => new
                {
                    Returned = p.VerifiedPayment != null && p.VerifiedPayment.ReturnedCents > 0,
                    PaymentSource = p.VerifiedPayment != null && p.VerifiedPayment.PaymentAttempt.Order.ChangeOnFinish == false && p.VerifiedPayment.PaymentAttempt.Order.ProposedCredit > 0 ? p.VerifiedPayment.PaymentAttempt.Order.SourcePeriodId : null,
                    VoucherSource = p.TransferVoucher != null && p.TransferVoucher.Order.ChangeOnFinish == false && p.TransferVoucher.Order.ProposedCredit > 0 ? p.TransferVoucher.Order.SourcePeriodId : null,
                    FreeSource = p.ChangeOrderWithoutCharge != null && p.ChangeOrderWithoutCharge.ChangeOnFinish == false && p.ChangeOrderWithoutCharge.ProposedCredit > 0 ? p.ChangeOrderWithoutCharge.SourcePeriodId : null
                }).SingleOrDefaultAsync(cancellationToken);
            if (period is null || period.Returned)
            {
                return true;
            }

            var source = period.PaymentSource ?? period.VoucherSource ?? period.FreeSource;
            if (source is null)
            {
                return false;
            }

            periodId = source.Value;
        }

        return true;
    }

    /// <summary>Lista los planes comerciales activos sin revelar datos de otras cuentas.</summary>
    public async Task<IReadOnlyList<SubscriptionPlan>> ListPlansAsync(CancellationToken cancellationToken = default)
    {
        return await db.Plans.AsNoTracking().AsSplitQuery().Include(p => p.Benefits).Include(p => p.Translations).ThenInclude(t => t.Language).Include(p => p.Translations).ThenInclude(t => t.Benefits).Where(p => p.Active).OrderBy(p => p.Order).ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="accountId">Valor de entrada 'accountId'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<Subscription> CurrentAsync(int accountId, CancellationToken cancellationToken = default)
    {
        var now = (clock ?? TimeProvider.System).GetUtcNow().UtcDateTime;
        return db.Subscriptions.AsNoTracking().Include(s => s.Plan).Include(s => s.SubscriptionPeriod).ThenInclude(p => p.CustomProposal).ThenInclude(p => p.Request).Where(s => s.AccountId == accountId && s.StartDate <= now).OrderByDescending(s => s.StartDate).ThenByDescending(s => s.Id).FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="accountId">Valor de entrada 'accountId'.</param>
    /// <param name="fromUtc">Valor de entrada 'fromUtc'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <param name="untilUtc">Fin del rango (UTC, sin incluir).</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<(int Companies, int Users, int MonthDocuments)> UsagesAsync(int accountId, DateTime fromUtc, DateTime untilUtc, CancellationToken cancellationToken = default)
    {
        var companies = await db.Companies.CountAsync(e => e.AccountId == accountId && e.Active, cancellationToken);
        var accountUsers = db.UserAccounts.Where(u => u.AccountId == accountId).Select(u => u.UserId);
        var usersWithAccess = db.UserCompanies.IgnoreQueryFilters()
            .Where(a => a.Company.AccountId == accountId && a.Company.Active && a.VoidedAt == null)
            .Select(a => a.UserId);
        var users = await accountUsers.Concat(usersWithAccess).Distinct().CountAsync(cancellationToken);
        var documents = await db.Documents.IgnoreQueryFilters().CountAsync(c => c.Company.AccountId == accountId && c.CreatedAt >= fromUtc && c.CreatedAt < untilUtc, cancellationToken);
        documents += await db.DespatchAdvices.IgnoreQueryFilters().CountAsync(g => g.Company.AccountId == accountId && g.CreatedAt >= fromUtc && g.CreatedAt < untilUtc, cancellationToken);

        return (companies, users, documents);
    }

    /// <summary>
    /// Indica si una persona ya consume el cupo de usuarios de la cuenta por administrarla o por tener acceso vigente
    /// a cualquiera de sus empresas.
    /// </summary>
    /// <param name="accountId">Cuenta dueña de las empresas.</param>
    /// <param name="userId">Persona a consultar.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns><see langword="true"/> si la persona ya está incluida en el cupo.</returns>
    public async Task<bool> QuotaUsaUserAsync(int accountId, int userId, CancellationToken cancellationToken = default)
    {
        if (await db.UserAccounts.AnyAsync(u => u.AccountId == accountId && u.UserId == userId, cancellationToken))
        {
            return true;
        }

        return await db.UserCompanies.IgnoreQueryFilters()
            .AnyAsync(a => a.Company.AccountId == accountId && a.Company.Active && a.UserId == userId && a.VoidedAt == null, cancellationToken);
    }
}