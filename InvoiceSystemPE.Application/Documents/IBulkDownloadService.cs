using InvoiceSystemPE.Application.Shared;

namespace InvoiceSystemPE.Application.Documents;

/// <summary>
/// Descarga en un ZIP los archivos de los comprobantes de un período.
/// </summary>
public interface IBulkDownloadService
{
    /// <summary>ZIP con los XML, CDR y PDF de los comprobantes del período.</summary>
    /// <param name="companyId">Identificador interno de la empresa.</param>
    /// <param name="from">Fecha inicial (inclusive).</param>
    /// <param name="until">Fecha final (inclusive).</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El archivo ZIP.</returns>
    Task<ApiResponse<DownloadFile>> DownloadAsync(int companyId, DateOnly from, DateOnly until, CancellationToken cancellationToken = default);
}