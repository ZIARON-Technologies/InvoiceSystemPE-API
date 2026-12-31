using InvoiceSystemPE.Application.Shared;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Registro y consulta de tarjetas tokenizadas de prueba.</summary>
public interface IPaymentCardService
{
    /// <summary>Obtiene las condiciones publicadas para guardar tarjetas.</summary>
    Task<ApiResponse<PublishedCardTerms>> TermsAsync(int companyId, Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Registra una única vez una tarjeta para el propietario de la cuenta.</summary>
    Task<ApiResponse<PaymentCardDetail>> RegisterAsync(int companyId, Guid userId, PaymentCardRequest request, CancellationToken cancellationToken = default);

    /// <summary>Lista las tarjetas de la cuenta del propietario.</summary>
    Task<ApiResponse<IReadOnlyList<PaymentCardDetail>>> ListAsync(int companyId, Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Consulta las condiciones aceptadas por el propietario de la cuenta.</summary>
    Task<ApiResponse<AcceptedCardTerms>> AcceptanceAsync(int companyId, Guid userId, Guid cardId, CancellationToken cancellationToken = default);

    /// <summary>Deshabilita localmente la tarjeta sin eliminarla de la pasarela.</summary>
    Task<ApiResponse<PaymentCardDetail>> DisableAsync(int companyId, Guid userId, Guid cardId, CancellationToken cancellationToken = default);

    /// <summary>Solicita una sola vez la eliminación de una tarjeta deshabilitada en la pasarela de prueba.</summary>
    Task<ApiResponse<PaymentCardDetail>> DeleteInProviderAsync(int companyId, Guid userId, Guid cardId, CancellationToken cancellationToken = default);
}