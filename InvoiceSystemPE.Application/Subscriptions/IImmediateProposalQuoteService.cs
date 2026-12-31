using InvoiceSystemPE.Application.Shared;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Simula el precio de una mejora personalizada inmediata sin crear una orden.</summary>
public interface IImmediateProposalQuoteService
{
    /// <summary>Calcula el crédito proporcional y el costo de la propuesta aceptada.</summary>
    Task<ApiResponse<ImmediateProposalQuote>> QueryAsync(int companyId, Guid userId, Guid requestId, CancellationToken cancellationToken = default);
}