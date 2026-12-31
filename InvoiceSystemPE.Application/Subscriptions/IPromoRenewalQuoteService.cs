using InvoiceSystemPE.Application.Shared;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Calcula de forma informativa la cobertura promocional de una renovación del mismo plan.</summary>
public interface IPromoRenewalQuoteService
{
    /// <summary>Consulta una renovación sin reservar, cobrar ni modificar la suscripción.</summary>
    Task<ApiResponse<PromoRenewalQuote>> QueryAsync(int companyId, Guid userId, ChangeQuoteRequest request, CancellationToken cancellationToken = default);
}