using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>Registro idempotente de pagos verificados con el proveedor.</summary>
public sealed class VerifiedPaymentRepository(AppDbContext db) : IVerifiedPaymentRepository
{
    /// <summary>Busca la verificación vinculada al intento.</summary>
    public Task<VerifiedPayment> GetAsync(long attemptId, CancellationToken cancellationToken = default)
    {
        return db.Set<VerifiedPayment>().AsNoTracking().FirstOrDefaultAsync(x => x.PaymentAttemptId == attemptId, cancellationToken);
    }

    /// <summary>Guarda la verificación o devuelve la ya registrada por otra solicitud.</summary>
    public async Task<VerifiedPayment> RegisterAsync(VerifiedPayment payment, CancellationToken cancellationToken = default)
    {
        db.Set<VerifiedPayment>().Add(payment);
        // La auditoría se guarda en el mismo SaveChanges: si el pago ya existía (reintento), tampoco se duplica.
        var attempt = await db.Set<PaymentAttempt>().AsNoTracking().Where(x => x.Id == payment.PaymentAttemptId).Select(x => new { x.Order.AccountId, x.Method, x.Status }).FirstOrDefaultAsync(cancellationToken);
        if (attempt?.Status == PaymentAttemptStatus.ClosedWithoutPayment)
        {
            // Llegó un cobro después de cerrar el intento: se conserva para revisión (devolución o aplicación manual) y no activa nada.
            payment.RequiredReview = true;
        }

        var audit = new AuditLog
        {
            AccountId = attempt?.AccountId,
            Action = AuditActions.RegisteredVerifiedPayment,
            Entity = nameof(VerifiedPayment),
            EntityId = payment.PublicId.ToString(),
            Date = payment.VerifiedAt,
            Detail = JsonSerializer.Serialize(new { Method = attempt?.Method.ToString(), payment.Amount, payment.Currency, payment.RequiredReview })
        };
        db.Audits.Add(audit);
        try
        {
            await db.SaveChangesAsync(cancellationToken);

            return payment;
        }
        catch (DbUpdateException)
        {
            db.Entry(payment).State = EntityState.Detached;
            db.Entry(audit).State = EntityState.Detached;
            var existing = await GetAsync(payment.PaymentAttemptId, cancellationToken);
            if (existing is null)
            {
                throw;
            }

            return existing;
        }
    }
}