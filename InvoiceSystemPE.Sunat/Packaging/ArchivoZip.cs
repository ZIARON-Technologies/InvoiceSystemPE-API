using InvoiceSystemPE.Common;
using System.IO.Compression;

namespace InvoiceSystemPE.Sunat.Packaging;

/// <summary>
/// ZIP de envío y de respuesta. SUNAT recibe un ZIP con un único XML del mismo nombre
/// (<c>20123456789-01-F001-1.zip</c> contiene <c>20123456789-01-F001-1.xml</c>) y responde con otro ZIP que
/// contiene la constancia (<c>R-20123456789-01-F001-1.xml</c>).
/// </summary>
public static class ArchivoZip
{
    /// <summary>
    /// Tamaño máximo que se acepta al descomprimir una respuesta (protege de archivos manipulados).
    /// </summary>
    private const long TamanoMaximoDescomprimido = 10 * 1024 * 1024;

    /// <summary>
    /// Crea el ZIP de envío con el XML adentro.
    /// </summary>
    /// <param name="nombreXml">Nombre del archivo dentro del ZIP, con extensión <c>.xml</c>.</param>
    /// <param name="contenido">Contenido del XML.</param>
    /// <returns>El resultado de la operación.</returns>
    public static byte[] Comprimir(string nombreXml, byte[] contenido)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nombreXml);
        ArgumentNullException.ThrowIfNull(contenido);

        using var memoria = new MemoryStream();
        using (var zip = new ZipArchive(memoria, ZipArchiveMode.Create, leaveOpen: true))
        {
            var entrada = zip.CreateEntry(nombreXml, CompressionLevel.Optimal);
            using var destino = entrada.Open();
            destino.Write(contenido);
        }

        return memoria.ToArray();
    }

    /// <summary>Devuelve el primer XML del ZIP (la constancia de SUNAT), o <c>null</c> si no trae ninguno.</summary>
    /// <exception cref="InvalidDataException">Si el ZIP está dañado o el XML es demasiado grande.</exception>
    /// <param name="zipBytes">Valor de entrada 'zipBytes'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static (string Nombre, byte[] Contenido)? ExtraerXml(byte[] zipBytes)
    {
        ArgumentNullException.ThrowIfNull(zipBytes);

        using var zip = new ZipArchive(new MemoryStream(zipBytes), ZipArchiveMode.Read);
        var entrada = zip.Entries.FirstOrDefault(e => e.FullName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase));
        if (entrada is null)
        {
            return null;
        }

        if (entrada.Length > TamanoMaximoDescomprimido)
        {
            throw new InvalidDataException(AppResponseMessages.TechnicalErrors.Message112);
        }

        using var origen = entrada.Open();
        using var memoria = new MemoryStream();
        origen.CopyTo(memoria);

        return (Path.GetFileName(entrada.FullName), memoria.ToArray());
    }
}