using System.Globalization;

using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Application.Comprobantes;

/// <summary>
/// Rutas de los archivos de un comprobante en el almacenamiento: <c>RUC/AAAA/MM/</c> según la fecha de emisión.
/// El XML se llama como lo exige SUNAT (<c>RUC-TT-SERIE-NUMERO.xml</c>) y la constancia, <c>R-RUC-TT-SERIE-NUMERO.zip</c>.
/// </summary>
public static class ArchivosComprobante
{
    /// <summary>
    /// Serie y número para mostrar, con el número a 8 dígitos como en los comprobantes impresos: <c>F001-00000025</c>.
    /// Es solo visual: en el XML y en el nombre del archivo el número va sin ceros (<c>F001-25</c>), que es lo que ya
    /// acepta SUNAT; para SUNAT ambos son el mismo comprobante.
    /// </summary>
    public static string SerieNumero(string serie, int numero) =>
        $"{serie}-{numero.ToString("D8", CultureInfo.InvariantCulture)}";

    /// <summary>Nombre sin extensión: <c>20123456789-01-F001-1</c>.</summary>
    public static string Nombre(Comprobante comprobante, string ruc) =>
        $"{ruc}-{comprobante.TipoDocumento}-{comprobante.Serie}-{comprobante.Numero.ToString(CultureInfo.InvariantCulture)}";

    /// <summary>Ruta del XML firmado.</summary>
    public static string RutaXml(Comprobante comprobante, string ruc) => Carpeta(comprobante, ruc) + Nombre(comprobante, ruc) + ".xml";

    /// <summary>Ruta del ZIP con la constancia de recepción (CDR).</summary>
    public static string RutaCdr(Comprobante comprobante, string ruc) => Carpeta(comprobante, ruc) + "R-" + Nombre(comprobante, ruc) + ".zip";

    private static string Carpeta(Comprobante c, string ruc) =>
        string.Create(CultureInfo.InvariantCulture, $"{ruc}/{c.FechaEmision:yyyy}/{c.FechaEmision:MM}/");
}