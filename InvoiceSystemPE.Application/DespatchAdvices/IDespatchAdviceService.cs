using InvoiceSystemPE.Application.Documents;
using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common.Enums;
using System.Diagnostics.CodeAnalysis;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.DespatchAdvices;

/// <summary>Registro y consulta de GRE de la empresa activa.</summary>
public interface IDespatchAdviceService
{
    /// <summary>Procesa la solicitud pública con clave de idempotencia obligatoria.</summary>
    Task<ApiResponse<DespatchAdviceDetail>> CreatePublicAsync(int companyId, DespatchAdviceData data, CancellationToken cancellationToken = default);

    /// <summary>Crea una GRE en borrador. La emisión SUNAT se completa mediante el procesador especializado.</summary>
    Task<ApiResponse<DespatchAdviceDetail>> CreateAsync(int companyId, DespatchAdviceData data, CancellationToken cancellationToken = default);

    /// <summary>Lista GRE de la empresa activa.</summary>
    [SuppressMessage("SonarAnalyzer.CSharp", "S107", Justification = "Constructor receives cohesive authentication dependencies through dependency injection.")]
    Task<ApiResponse<Page<DespatchAdviceSummary>>> SearchAsync(DespatchAdviceType? type, DespatchAdviceStatus? status, DateOnly? from, DateOnly? until, string search, int page, int size, CancellationToken cancellationToken = default);

    /// <summary>Obtiene el detalle de una GRE.</summary>
    Task<ApiResponse<DespatchAdviceDetail>> GetAsync(Guid publicId, CancellationToken cancellationToken = default);
    /// <summary>Envía a SUNAT una guía pendiente y guarda la respuesta.</summary>
    /// <param name="publicId">Identificador público de la guía.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>La guía con su estado actualizado.</returns>
    Task<ApiResponse<DespatchAdviceDetail>> SendAsync(Guid publicId, CancellationToken cancellationToken = default);
    /// <summary>XML firmado de la guía.</summary>
    /// <param name="publicId">Identificador público de la guía.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El archivo.</returns>
    Task<ApiResponse<DownloadFile>> DownloadXmlAsync(Guid publicId, CancellationToken cancellationToken = default);
    /// <summary>Constancia de recepción (CDR) de SUNAT de la guía.</summary>
    /// <param name="publicId">Identificador público de la guía.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El archivo.</returns>
    Task<ApiResponse<DownloadFile>> DownloadCdrAsync(Guid publicId, CancellationToken cancellationToken = default);
    /// <summary>Representación impresa de la guía (A4 o ticket).</summary>
    /// <param name="publicId">Identificador público de la guía.</param>
    /// <param name="format">Formato del PDF.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El archivo PDF.</returns>
    Task<ApiResponse<DownloadFile>> GeneratePdfAsync(Guid publicId, DocumentPdfFormat format, CancellationToken cancellationToken = default);
}