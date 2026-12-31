using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Documents;

/// <summary>
/// Emisión y consulta de comprobantes electrónicos de la empresa activa.
/// </summary>
public interface IDocumentService
{
    /// <summary>Procesa la solicitud pública con clave de idempotencia obligatoria.</summary>
    Task<ApiResponse<DocumentDetail>> IssuePublicAsync(int companyId, IssuanceData data, CancellationToken cancellationToken = default);

    /// <summary>
    /// Emite una factura, boleta o nota: calcula los totales, valida contra las reglas de SUNAT, toma el siguiente número
    /// de la serie (sin saltos ni duplicados), genera y firma el XML y, si se pide, lo envía a SUNAT en el momento.
    /// Si SUNAT no responde, el comprobante queda emitido y el Worker lo reenvía.
    /// </summary>
    /// <param name="companyId">Empresa activa.</param>
    /// <param name="data">Datos de la venta.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>El comprobante con su estado en SUNAT, o los errores de validación por campo.</returns>
    Task<ApiResponse<DocumentDetail>> IssueAsync(int companyId, IssuanceData data, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lista paginada, del más reciente al más antiguo.
    /// </summary>
    /// <param name="filter">Valor de entrada 'filter'.</param>
    /// <param name="page">Valor de entrada 'page'.</param>
    /// <param name="size">Valor de entrada 'size'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<Page<DocumentSummary>>> SearchAsync(ListFilter filter, int page, int size, CancellationToken cancellationToken = default);

    /// <summary>
    /// Detalle con ítems, cuotas y estado en SUNAT.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<DocumentDetail>> GetAsync(Guid publicId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Notas de crédito y débito emitidas para el comprobante indicado.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<IReadOnlyList<NoteSummary>>> ListNotesAsync(Guid publicId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Vuelve a enviar a SUNAT un comprobante que quedó con error de envío (por ejemplo, tras corregir el usuario SOL).
    /// Un comprobante aceptado o rechazado no se reenvía: SUNAT ya lo registró.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<DocumentDetail>> ResendAsync(Guid publicId, CancellationToken cancellationToken = default);

    /// <summary>
    /// XML firmado tal como se envió a SUNAT.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<DownloadFile>> DownloadXmlAsync(Guid publicId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Constancia de recepción (CDR) de SUNAT, en el ZIP que devolvió.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<DownloadFile>> DownloadCdrAsync(Guid publicId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Representación impresa A4 o ticket de 80 mm.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="format">Valor de entrada 'format'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<DownloadFile>> GeneratePdfAsync(Guid publicId, DocumentPdfFormat format, CancellationToken cancellationToken = default);

    /// <summary>
    /// Facturas de anticipo del cliente que todavía se pueden descontar.
    /// </summary>
    /// <param name="customerDocumentNumber">Documento del cliente.</param>
    /// <param name="currency">Moneda de la factura final.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Anticipos disponibles.</returns>
    Task<ApiResponse<IReadOnlyList<AvailablePrepayment>>> ListPrepaymentsAsync(string customerDocumentNumber, string currency, CancellationToken cancellationToken = default);
}