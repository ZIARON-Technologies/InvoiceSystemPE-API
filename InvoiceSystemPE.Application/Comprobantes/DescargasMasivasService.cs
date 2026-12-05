using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Domain.Interfaces;
using System.IO.Compression;

namespace InvoiceSystemPE.Application.Comprobantes;

public interface IDescargasMasivasService
{
    Task<Resultado<ArchivoDescarga>> DescargarAsync(DateOnly desde, DateOnly hasta, CancellationToken cancellationToken = default);
}

public sealed class DescargasMasivasService(IRepositorioComprobantes comprobantes, IAlmacenamientoArchivos almacenamiento) : IDescargasMasivasService
{
    public async Task<Resultado<ArchivoDescarga>> DescargarAsync(DateOnly desde, DateOnly hasta, CancellationToken cancellationToken = default)
    {
        if (hasta < desde || desde.AddMonths(13) <= hasta)
        {
            return Resultado<ArchivoDescarga>.Invalido("desde", "Elige un período válido de hasta doce meses.");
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

        return memoria.Length == 0
            ? Resultado<ArchivoDescarga>.NoEncontrado("No hay XML, CDR ni PDF disponibles en el período solicitado.")
            : Resultado<ArchivoDescarga>.Ok(new ArchivoDescarga($"documentos-{desde:yyyyMMdd}-{hasta:yyyyMMdd}.zip", "application/zip", memoria.ToArray()));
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