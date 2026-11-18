using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Claves de integración de una empresa. Solo se persiste su hash.
/// </summary>
public interface IRepositorioApiKeys
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<List<ApiKey>> ListarAsync(int empresaId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiKey> ObtenerAsync(int empresaId, Guid idPublico, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="apiKey">Valor de entrada 'apiKey'.</param>
    void Agregar(ApiKey apiKey);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="auditoria">Valor de entrada 'auditoria'.</param>
    void Auditar(Auditoria auditoria);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task GuardarCambiosAsync(CancellationToken cancellationToken = default);
}