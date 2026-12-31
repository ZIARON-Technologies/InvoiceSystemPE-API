using InvoiceSystemPE.Application.Shared;

namespace InvoiceSystemPE.Application.Series;

/// <summary>
/// Series de numeración de la empresa activa.
/// </summary>
public interface IDocumentSeriesService
{
    /// <summary>Lista los tipos de documento disponibles.</summary>
    ApiResponse<IReadOnlyList<CatalogOption>> DocumentTypes();

    /// <summary>
    /// Todas las series de la empresa, opcionalmente de un solo tipo de documento.
    /// </summary>
    /// <param name="documentType">Valor de entrada 'documentType'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<IReadOnlyList<DocumentSeriesDetail>>> ListAsync(string documentType, CancellationToken cancellationToken = default);

    /// <summary>
    /// Crea una serie. No puede repetirse el código dentro del mismo tipo de documento.
    /// </summary>
    /// <param name="companyId">Empresa activa.</param>
    /// <param name="data">Tipo, código y último número usado.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<DocumentSeriesDetail>> CreateAsync(int companyId, DocumentSeriesData data, CancellationToken cancellationToken = default);

    /// <summary>
    /// Activa o desactiva una serie. Una serie desactivada no se ofrece al emitir, pero sus comprobantes se conservan.
    /// Las series no se borran: su numeración es parte de los registros de SUNAT.
    /// </summary>
    /// <param name="documentType">Valor de entrada 'documentType'.</param>
    /// <param name="code">Valor de entrada 'code'.</param>
    /// <param name="active">Valor de entrada 'active'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<DocumentSeriesDetail>> ChangeStatusAsync(string documentType, string code, bool active, CancellationToken cancellationToken = default);
}