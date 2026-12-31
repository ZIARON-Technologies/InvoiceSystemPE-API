using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Interfaces;

using Microsoft.Extensions.Options;

namespace InvoiceSystemPE.Infrastructure.Storage;

/// <summary>
/// Guarda los archivos en una carpeta del disco (desarrollo y pruebas). En Azure se reemplazará por Blob Storage
/// con la misma interfaz. Cada archivo se escribe primero en un temporal y luego se renombra, para que nunca quede
/// a medio escribir.
/// </summary>
public sealed class AlmacenamientoLocal(IOptions<OpcionesAlmacenamiento> opciones) : IAlmacenamientoArchivos
{

    /// <summary>
    /// Almacena el estado asociado a _raiz.
    /// </summary>
    private readonly string _raiz = Path.GetFullPath(opciones.Value.RutaEfectiva);

    /// <summary>Separadores aceptados en rutas provenientes de distintos sistemas.</summary>
    private static readonly char[] SeparadoresRuta = ['/', '\\'];

    /// <inheritdoc />
    /// <param name="ruta">Valor de entrada 'ruta'.</param>
    /// <param name="contenido">Valor de entrada 'contenido'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task GuardarAsync(string ruta, byte[] contenido, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(contenido);
        var destino = RutaCompleta(ruta);
        Directory.CreateDirectory(Path.GetDirectoryName(destino));

        var temporal = destino + ".tmp";
        await File.WriteAllBytesAsync(temporal, contenido, cancellationToken);
        File.Move(temporal, destino, overwrite: true);
    }

    /// <inheritdoc />
    /// <param name="ruta">Valor de entrada 'ruta'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<byte[]> LeerAsync(string ruta, CancellationToken cancellationToken = default)
    {
        var origen = RutaCompleta(ruta);

        return File.Exists(origen) ? await File.ReadAllBytesAsync(origen, cancellationToken) : null;
    }

    /// <summary>
    /// Convierte la ruta relativa en absoluta, sin permitir salir de la carpeta raíz.
    /// </summary>
    /// <param name="ruta">Valor de entrada 'ruta'.</param>
    /// <returns>El resultado de la operación.</returns>
    private string RutaCompleta(string ruta)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ruta);
        if (Path.IsPathRooted(ruta) || ruta.Split(SeparadoresRuta).Any(parte => parte is ".." or "."))
        {
            throw new ArgumentException(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.TechnicalTemplates.Message015, (object)(ruta)), nameof(ruta));
        }

        var completa = Path.GetFullPath(Path.Combine(_raiz, ruta.Replace('/', Path.DirectorySeparatorChar)));
        if (!completa.StartsWith(_raiz + Path.DirectorySeparatorChar, StringComparison.Ordinal))
        {
            throw new ArgumentException(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.TechnicalTemplates.Message015, (object)(ruta)), nameof(ruta));
        }

        return completa;
    }
}