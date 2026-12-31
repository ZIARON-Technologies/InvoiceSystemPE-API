using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Interfaces;

using Microsoft.Extensions.Options;

namespace InvoiceSystemPE.Infrastructure.Storage;

/// <summary>
/// Guarda los archivos en una carpeta del disco (desarrollo y pruebas). En Azure se reemplazará por Blob Storage
/// con la misma interfaz. Cada archivo se escribe primero en un temporal y luego se renombra, para que nunca quede
/// a medio escribir.
/// </summary>
public sealed class LocalFileStorage(IOptions<FileStorageOptions> options) : IFileStorage
{

    /// <summary>
    /// Almacena el estado asociado a _raiz.
    /// </summary>
    private readonly string _root = Path.GetFullPath(options.Value.EffectivePath);

    /// <summary>Separadores aceptados en rutas provenientes de distintos sistemas.</summary>
    private static readonly char[] PathSeparators = ['/', '\\'];

    /// <summary>
    /// Guarda (o reemplaza) el archivo en la ruta indicada.
    /// </summary>
    /// <param name="path">Valor de entrada 'path'.</param>
    /// <param name="content">Valor de entrada 'content'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task SaveAsync(string path, byte[] content, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);
        var destination = CompletePath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(destination));

        var temporary = destination + ".tmp";
        await File.WriteAllBytesAsync(temporary, content, cancellationToken);
        File.Move(temporary, destination, overwrite: true);
    }

    /// <summary>Lee el archivo; <c>null</c> si no existe.</summary>
    /// <param name="path">Valor de entrada 'path'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<byte[]> ReadAsync(string path, CancellationToken cancellationToken = default)
    {
        var source = CompletePath(path);

        return File.Exists(source) ? await File.ReadAllBytesAsync(source, cancellationToken) : null;
    }

    /// <summary>
    /// Convierte la ruta relativa en absoluta, sin permitir salir de la carpeta raíz.
    /// </summary>
    /// <param name="path">Valor de entrada 'path'.</param>
    /// <returns>El resultado de la operación.</returns>
    private string CompletePath(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        if (Path.IsPathRooted(path) || path.Split(PathSeparators).Any(part => part is ".." or "."))
        {
            throw new ArgumentException(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.TechnicalTemplates.Message015, (object)(path)), nameof(path));
        }

        var complete = Path.GetFullPath(Path.Combine(_root, path.Replace('/', Path.DirectorySeparatorChar)));
        if (!complete.StartsWith(_root + Path.DirectorySeparatorChar, StringComparison.Ordinal))
        {
            throw new ArgumentException(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.TechnicalTemplates.Message015, (object)(path)), nameof(path));
        }

        return complete;
    }
}