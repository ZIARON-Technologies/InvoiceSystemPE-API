using InvoiceSystemPE.Application.Shared;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Consulta el precio referencial de un plan para la cuenta de la empresa activa.</summary>
public interface IPlanQuoteService
{
    /// <summary>Calcula una vista informativa sin modificar suscripciones ni generar pagos.</summary>
    /// <param name="companyId">Empresa activa asociada a la cuenta.</param>
    /// <param name="userPublicId">Propietario que solicita la consulta.</param>
    /// <param name="request">Plan y ciclo elegido.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Precio referencial o motivo por el que no se puede calcular.</returns>
    Task<ApiResponse<PlanQuote>> QueryAsync(int companyId, Guid userPublicId, PlanQuoteRequest request, CancellationToken cancellationToken = default);
}