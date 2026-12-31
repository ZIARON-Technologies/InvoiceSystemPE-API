using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Text.Json;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>Guarda reglas promocionales y su auditoría sin aplicar descuentos.</summary>
public sealed class CouponRepository(AppDbContext db, TimeProvider clock = null) : ICouponRepository
{
    /// <summary>Busca la promoción aplicada al período y sus renovaciones consecutivas del mismo plan.</summary>
    public async Task<PeriodPromotion> GetPeriodPromotionAsync(int accountId, long periodId, CancellationToken cancellationToken = default)
    {
        var visited = new HashSet<long>();
        string planCode = null;
        string cycle = null;
        DateTime? nextStart = null;
        while (visited.Add(periodId))
        {
            var period = await db.Set<SubscriptionPeriod>().AsNoTracking().FirstOrDefaultAsync(x => x.AccountId == accountId && x.Id == periodId, cancellationToken);
            if (period is null || planCode is not null && (period.PlanCode != planCode || period.Cycle.ToString() != cycle || period.End != nextStart))
            {
                return null;
            }

            planCode ??= period.PlanCode;
            cycle ??= period.Cycle.ToString();
            var orderId = period.ChangeOrderWithoutChargeId;
            if (period.VerifiedPaymentId is { } paymentId)
            {
                orderId = await db.Set<VerifiedPayment>().AsNoTracking().Where(x => x.Id == paymentId && x.PaymentAttempt.Order.AccountId == accountId).Select(x => (long?)x.PaymentAttempt.SubscriptionOrderId).FirstOrDefaultAsync(cancellationToken);
            }
            else if (period.TransferVoucherId is { } voucherId)
            {
                orderId = await db.Set<TransferVoucher>().AsNoTracking().Where(x => x.Id == voucherId && x.AccountId == accountId).Select(x => (long?)x.SubscriptionOrderId).FirstOrDefaultAsync(cancellationToken);
            }

            if (orderId is null)
            {
                return null;
            }

            var redemption = await db.Set<CouponRedemption>().AsNoTracking().Include(x => x.Coupon).FirstOrDefaultAsync(x => x.AccountId == accountId && x.OrderId == orderId && x.Status == CouponRedemptionStatus.Applied, cancellationToken);
            if (redemption?.Coupon is not null)
            {
                return new PeriodPromotion(redemption.Coupon.Code, redemption.Percentage, redemption.Coupon.DurationDays, redemption.Coupon.DurationMonths, period.Start);
            }

            var order = await db.Set<SubscriptionOrder>().AsNoTracking().FirstOrDefaultAsync(x => x.Id == orderId && x.AccountId == accountId, cancellationToken);
            if (order?.ChangeOnFinish != true || order.SourcePeriodId is null)
            {
                return null;
            }

            nextStart = period.Start;
            periodId = order.SourcePeriodId.Value;
        }

        return null;
    }

    /// <summary>Obtiene el desglose de una reserva de una cuenta y orden.</summary>
    public Task<CouponRedemption> GetReservationAsync(int accountId, long orderId, CancellationToken cancellationToken = default)
    {
        return db.Set<CouponRedemption>().AsNoTracking().Include(x => x.Coupon).FirstOrDefaultAsync(x => x.AccountId == accountId && x.OrderId == orderId, cancellationToken);
    }

    /// <summary>Libera una reserva propia solo si no existe intento de pago ni voucher.</summary>
    public async Task<bool> ReleaseReservationAsync(int accountId, Guid ownerId, Guid orderId, DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message031);
        }

        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken) : null;
        var account = db.Database.IsSqlServer()
            ? await db.Accounts.FromSql($"SELECT * FROM [Platform].[Account] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {accountId}").SingleOrDefaultAsync(cancellationToken)
            : await db.Accounts.SingleOrDefaultAsync(x => x.Id == accountId, cancellationToken);
        var owner = await db.UserAccounts.AsNoTracking().FirstOrDefaultAsync(x => x.AccountId == accountId && x.IsOwner && x.User.Active && x.User.PublicId == ownerId, cancellationToken);
        var couponId = await db.Set<CouponRedemption>().AsNoTracking().Where(x => x.AccountId == accountId && x.Order.PublicId == orderId).Select(x => (long?)x.CouponId).FirstOrDefaultAsync(cancellationToken);
        if (account is not { Active: true } || owner is null || couponId is null)
        {
            return false;
        }

        var coupon = db.Database.IsSqlServer()
            ? await db.Set<PromoCoupon>().FromSql($"SELECT * FROM [Platform].[PromoCoupon] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {couponId.Value}").SingleOrDefaultAsync(cancellationToken)
            : await db.Set<PromoCoupon>().SingleOrDefaultAsync(x => x.Id == couponId, cancellationToken);
        var redemption = await db.Set<CouponRedemption>().Include(x => x.Order).FirstOrDefaultAsync(x => x.AccountId == accountId && x.CouponId == couponId && x.Order.PublicId == orderId, cancellationToken);
        if (redemption is not null)
        {
            await db.Entry(redemption).ReloadAsync(cancellationToken);
        }

        if (coupon is null || redemption is null || redemption.Status == CouponRedemptionStatus.Applied
            || await db.Set<PaymentAttempt>().AnyAsync(x => x.SubscriptionOrderId == redemption.OrderId, cancellationToken)
            || await db.Set<TransferVoucher>().AnyAsync(x => x.SubscriptionOrderId == redemption.OrderId && (x.ReviewPending || x.Approved != false), cancellationToken))
        {
            return false;
        }

        if (redemption.Status == CouponRedemptionStatus.Reserved)
        {
            redemption.Status = CouponRedemptionStatus.Released;
            db.Audits.Add(new AuditLog { AccountId = accountId, UserId = owner.UserId, Action = "subscription.coupon.release", Entity = nameof(SubscriptionOrder), EntityId = orderId.ToString(), Date = nowUtc });
            await db.SaveChangesAsync(cancellationToken);
        }
        else if (redemption.Status != CouponRedemptionStatus.Released)
        {
            return false;
        }

        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return true;
    }

    /// <summary>
    /// Libera reservas vencidas antes de <paramref name="expiredBeforeOf"/> cuyas órdenes no tienen pagos en curso (sin
    /// intentos o solo cerrados sin pago) ni vouchers pendientes o aprobados, para devolver el cupo del cupón.
    /// </summary>
    /// <returns>Cantidad de reservas liberadas.</returns>
    public async Task<int> ReleaseExpiredReservationsAsync(DateTime expiredBeforeOf, int max, DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message031);
        }

        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken) : null;
        var reservations = await db.Set<CouponRedemption>().Include(x => x.Order)
            .Where(x => x.Status == CouponRedemptionStatus.Reserved && x.ReservationExpiresAt != null && x.ReservationExpiresAt < expiredBeforeOf
                && !db.Set<PaymentAttempt>().Any(i => i.SubscriptionOrderId == x.OrderId && i.Status != PaymentAttemptStatus.ClosedWithoutPayment)
                && !db.Set<TransferVoucher>().Any(v => v.SubscriptionOrderId == x.OrderId && (v.ReviewPending || v.Approved != false)))
            .OrderBy(x => x.ReservationExpiresAt).ThenBy(x => x.Id)
            .Take(max)
            .ToListAsync(cancellationToken);
        foreach (var reservation in reservations)
        {
            reservation.Status = CouponRedemptionStatus.Released;
            db.Audits.Add(new AuditLog { AccountId = reservation.AccountId, Action = "subscription.coupon.release-expired", Entity = nameof(SubscriptionOrder), EntityId = reservation.Order.PublicId.ToString(), Date = nowUtc });
        }

        if (reservations.Count > 0)
        {
            await db.SaveChangesAsync(cancellationToken);
        }

        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return reservations.Count;
    }

    /// <summary>Indica si la orden tiene una reserva promocional, incluso si se liberó.</summary>
    public Task<bool> OrderHasCouponAsync(long orderId, CancellationToken cancellationToken = default)
    {
        return db.Set<CouponRedemption>().AnyAsync(x => x.OrderId == orderId, cancellationToken);
    }

    /// <summary>Reserva un uso y crea su orden atómicamente o devuelve la reserva idempotente.</summary>
    public async Task<CouponRedemption> ReserveOrderAsync(CouponReservationRequest request, CancellationToken cancellationToken = default)
    {
        if (request is null || request.AccountId <= 0 || request.OwnerId == Guid.Empty || request.IdempotencyKey == Guid.Empty
            || !Enum.IsDefined(request.Cycle) || string.IsNullOrWhiteSpace(request.CouponCode) || string.IsNullOrWhiteSpace(request.PlanCode)
            || request.ExpectedPrice <= 0 || request.ExpectedDiscount < 0 || request.ExpectedDiscount > request.ExpectedPrice)
        {
            return null;
        }

        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message032);
        }

        // Los bloqueos explícitos de cuenta y cupón duran hasta el commit; el resto de lecturas no toma rangos serializables.
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken) : null;
        var account = db.Database.IsSqlServer()
            ? await db.Accounts.FromSql($"SELECT * FROM [Platform].[Account] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {request.AccountId}").SingleOrDefaultAsync(cancellationToken)
            : await db.Accounts.SingleOrDefaultAsync(x => x.Id == request.AccountId, cancellationToken);
        var owner = await db.UserAccounts.AsNoTracking().FirstOrDefaultAsync(x => x.AccountId == request.AccountId && x.IsOwner && x.User.Active && x.User.PublicId == request.OwnerId, cancellationToken);
        if (account is not { Active: true } || owner is null)
        {
            return null;
        }

        var previousOrder = await db.Set<SubscriptionOrder>().AsNoTracking().FirstOrDefaultAsync(x => x.AccountId == request.AccountId && x.IdempotencyKey == request.IdempotencyKey, cancellationToken);
        if (previousOrder is not null)
        {
            var previous = await db.Set<CouponRedemption>().AsNoTracking().Include(x => x.Coupon).Include(x => x.Order).FirstOrDefaultAsync(x => x.OrderId == previousOrder.Id, cancellationToken);
            return previous is not null && previous.Status != CouponRedemptionStatus.Released && previous.Coupon.Code == request.CouponCode
                && previous.Order.PlanCode == request.PlanCode && previous.Order.Cycle == request.Cycle.ToString()
                && previous.Order.Amount + previous.Discount == request.ExpectedPrice && previous.Discount == request.ExpectedDiscount ? previous : null;
        }

        var now = (clock ?? TimeProvider.System).GetUtcNow().UtcDateTime;
        var current = await db.Subscriptions.AsNoTracking().Where(x => x.AccountId == request.AccountId && x.StartDate <= now).OrderByDescending(x => x.StartDate).ThenByDescending(x => x.Id).FirstOrDefaultAsync(cancellationToken);
        var plan = await db.Plans.AsNoTracking().FirstOrDefaultAsync(x => x.Code == request.PlanCode && x.Active, cancellationToken);
        var coupon = db.Database.IsSqlServer()
            ? await db.Set<PromoCoupon>().FromSql($"SELECT * FROM [Platform].[PromoCoupon] WITH (UPDLOCK, HOLDLOCK) WHERE [Code] = {request.CouponCode}").SingleOrDefaultAsync(cancellationToken)
            : await db.Set<PromoCoupon>().SingleOrDefaultAsync(x => x.Code == request.CouponCode, cancellationToken);
        if (coupon is not null)
        {
            await db.Entry(coupon).ReloadAsync(cancellationToken);
        }

        var price = request.Cycle == BillingCycle.Monthly ? plan?.MonthlyPrice : plan?.AnnualPrice;
        if (current?.Status != SubscriptionStatus.Test || plan is null || price is null or <= 0 || price != request.ExpectedPrice
            || coupon is not { Active: true } || coupon.ValidFrom > now || coupon.ValidUntil <= now || request.ReservationExpiresAt <= now
            || coupon.AccountId is not null && coupon.AccountId != request.AccountId || coupon.PlanId is not null && coupon.PlanId != plan.Id
            || coupon.MaxUses is { } max && await db.Set<CouponRedemption>().CountAsync(x => x.CouponId == coupon.Id && (x.Status == CouponRedemptionStatus.Reserved || x.Status == CouponRedemptionStatus.Applied), cancellationToken) >= max)
        {
            return null;
        }

        var (discount, _, _) = CouponDiscountCalculation.Calculate(coupon, request.Cycle, price.Value, now);
        if (discount != request.ExpectedDiscount)
        {
            return null;
        }

        var expires = coupon.ValidUntil is { } end && end < request.ReservationExpiresAt ? end : request.ReservationExpiresAt;
        var order = new SubscriptionOrder { AccountId = request.AccountId, PlanId = plan.Id, PlanCode = plan.Code, PlanName = plan.Name, Cycle = request.Cycle.ToString(), Amount = price.Value - discount, MaxCompanies = plan.MaxCompanies, MaxUsers = plan.MaxUsers, MaxMonthlyDocuments = plan.MaxMonthlyDocuments, AllowsApi = plan.AllowsApi, IdempotencyKey = request.IdempotencyKey };
        var redemption = new CouponRedemption { AccountId = request.AccountId, Coupon = coupon, Order = order, Status = CouponRedemptionStatus.Reserved, ReservationExpiresAt = expires, Percentage = coupon.Percentage, Discount = discount };
        db.Set<CouponRedemption>().Add(redemption);
        var audit = new AuditLog { AccountId = request.AccountId, UserId = owner.UserId, Action = "subscription.coupon.reserve", Entity = nameof(SubscriptionOrder), EntityId = order.PublicId.ToString(), Date = now, Detail = JsonSerializer.Serialize(new { coupon.Code, price, discount, expires }) };
        db.Audits.Add(audit);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is Microsoft.Data.SqlClient.SqlException sql && sql.Number is 2601 or 2627)
        {
            db.Entry(redemption).State = EntityState.Detached;
            db.Entry(order).State = EntityState.Detached;
            db.Entry(audit).State = EntityState.Detached;
            return null;
        }
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return redemption;
    }

    /// <summary>Consulta una regla elegible y con cupos; no reserva una redención.</summary>
    public Task<PromoCoupon> GetAvailableAsync(string code, int accountId, string planCode, DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        return db.Set<PromoCoupon>().AsNoTracking().FirstOrDefaultAsync(x => x.Code == code && x.Active && x.ValidFrom <= nowUtc
            && (x.ValidUntil == null || x.ValidUntil > nowUtc) && (x.AccountId == null || x.AccountId == accountId)
            && (x.PlanId == null || x.Plan.Code == planCode)
            && (x.MaxUses == null || db.Set<CouponRedemption>().Count(r => r.CouponId == x.Id && (r.Status == CouponRedemptionStatus.Applied || r.Status == CouponRedemptionStatus.Reserved)) < x.MaxUses), cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<IReadOnlyList<PromoCoupon>> ListAsync(CancellationToken cancellationToken = default)
    {
        return await db.Set<PromoCoupon>().AsNoTracking().Include(x => x.Plan).Include(x => x.Account).OrderByDescending(x => x.Id).ToListAsync(cancellationToken);
    }

    /// <summary>Crea un cupón y registra la auditoría; devuelve falso ante código repetido o destino inválido.</summary>
    public async Task<bool> CreateAsync(PromoCoupon coupon, string planCode, Guid? publicAccount, AuditLog audit, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message033);
        }

        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken) : null;
        if (!await AuthorizedAsync(audit, cancellationToken))
        {
            return false;
        }

        var codeExists = db.Database.IsSqlServer()
            ? await db.Set<PromoCoupon>().FromSql($"SELECT * FROM [Platform].[PromoCoupon] WITH (UPDLOCK, HOLDLOCK) WHERE [Code] = {coupon.Code}").AnyAsync(cancellationToken)
            : await db.Set<PromoCoupon>().AnyAsync(x => x.Code == coupon.Code, cancellationToken);
        if (codeExists)
        {
            return false;
        }

        if (planCode is not null)
        {
            var plan = await db.Plans.AsNoTracking().FirstOrDefaultAsync(x => x.Code == planCode && x.Active, cancellationToken);
            if (plan is null || plan.MonthlyPrice <= 0 || plan.AnnualPrice <= 0)
            {
                return false;
            }

            coupon.PlanId = plan.Id;
        }

        if (publicAccount is not null)
        {
            var account = await db.Accounts.AsNoTracking().FirstOrDefaultAsync(x => x.PublicId == publicAccount && x.Active, cancellationToken);
            if (account is null)
            {
                return false;
            }

            coupon.AccountId = account.Id;
        }

        audit.Detail = JsonSerializer.Serialize(new { coupon.Code, coupon.Percentage, coupon.ValidFrom, coupon.ValidUntil, coupon.DurationDays, coupon.DurationMonths, coupon.MaxUses, planCode, publicAccount });
        db.Set<PromoCoupon>().Add(coupon);
        db.Audits.Add(audit);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }

            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is Microsoft.Data.SqlClient.SqlException sql && sql.Number is 2601 or 2627)
        {
            return false;
        }
    }

    /// <summary>Desactiva sin eliminar el historial.</summary>
    public async Task<bool> DeactivateAsync(Guid publicId, AuditLog audit, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message033);
        }

        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken) : null;
        if (!await AuthorizedAsync(audit, cancellationToken))
        {
            return false;
        }

        var coupon = db.Database.IsSqlServer()
            ? await db.Set<PromoCoupon>().FromSql($"SELECT * FROM [Platform].[PromoCoupon] WITH (UPDLOCK, HOLDLOCK) WHERE [PublicId] = {publicId}").SingleOrDefaultAsync(cancellationToken)
            : await db.Set<PromoCoupon>().SingleOrDefaultAsync(x => x.PublicId == publicId, cancellationToken);
        if (coupon is not null)
        {
            await db.Entry(coupon).ReloadAsync(cancellationToken);
        }

        if (coupon is null)
        {
            return false;
        }

        if (coupon.Active)
        {
            coupon.Active = false;
            audit.Detail = JsonSerializer.Serialize(new { coupon.Code });
            db.Audits.Add(audit);
            await db.SaveChangesAsync(cancellationToken);
        }

        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return true;
    }
    private Task<bool> AuthorizedAsync(AuditLog audit, CancellationToken cancellationToken)
    {
        return db.Set<PlatformUserPermission>().AnyAsync(x => x.UserId == audit.UserId && x.User.Active && x.User.MfaEnabled && x.Active && x.Code == PlatformPermissions.PaymentsConfigure && (x.ExpiresAt == null || x.ExpiresAt > DateTime.UtcNow), cancellationToken);
    }
}