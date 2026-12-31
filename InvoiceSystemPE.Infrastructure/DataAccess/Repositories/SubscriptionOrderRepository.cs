using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>Persiste solicitudes comerciales con protección contra reintentos concurrentes.</summary>
public sealed class SubscriptionOrderRepository(AppDbContext db) : ISubscriptionOrderRepository
{
    /// <summary>Obtiene una orden propia para actualizarla dentro del bloqueo de cuenta.</summary>
    public Task<SubscriptionOrder> GetForUpdateAsync(int accountId, Guid orderId, CancellationToken cancellationToken = default)
    {
        return db.Set<SubscriptionOrder>().Include(x => x.CustomProposal).ThenInclude(x => x.Request).FirstOrDefaultAsync(x => x.AccountId == accountId && x.PublicId == orderId, cancellationToken);
    }

    /// <summary>
    /// Guarda los cambios. Devuelve <c>false</c> si otro proceso modificó el comprobante al mismo tiempo (por ejemplo,
    /// la API y el Worker intentando enviarlo a la vez); en ese caso no se guardó nada.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Consulta una página de órdenes y sus pagos exclusivamente para la cuenta indicada.</summary>
    public async Task<(IReadOnlyList<OrderWithPayment> Items, int Total)> ListAsync(int accountId, int pageNumber, int size, CancellationToken cancellationToken = default)
    {
        var query = db.Set<SubscriptionOrder>().AsNoTracking().Where(x => x.AccountId == accountId);
        var total = await query.CountAsync(cancellationToken);
        var orders = await query.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id).Skip((pageNumber - 1) * size).Take(size).ToListAsync(cancellationToken);
        var ids = orders.Select(x => x.Id).ToArray();
        var redemptions = await db.Set<CouponRedemption>().AsNoTracking().Include(x => x.Coupon).Where(x => x.AccountId == accountId && ids.Contains(x.OrderId)).ToListAsync(cancellationToken);
        var attempts = await db.Set<PaymentAttempt>().AsNoTracking().Where(x => ids.Contains(x.SubscriptionOrderId)).ToListAsync(cancellationToken);
        var idsAttempts = attempts.Select(x => x.Id).ToArray();
        var payments = await db.Set<VerifiedPayment>().AsNoTracking().Where(x => idsAttempts.Contains(x.PaymentAttemptId)).ToListAsync(cancellationToken);
        var idsPayments = payments.Select(x => x.Id).ToArray();
        var vouchers = await db.Set<TransferVoucher>().AsNoTracking().Include(x => x.TransferDestination).Where(x => x.AccountId == accountId && ids.Contains(x.SubscriptionOrderId)).ToListAsync(cancellationToken);
        var idsVouchers = vouchers.Select(x => x.Id).ToArray();
        var periods = await db.Set<SubscriptionPeriod>().AsNoTracking().Where(x => x.AccountId == accountId && (x.VerifiedPaymentId != null && idsPayments.Contains(x.VerifiedPaymentId.Value) || x.TransferVoucherId != null && idsVouchers.Contains(x.TransferVoucherId.Value) || x.ChangeOrderWithoutChargeId != null && ids.Contains(x.ChangeOrderWithoutChargeId.Value))).ToListAsync(cancellationToken);
        var items = orders.Select(order =>
        {
            var attempt = attempts.FirstOrDefault(x => x.SubscriptionOrderId == order.Id);
            var payment = attempt is null ? null : payments.FirstOrDefault(x => x.PaymentAttemptId == attempt.Id);
            var voucher = vouchers.FirstOrDefault(x => x.SubscriptionOrderId == order.Id);
            var period = periods.FirstOrDefault(x => payment is not null && x.VerifiedPaymentId == payment.Id || voucher is not null && x.TransferVoucherId == voucher.Id || x.ChangeOrderWithoutChargeId == order.Id);

            return new OrderWithPayment(order, attempt, payment, period, redemptions.FirstOrDefault(x => x.OrderId == order.Id), voucher);
        }).ToList();

        return (items, total);
    }

    /// <summary>Busca una solicitud por la clave única de la cuenta.</summary>
    public Task<SubscriptionOrder> SearchByIdempotencyKeyAsync(int accountId, Guid idempotencyKey, CancellationToken cancellationToken = default)
    {
        return db.Set<SubscriptionOrder>().AsNoTracking().FirstOrDefaultAsync(x => x.AccountId == accountId && x.IdempotencyKey == idempotencyKey, cancellationToken);
    }

    /// <summary>Guarda una nueva orden o recupera la orden que ganó una creación concurrente.</summary>
    public async Task<SubscriptionOrder> CreateAsync(SubscriptionOrder order, CancellationToken cancellationToken = default)
    {
        db.Set<SubscriptionOrder>().Add(order);
        try
        {
            await db.SaveChangesAsync(cancellationToken);

            return order;
        }
        catch (DbUpdateException)
        {
            db.Entry(order).State = EntityState.Detached;
            var existing = await SearchByIdempotencyKeyAsync(order.AccountId, order.IdempotencyKey, cancellationToken);
            if (existing is null)
            {
                throw;
            }

            return existing;
        }
    }
}