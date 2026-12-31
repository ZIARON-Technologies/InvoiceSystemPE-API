using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Valida reglas promocionales antes de guardarlas y auditarlas.</summary>
public sealed class CouponService(ICouponRepository couponRepository, IUserRepository userRepository, TimeProvider clock) : ICouponService
{
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<IReadOnlyList<PromoCouponDetail>>> ListAsync(CancellationToken cancellationToken = default)
    {
        return ApiResponse<IReadOnlyList<PromoCouponDetail>>.Ok([.. (await couponRepository.ListAsync(cancellationToken)).Select(Map)], AppResponseMessages.EndpointOperations.PlatformCouponsList, AppResponseCodes.Messages.EndpointOperations.PlatformCouponsList);
    }

    /// <summary>Agrega una entidad con código permanente y auditoría.</summary>
    public async Task<ApiResponse<PromoCouponDetail>> CreateAsync(Guid operatorId, PromoCouponRequest request, CancellationToken cancellationToken = default)
    {
        var code = request?.Code?.Trim().ToUpperInvariant();
        var plan = request?.PlanCode?.Trim().ToUpperInvariant();
        if (request is null || string.IsNullOrEmpty(code) || code.Length > 40 || code.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-')
            || request.Percentage <= 0 || request.Percentage > 100 || decimal.Round(request.Percentage, 2) != request.Percentage
            || request.ValidFrom.Kind != DateTimeKind.Utc || request.ValidUntil is { } until && (until.Kind != DateTimeKind.Utc || until <= request.ValidFrom)
            || request.DurationDays is <= 0 || request.DurationMonths is <= 0 || request.DurationDays is not null && request.DurationMonths is not null
            || request.MaxUses is <= 0 || request.PublicIdAccount == Guid.Empty
            || plan is { Length: > 20 } || plan is not null && (plan.Length == 0 || plan.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-')))
        {
            return ApiResponse<PromoCouponDetail>.Invalid("coupon", AppResponseMessages.BusinessErrors.Validation090, AppResponseCodes.Messages.BusinessErrors.Validation090);
        }

        var operatorName = await userRepository.GetByPublicIdAsync(operatorId, cancellationToken);
        if (operatorName is not { Active: true, MfaEnabled: true })
        {
            return ApiResponse<PromoCouponDetail>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden021, AppResponseCodes.Messages.BusinessErrors.Forbidden021);
        }

        var coupon = new PromoCoupon { Code = code, Percentage = request.Percentage, ValidFrom = request.ValidFrom, ValidUntil = request.ValidUntil, DurationDays = request.DurationDays, DurationMonths = request.DurationMonths, MaxUses = request.MaxUses };
        var audit = new AuditLog { UserId = operatorName.Id, Action = "platform.coupons.create", Entity = nameof(PromoCoupon), EntityId = coupon.PublicId.ToString(), Date = clock.GetUtcNow().UtcDateTime };
        if (!await couponRepository.CreateAsync(coupon, plan, request.PublicIdAccount, audit, cancellationToken))
        {
            return ApiResponse<PromoCouponDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict097, AppResponseCodes.Messages.BusinessErrors.Conflict097);
        }

        return ApiResponse<PromoCouponDetail>.Ok(new PromoCouponDetail(coupon.PublicId, coupon.Code, coupon.Percentage, coupon.ValidFrom, coupon.ValidUntil, coupon.DurationDays, coupon.DurationMonths, coupon.MaxUses, plan, request.PublicIdAccount, coupon.Active, coupon.CreatedAt), AppResponseMessages.EndpointOperations.PlatformCouponsCreate, AppResponseCodes.Messages.EndpointOperations.PlatformCouponsCreate);
    }

    /// <summary>Desactiva una regla sin eliminarla.</summary>
    public async Task<ApiResponse<bool>> DeactivateAsync(Guid operatorId, Guid publicId, CancellationToken cancellationToken = default)
    {
        if (publicId == Guid.Empty)
        {
            return ApiResponse<bool>.Invalid("coupon", AppResponseMessages.BusinessErrors.Validation091, AppResponseCodes.Messages.BusinessErrors.Validation091);
        }

        var operatorName = await userRepository.GetByPublicIdAsync(operatorId, cancellationToken);
        if (operatorName is not { Active: true, MfaEnabled: true })
        {
            return ApiResponse<bool>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden021, AppResponseCodes.Messages.BusinessErrors.Forbidden021);
        }

        var audit = new AuditLog { UserId = operatorName.Id, Action = "platform.coupons.deactivate", Entity = nameof(PromoCoupon), EntityId = publicId.ToString(), Date = clock.GetUtcNow().UtcDateTime };
        return await couponRepository.DeactivateAsync(publicId, audit, cancellationToken) ? ApiResponse<bool>.Ok(true, AppResponseMessages.EndpointOperations.PlatformCouponsDeactivate, AppResponseCodes.Messages.EndpointOperations.PlatformCouponsDeactivate) : ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict098, AppResponseCodes.Messages.BusinessErrors.Conflict098);
    }

    private static PromoCouponDetail Map(PromoCoupon x)
    {
        return new PromoCouponDetail(x.PublicId, x.Code, x.Percentage, x.ValidFrom, x.ValidUntil, x.DurationDays, x.DurationMonths, x.MaxUses, x.Plan?.Code, x.Account?.PublicId, x.Active, x.CreatedAt);
    }
}