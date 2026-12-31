using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Registra o revoca condiciones de renovación sin ejecutar cobros automáticos.</summary>
public interface IRenewalAuthorizationService
{
    /// <summary>Presenta el enlace y versión de condiciones antes de solicitar su aceptación.</summary>
    Task<ApiResponse<PublishedRenewalTerms>> TermsAsync(int companyId, Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Consulta las condiciones actualmente aceptadas por el titular.</summary>
    Task<ApiResponse<RenewalAuthorizationDetail>> GetAsync(int companyId, Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Guarda condiciones expresas, sin efectuar ni programar un cobro.</summary>
    Task<ApiResponse<RenewalAuthorizationDetail>> AuthorizeAsync(int companyId, Guid userId, RenewalAuthorizationRequest request, CancellationToken cancellationToken = default);

    /// <summary>Revoca las condiciones para nuevos cobros y conserva el historial.</summary>
    Task<ApiResponse<RenewalRevocationResult>> RevokeAsync(int companyId, Guid userId, CancellationToken cancellationToken = default);
}