using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using Microsoft.EntityFrameworkCore;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>Consulta las suscripciones por vencer y registra sus avisos en la auditoría.</summary>
public sealed class RenewalNoticeRepository(AppDbContext db) : IRenewalNoticeRepository
{
    /// <summary>
    /// Suscripciones activas y pagadas de cuentas activas cuyo período termina en el rango indicado, sin un período
    /// siguiente ya contratado ni bloqueo por pago.
    /// </summary>
    /// <param name="from">Inicio UTC del rango (inclusive).</param>
    /// <param name="until">Fin UTC del rango (exclusivo).</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Suscripciones por vencer con los propietarios a quienes avisar.</returns>
    public async Task<IReadOnlyList<ExpiringSubscription>> ExpiringAsync(DateTime from, DateTime until, CancellationToken cancellationToken = default)
    {
        var rows = await db.Subscriptions.AsNoTracking()
            .Where(s => s.Status == SubscriptionStatus.Active && s.EndDate != null && s.EndDate >= from && s.EndDate < until
                && s.Account.Active && s.SubscriptionPeriod != null && !s.SubscriptionPeriod.BlockedByPayment
                && !db.Subscriptions.Any(x => x.AccountId == s.AccountId && x.Id != s.Id && x.StartDate >= s.EndDate))
            .Select(s => new
            {
                s.AccountId,
                Name = s.SubscriptionPeriod.PlanName,
                Expires = s.EndDate.Value,
                Owners = db.UserAccounts
                    .Where(c => c.AccountId == s.AccountId && c.IsOwner && c.User.Active)
                    .Select(c => new { c.User.Email, c.User.Names })
                    .ToList()
            })
            .ToListAsync(cancellationToken);

        return [.. rows.Select(f => new ExpiringSubscription(f.AccountId, f.Name, f.Expires, [.. f.Owners.Select(p => (p.Email, p.Names))]))];
    }

    /// <summary>Indica si el aviso ya se registró para la cuenta desde la fecha indicada.</summary>
    /// <param name="accountId">Cuenta avisada.</param>
    /// <param name="action">Acción de auditoría del aviso.</param>
    /// <param name="from">Inicio UTC del día del aviso.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns><see langword="true"/> si el aviso ya salió.</returns>
    public Task<bool> RegisteredNoticeAsync(int accountId, string action, DateTime from, CancellationToken cancellationToken = default)
    {
        return db.Audits.AnyAsync(a => a.AccountId == accountId && a.CompanyId == null && a.Action == action && a.Date >= from, cancellationToken);
    }

    /// <summary>Deja constancia del aviso en la auditoría de la cuenta.</summary>
    /// <param name="accountId">Cuenta avisada.</param>
    /// <param name="action">Acción de auditoría del aviso.</param>
    /// <param name="dateUtc">Fecha UTC del registro.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Tarea de la operación.</returns>
    public async Task RegisterNoticeAsync(int accountId, string action, DateTime dateUtc, CancellationToken cancellationToken = default)
    {
        db.Audits.Add(new AuditLog { AccountId = accountId, Action = action, Entity = nameof(Subscription), Date = dateUtc });
        await db.SaveChangesAsync(cancellationToken);
    }
}