using Azure;
using Azure.Storage.Blobs;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Infrastructure.Storage;

/// <summary>
/// Guarda los archivos en un contenedor de Azure Blob Storage, con la misma ruta relativa que en disco (por ejemplo
/// <c>20123456789/2027/01/20123456789-01-F001-1.xml</c>). Cada carga reemplaza el blob completo de una vez, así que un
/// archivo nunca queda a medio escribir.
/// </summary>
public sealed class AlmacenamientoBlob(BlobContainerClient contenedor) : IAlmacenamientoArchivos
{
    /// <summary>Código HTTP de un blob que no existe.</summary>
    private const int NoEncontrado = 404;

    /// <summary>Separadores aceptados en rutas provenientes de distintos sistemas.</summary>
    private static readonly char[] SeparadoresRuta = ['/', '\\'];

    /// <summary>Guarda (o reemplaza) el archivo en la ruta indicada.</summary>
    /// <param name="ruta">Ruta relativa del archivo.</param>
    /// <param name="contenido">Contenido del archivo.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>La tarea de la operación.</returns>
    public async Task GuardarAsync(string ruta, byte[] contenido, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(contenido);
        await contenedor.GetBlobClient(NombreBlob(ruta)).UploadAsync(BinaryData.FromBytes(contenido), overwrite: true, cancellationToken);
    }

    /// <summary>Lee el archivo; <c>null</c> si no existe.</summary>
    /// <param name="ruta">Ruta relativa del archivo.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El contenido, o <c>null</c> si no existe.</returns>
    public async Task<byte[]> LeerAsync(string ruta, CancellationToken cancellationToken = default)
    {
        var blob = contenedor.GetBlobClient(NombreBlob(ruta));
        try
        {
            var descarga = await blob.DownloadContentAsync(cancellationToken);
            return descarga.Value.Content.ToArray();
        }
        catch (RequestFailedException ex) when (ex.Status == NoEncontrado)
        {
            return null;
        }
    }

    /// <summary>
    /// Convierte la ruta relativa en el nombre del blob (con <c>/</c>), con las mismas reglas que el disco: sin rutas
    /// absolutas ni segmentos <c>.</c> o <c>..</c>.
    /// </summary>
    /// <param name="ruta">Ruta relativa del archivo.</param>
    /// <returns>El nombre del blob.</returns>
    private static string NombreBlob(string ruta)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ruta);
        var partes = ruta.Split(SeparadoresRuta);
        if (Path.IsPathRooted(ruta) || ruta.StartsWith('/') || partes.Any(parte => parte is ".." or "." or ""))
        {
            throw new ArgumentException(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.TechnicalTemplates.Message015, (object)(ruta)), nameof(ruta));
        }

        return string.Join('/', partes);
    }
}