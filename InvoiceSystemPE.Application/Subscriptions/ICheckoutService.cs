using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Prepara y consulta un checkout de prueba sin activar la suscripción.</summary>
public interface ICheckoutService
{
    /// <summary>Reserva un intento por orden y prepara el checkout con el proveedor.</summary>
    Task<ApiResponse<DetailCheckout>> PrepareAsync(int companyId, Guid userPublicId, Guid orderId, CheckoutRequest request, CancellationToken cancellationToken = default);

    /// <summary>Consulta el intento ya reservado para una orden de la cuenta.</summary>
    Task<ApiResponse<DetailCheckout>> GetAsync(int companyId, Guid userPublicId, Guid orderId, CancellationToken cancellationToken = default);

    /// <summary>Consulta directamente al proveedor y aplica el pago si la transición desde prueba es válida.</summary>
    Task<ApiResponse<PaymentVerificationDetail>> VerifyPaymentAsync(int companyId, Guid userPublicId, Guid orderId, CancellationToken cancellationToken = default);

    /// <summary>Consulta al proveedor una referencia de pago ambigua antes de vincularla.</summary>
    Task<ApiResponse<PaymentVerificationDetail>> ReconcileAsync(int companyId, Guid userPublicId, Guid orderId, PaymentReconciliationRequest request, CancellationToken cancellationToken = default);

    /// <summary>Procesa internamente una referencia obtenida de un evento consultado a la pasarela.</summary>
    Task<ApiResponse<PaymentVerificationDetail>> VerifyProviderReferenceAsync(string reference, CancellationToken cancellationToken = default);

    /// <summary>Reconcilia internamente una orden consultada al proveedor, sin crear otra orden.</summary>
    Task<ApiResponse<bool>> ProcessQueriedOrderAsync(GatewayOrder providerOrder, CancellationToken cancellationToken = default);
}