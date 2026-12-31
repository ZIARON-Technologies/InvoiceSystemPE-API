using InvoiceSystemPE.Application.Shared;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Gestiona solicitudes comerciales sin procesar pagos ni activar planes.</summary>
public interface ISubscriptionOrderService
{
    /// <summary>Registra una intención de cambio de plan sin iniciar pagos.</summary>
    Task<ApiResponse<SubscriptionOrderDetail>> CreateChangeAsync(int companyId, Guid userPublicId, ChangeOrderRequest request, CancellationToken cancellationToken = default);

    /// <summary>Reserva un cupón y crea una orden sin iniciar el cobro.</summary>
    Task<ApiResponse<CouponOrderDetail>> CreateWithCouponAsync(int companyId, Guid userPublicId, CouponOrderRequest request, CancellationToken cancellationToken = default);

    /// <summary>Libera una reserva sin intento de pago ni voucher pendiente o aprobado.</summary>
    Task<ApiResponse<bool>> ReleaseCouponAsync(int companyId, Guid userPublicId, Guid orderId, CancellationToken cancellationToken = default);

    /// <summary>Registra la aceptación de las condiciones de cambio vigentes, sin cobrar.</summary>
    Task<ApiResponse<bool>> AcceptChangeAsync(int companyId, Guid userPublicId, Guid orderId, ChangeAcceptanceRequest request, CancellationToken cancellationToken = default);

    /// <summary>Aplica un cambio aceptado de importe cero sin crear un pago.</summary>
    Task<ApiResponse<bool>> ApplyChangeWithoutChargeAsync(int companyId, Guid userPublicId, Guid orderId, CancellationToken cancellationToken = default);

    /// <summary>Confirma y aplica un cupón que cubre el importe completo de la orden.</summary>
    Task<ApiResponse<bool>> ApplyCouponWithoutChargeAsync(int companyId, Guid userPublicId, Guid orderId, bool acceptsTerms, CheckoutTerms terms, CancellationToken cancellationToken = default);

    /// <summary>Crea o recupera una solicitud, siempre limitada a la cuenta del propietario.</summary>
    Task<ApiResponse<SubscriptionOrderDetail>> CreateAsync(int companyId, Guid userPublicId, SubscriptionOrderRequest request, CancellationToken cancellationToken = default);

    /// <summary>Lista las órdenes de la cuenta del propietario con sus estados de pago.</summary>
    Task<ApiResponse<Page<SubscriptionOrderSummary>>> ListAsync(int companyId, Guid userPublicId, int pageNumber, int size, CancellationToken cancellationToken = default);
}