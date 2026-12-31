using InvoiceSystemPE.Domain.Entities;
using System.Globalization;

namespace InvoiceSystemPE.Application.Documents;

/// <summary>
/// Rutas de los archivos de un comprobante en el almacenamiento: <c>RUC/AAAA/MM/</c> según la fecha de emisión.
/// El XML se llama como lo exige SUNAT (<c>RUC-TT-SERIE-NUMERO.xml</c>) y la constancia, <c>R-RUC-TT-SERIE-NUMERO.zip</c>.
/// </summary>
public static class DocumentFiles
{
    /// <summary>
    /// Serie y número para mostrar, con el número a 8 dígitos como en los comprobantes impresos: <c>F001-00000025</c>.
    /// Es solo visual: en el XML y en el nombre del archivo el número va sin ceros (<c>F001-25</c>), que es lo que ya
    /// acepta SUNAT; para SUNAT ambos son el mismo comprobante.
    /// </summary>
    /// <param name="series">Valor de entrada 'series'.</param>
    /// <param name="number">Valor de entrada 'number'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static string SeriesNumber(string series, int number)
    {
        return $"{series}-{number.ToString("D8", CultureInfo.InvariantCulture)}";
    }

    /// <summary>Nombre sin extensión: <c>20123456789-01-F001-1</c>.</summary>
    /// <param name="document">Valor de entrada 'document'.</param>
    /// <param name="ruc">Valor de entrada 'ruc'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static string Name(Document document, string ruc)
    {
        return $"{ruc}-{document.DocumentType}-{document.Series}-{document.Number.ToString(CultureInfo.InvariantCulture)}";
    }

    /// <summary>
    /// Ruta del XML firmado.
    /// </summary>
    /// <param name="document">Valor de entrada 'document'.</param>
    /// <param name="ruc">Valor de entrada 'ruc'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static string XmlPath(Document document, string ruc)
    {
        return Folder(document, ruc) + Name(document, ruc) + ".xml";
    }

    /// <summary>
    /// Ruta del ZIP con la constancia de recepción (CDR).
    /// </summary>
    /// <param name="document">Valor de entrada 'document'.</param>
    /// <param name="ruc">Valor de entrada 'ruc'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static string CdrPath(Document document, string ruc)
    {
        return Folder(document, ruc) + "R-" + Name(document, ruc) + ".zip";
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="c">Valor de entrada 'c'.</param>
    /// <param name="ruc">Valor de entrada 'ruc'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static string Folder(Document c, string ruc)
    {
        return string.Create(CultureInfo.InvariantCulture, $"{ruc}/{c.IssueDate:yyyy}/{c.IssueDate:MM}/");
    }
}