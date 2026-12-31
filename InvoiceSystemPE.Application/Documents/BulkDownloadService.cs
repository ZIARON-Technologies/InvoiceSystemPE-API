using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.Domain.Interfaces;
using System.IO.Compression;

namespace InvoiceSystemPE.Application.Documents;

/// <summary>
/// Implementación de <see cref="IBulkDownloadService"/>.
/// </summary>
public sealed class BulkDownloadService(IDocumentRepository documentRepository, IFileStorage storage, IAuditLog audit) : IBulkDownloadService
{
    /// <summary>ZIP con los XML, CDR y PDF de los comprobantes del período.</summary>
    /// <param name="companyId">Identificador interno de la empresa.</param>
    /// <param name="from">Fecha inicial (inclusive).</param>
    /// <param name="until">Fecha final (inclusive).</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El archivo ZIP.</returns>
    public async Task<ApiResponse<DownloadFile>> DownloadAsync(int companyId, DateOnly from, DateOnly until, CancellationToken cancellationToken = default)
    {
        if (until < from || from.AddMonths(13) <= until)
        {
            return ApiResponse<DownloadFile>.Invalid("from", AppResponseMessages.BusinessErrors.Validation037, AppResponseCodes.Messages.BusinessErrors.Validation037);
        }

        var documents = await documentRepository.ListFilesAsync(from, until, 1000, cancellationToken);
        await using var memory = new MemoryStream();
        using (var zip = new ZipArchive(memory, ZipArchiveMode.Create, true))
        {
            foreach (var document in documents)
            {
                await AddAsync(zip, document.XmlPath, cancellationToken);
                await AddAsync(zip, document.CdrPath, cancellationToken);
                await AddAsync(zip, document.PdfPath, cancellationToken);
            }
        }

        if (memory.Length > 0)
        {
            await audit.RegisterOperationAsync(AuditActions.ExportedReport, companyId, null, null,
                new { Report = "ZIP de XML, CDR y PDF", From = from.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), Until = until.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), Documents = documents.Count }, cancellationToken);
        }

        return memory.Length == 0
            ? ApiResponse<DownloadFile>.NotFound(AppResponseMessages.BusinessErrors.NotFound006, AppResponseCodes.Messages.BusinessErrors.NotFound006)
            : ApiResponse<DownloadFile>.Ok(new DownloadFile($"documentos-{from:yyyyMMdd}-{until:yyyyMMdd}.zip", "application/zip", memory.ToArray()));
    }

    private async Task AddAsync(ZipArchive zip, string path, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(path) || await storage.ReadAsync(path, cancellationToken) is not { } content)
        {
            return;
        }

        var input = zip.CreateEntry(Path.GetFileName(path), CompressionLevel.Fastest);
        await using var destination = await input.OpenAsync(cancellationToken);
        await destination.WriteAsync(content, cancellationToken);
    }
}