using InvoiceSystemPE.Application.Shared;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Informa al titular qué medios están configurados sin iniciar pagos.</summary>
public interface IPaymentAvailabilityService
{
    /// <summary>Comprueba la configuración local sin consultar a proveedores.</summary>
    Task<ApiResponse<PaymentAvailability>> GetAsync(int companyId, Guid userId, CancellationToken cancellationToken = default);
}