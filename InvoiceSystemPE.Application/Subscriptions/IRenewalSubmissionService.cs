using InvoiceSystemPE.Application.Shared;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Envía un único intento recurrente de prueba y verifica el cargo con el proveedor.</summary>
public interface IRenewalSubmissionService
{
    /// <summary>Intenta enviar una reserva una sola vez; falso indica que no quedó un pago verificado.</summary>
    Task<ApiResponse<bool>> SendAsync(Guid reservationId, CancellationToken cancellationToken = default);
}