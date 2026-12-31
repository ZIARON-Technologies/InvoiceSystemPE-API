using InvoiceSystemPE.Application.Shared;

namespace InvoiceSystemPE.Application.Integrations;

/// <summary>
/// Casos de uso de las API keys de la empresa.
/// </summary>
public interface IApiKeyService
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<IReadOnlyList<ApiKeyDetail>>> ListAsync(int companyId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Crea el recurso solicitado.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="userPublicId">Usuario autenticado que realiza la operación.</param>
    /// <param name="request">Datos solicitados para la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<CreatedApiKey>> CreateAsync(int companyId, Guid userPublicId, ApiKeyRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="userPublicId">Usuario autenticado que realiza la operación.</param>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<ApiKeyDetail>> RevokeAsync(int companyId, Guid userPublicId, Guid publicId, CancellationToken cancellationToken = default);
}