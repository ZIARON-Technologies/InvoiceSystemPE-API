using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Persistencia de resúmenes diarios y comunicaciones de baja de la empresa activa.
/// </summary>
public interface ISunatBatchRepository
{

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Document> GetDocumentAsync(Guid publicId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="date">Valor de entrada 'date'.</param>
    /// <param name="voiding">Valor de entrada 'voiding'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<int> NumberNextAsync(int companyId, DateOnly date, bool voiding, CancellationToken cancellationToken = default);

    /// <summary>
    /// Indica si el comprobante ya tiene una anulación (baja o resumen) sin respuesta final de SUNAT.
    /// </summary>
    /// <param name="documentId">Comprobante.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns><c>true</c> si hay una anulación en proceso.</returns>
    Task<bool> VoidingInProcessAsync(long documentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="summary">Valor de entrada 'summary'.</param>
    void Add(DailySummary summary);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="voiding">Valor de entrada 'voiding'.</param>
    void Add(VoidingCommunication voiding);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<IReadOnlyList<SunatBatchSummary>> ListAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="identifier">Valor de entrada 'identifier'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<SunatBatchDetail> GetAsync(string identifier, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="now">Valor de entrada 'now'.</param>
    /// <param name="max">Valor de entrada 'max'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<IReadOnlyList<DailySummary>> ListPendingSummariesAsync(DateTime now, int max, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="now">Valor de entrada 'now'.</param>
    /// <param name="max">Valor de entrada 'max'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<IReadOnlyList<VoidingCommunication>> ListPendingVoidingsAsync(DateTime now, int max, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<bool> SaveChangesAsync(CancellationToken cancellationToken = default);
}