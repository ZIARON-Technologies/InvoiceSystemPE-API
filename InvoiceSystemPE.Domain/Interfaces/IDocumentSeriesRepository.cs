using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Series de numeración de la empresa activa (el filtro por empresa lo aplica el contexto de datos).
/// </summary>
public interface IDocumentSeriesRepository
{
    /// <summary>
    /// Todas las series, ordenadas por tipo de documento y código.
    /// </summary>
    /// <param name="documentType">Valor de entrada 'documentType'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<List<DocumentSeries>> ListAsync(string documentType, CancellationToken cancellationToken = default);

    /// <summary>La serie del tipo y código indicados (con seguimiento de cambios), o <c>null</c>.</summary>
    /// <param name="documentType">Valor de entrada 'documentType'.</param>
    /// <param name="code">Valor de entrada 'code'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<DocumentSeries> GetAsync(string documentType, string code, CancellationToken cancellationToken = default);

    /// <summary>
    /// Si la serie ya tiene algún comprobante emitido.
    /// </summary>
    /// <param name="documentType">Valor de entrada 'documentType'.</param>
    /// <param name="code">Valor de entrada 'code'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<bool> HasDocumentsAsync(string documentType, string code, CancellationToken cancellationToken = default);

    /// <summary>
    /// Suma 1 al último número de la serie y devuelve el nuevo número. Debe llamarse dentro de una transacción
    /// (<see cref="IDocumentRepository.StartTransactionAsync"/>): la fila de la serie queda bloqueada hasta
    /// confirmar, así dos emisiones a la vez nunca toman el mismo número, y si la emisión falla el número se libera
    /// (no quedan saltos).
    /// </summary>
    /// <param name="seriesId">Valor de entrada 'seriesId'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<int> TakeNumberNextAsync(int seriesId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="series">Valor de entrada 'series'.</param>
    void Add(DocumentSeries series);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}