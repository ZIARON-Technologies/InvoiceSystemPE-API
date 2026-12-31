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
public sealed class BlobFileStorage(BlobContainerClient container) : IFileStorage
{
    /// <summary>Código HTTP de un blob que no existe.</summary>
    private const int NotFound = 404;

    /// <summary>Separadores aceptados en rutas provenientes de distintos sistemas.</summary>
    private static readonly char[] PathSeparators = ['/', '\\'];

    /// <summary>Guarda (o reemplaza) el archivo en la ruta indicada.</summary>
    /// <param name="path">Ruta relativa del archivo.</param>
    /// <param name="content">Contenido del archivo.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>La tarea de la operación.</returns>
    public async Task SaveAsync(string path, byte[] content, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);
        await container.GetBlobClient(BlobName(path)).UploadAsync(BinaryData.FromBytes(content), overwrite: true, cancellationToken);
    }

    /// <summary>Lee el archivo; <c>null</c> si no existe.</summary>
    /// <param name="path">Ruta relativa del archivo.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El contenido, o <c>null</c> si no existe.</returns>
    public async Task<byte[]> ReadAsync(string path, CancellationToken cancellationToken = default)
    {
        var blob = container.GetBlobClient(BlobName(path));
        try
        {
            var download = await blob.DownloadContentAsync(cancellationToken);
            return download.Value.Content.ToArray();
        }
        catch (RequestFailedException ex) when (ex.Status == NotFound)
        {
            return null;
        }
    }

    /// <summary>
    /// Convierte la ruta relativa en el nombre del blob (con <c>/</c>), con las mismas reglas que el disco: sin rutas
    /// absolutas ni segmentos <c>.</c> o <c>..</c>.
    /// </summary>
    /// <param name="path">Ruta relativa del archivo.</param>
    /// <returns>El nombre del blob.</returns>
    private static string BlobName(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var parts = path.Split(PathSeparators);
        if (Path.IsPathRooted(path) || path.StartsWith('/') || parts.Any(part => part is ".." or "." or ""))
        {
            throw new ArgumentException(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.TechnicalTemplates.Message015, (object)(path)), nameof(path));
        }

        return string.Join('/', parts);
    }
}