using InvoiceSystemPE.Common;
using System.IO.Compression;

namespace InvoiceSystemPE.Sunat.Packaging;

/// <summary>
/// ZIP de envío y de respuesta. SUNAT recibe un ZIP con un único XML del mismo nombre
/// (<c>20123456789-01-F001-1.zip</c> contiene <c>20123456789-01-F001-1.xml</c>) y responde con otro ZIP que
/// contiene la constancia (<c>R-20123456789-01-F001-1.xml</c>).
/// </summary>
public static class ZipFile
{
    /// <summary>
    /// Tamaño máximo que se acepta al descomprimir una respuesta (protege de archivos manipulados).
    /// </summary>
    private const long DecompressedMaxSize = 10 * 1024 * 1024;

    /// <summary>
    /// Crea el ZIP de envío con el XML adentro.
    /// </summary>
    /// <param name="xmlName">Nombre del archivo dentro del ZIP, con extensión <c>.xml</c>.</param>
    /// <param name="content">Contenido del XML.</param>
    /// <returns>El resultado de la operación.</returns>
    public static byte[] Compress(string xmlName, byte[] content)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(xmlName);
        ArgumentNullException.ThrowIfNull(content);

        using var memory = new MemoryStream();
        using (var zip = new ZipArchive(memory, ZipArchiveMode.Create, leaveOpen: true))
        {
            var input = zip.CreateEntry(xmlName, CompressionLevel.Optimal);
            using var destination = input.Open();
            destination.Write(content);
        }

        return memory.ToArray();
    }

    /// <summary>Devuelve el primer XML del ZIP (la constancia de SUNAT), o <c>null</c> si no trae ninguno.</summary>
    /// <exception cref="InvalidDataException">Si el ZIP está dañado o el XML es demasiado grande.</exception>
    /// <param name="zipBytes">Valor de entrada 'zipBytes'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static (string Name, byte[] Content)? ExtractXml(byte[] zipBytes)
    {
        ArgumentNullException.ThrowIfNull(zipBytes);

        using var zip = new ZipArchive(new MemoryStream(zipBytes), ZipArchiveMode.Read);
        var input = zip.Entries.FirstOrDefault(e => e.FullName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase));
        if (input is null)
        {
            return null;
        }

        if (input.Length > DecompressedMaxSize)
        {
            throw new InvalidDataException(AppResponseMessages.TechnicalErrors.Message112);
        }

        using var source = input.Open();
        using var memory = new MemoryStream();
        source.CopyTo(memory);

        return (Path.GetFileName(input.FullName), memory.ToArray());
    }
}