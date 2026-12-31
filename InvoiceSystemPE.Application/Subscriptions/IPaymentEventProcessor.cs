using InvoiceSystemPE.Application.Shared;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Procesa notificaciones de pago sin confiar en el contenido recibido del navegador o webhook.</summary>
public interface IPaymentEventProcessor
{
    /// <summary>Consulta el evento y el pago al proveedor antes de aplicar cambios.</summary>
    Task<ApiResponse<bool>> ProcessAsync(string eventId, CancellationToken cancellationToken = default);
}