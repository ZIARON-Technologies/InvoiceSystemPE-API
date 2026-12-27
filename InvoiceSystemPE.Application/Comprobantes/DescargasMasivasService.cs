using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Interfaces;
using System.IO.Compression;

namespace InvoiceSystemPE.Application.Comprobantes;

public interface IDescargasMasivasService
{
    Task<ApiResponse<ArchivoDescarga>> DescargarAsync(int empresaId, DateOnly desde, DateOnly hasta, CancellationToken cancellationToken = default);
}

public sealed class DescargasMasivasService(IRepositorioComprobantes comprobantes, IAlmacenamientoArchivos almacenamiento, IRegistroAuditoria auditoria) : IDescargasMasivasService
{
    public async Task<ApiResponse<ArchivoDescarga>> DescargarAsync(int empresaId, DateOnly desde, DateOnly hasta, CancellationToken cancellationToken = default)
    {
        if (hasta < desde || desde.AddMonths(13) <= hasta)
        {
            return ApiResponse<ArchivoDescarga>.Invalid("desde", AppResponseMessages.BusinessErrors.Validation037, AppResponseCodes.Messages.BusinessErrors.Validation037);
        }

        var documentos = await comprobantes.ListarArchivosAsync(desde, hasta, 1000, cancellationToken);
        await using var memoria = new MemoryStream();
        using (var zip = new ZipArchive(memoria, ZipArchiveMode.Create, true))
        {
            foreach (var documento in documentos)
            {
                await AgregarAsync(zip, documento.RutaXml, cancellationToken);
                await AgregarAsync(zip, documento.RutaCdr, cancellationToken);
                await AgregarAsync(zip, documento.RutaPdf, cancellationToken);
            }
        }

        if (memoria.Length > 0)
        {
            await auditoria.RegistrarOperacionAsync(AccionesAuditoria.ReporteExportado, empresaId, null, null,
                new { Reporte = "ZIP de XML, CDR y PDF", Desde = desde.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), Hasta = hasta.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), Comprobantes = documentos.Count }, cancellationToken);
        }

        return memoria.Length == 0
            ? ApiResponse<ArchivoDescarga>.NotFound(AppResponseMessages.BusinessErrors.NotFound006, AppResponseCodes.Messages.BusinessErrors.NotFound006)
            : ApiResponse<ArchivoDescarga>.Ok(new ArchivoDescarga($"documentos-{desde:yyyyMMdd}-{hasta:yyyyMMdd}.zip", "application/zip", memoria.ToArray()));
    }

    private async Task AgregarAsync(ZipArchive zip, string ruta, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(ruta) || await almacenamiento.LeerAsync(ruta, cancellationToken) is not { } contenido)
        {
            return;
        }

        var entrada = zip.CreateEntry(Path.GetFileName(ruta), CompressionLevel.Fastest);
        await using var destino = await entrada.OpenAsync(cancellationToken);
        await destino.WriteAsync(contenido, cancellationToken);
    }
}