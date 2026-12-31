using InvoiceSystemPE.Application.Shared;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Calcula una simulación del cambio de un período pagado.</summary>
public interface IChangeQuoteService
{
    /// <summary>Obtiene una cotización informativa para el propietario de la cuenta.</summary>
    Task<ApiResponse<ChangeQuote>> QueryAsync(int companyId, Guid userPublicId, ChangeQuoteRequest request, CancellationToken cancellationToken = default);
}