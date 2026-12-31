using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Informa al titular qué medios están configurados sin iniciar pagos.</summary>
public sealed class PaymentAvailabilityService(ITransferInformationService transfer, IOrderGateway orders, IChargeGateway charges, CheckoutOptions options, IIzipaySessionGateway izipay = null) : IPaymentAvailabilityService
{
    /// <summary>Comprueba la configuración local sin consultar a proveedores.</summary>
    public async Task<ApiResponse<PaymentAvailability>> GetAsync(int companyId, Guid userId, CancellationToken cancellationToken = default)
    {
        var data = await transfer.GetAsync(companyId, userId, cancellationToken);
        if (!data.Status)
        {
            return ApiResponse<PaymentAvailability>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden026, AppResponseCodes.Messages.BusinessErrors.Forbidden026);
        }

        var configuredValidity = options.ValidityMinutes > 0;
        return ApiResponse<PaymentAvailability>.Ok(new PaymentAvailability(configuredValidity && orders.Available(), configuredValidity && charges.Available(), data.Value.Configured, configuredValidity && izipay?.Available() == true, configuredValidity && charges.AvailableAuthentication()), AppResponseMessages.EndpointOperations.SubscriptionQueryMethodsPayment, AppResponseCodes.Messages.EndpointOperations.SubscriptionQueryMethodsPayment);
    }
}