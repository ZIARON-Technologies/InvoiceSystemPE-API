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
    /// <param name="serie">Valor de entrada 'serie'.</param>
    /// <param name="numero">Valor de entrada 'numero'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static string SerieNumero(string serie, int numero)
    {
        return $"{serie}-{numero.ToString("D8", CultureInfo.InvariantCulture)}";
    }

    /// <summary>Nombre sin extensión: <c>20123456789-01-F001-1</c>.</summary>
    /// <param name="comprobante">Valor de entrada 'comprobante'.</param>
    /// <param name="ruc">Valor de entrada 'ruc'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static string Nombre(Comprobante comprobante, string ruc)
    {
        return $"{ruc}-{comprobante.TipoDocumento}-{comprobante.Serie}-{comprobante.Numero.ToString(CultureInfo.InvariantCulture)}";
    }

    /// <summary>
    /// Ruta del XML firmado.
    /// </summary>
    /// <param name="comprobante">Valor de entrada 'comprobante'.</param>
    /// <param name="ruc">Valor de entrada 'ruc'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static string RutaXml(Comprobante comprobante, string ruc)
    {
        return Carpeta(comprobante, ruc) + Nombre(comprobante, ruc) + ".xml";
    }

    /// <summary>
    /// Ruta del ZIP con la constancia de recepción (CDR).
    /// </summary>
    /// <param name="comprobante">Valor de entrada 'comprobante'.</param>
    /// <param name="ruc">Valor de entrada 'ruc'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static string RutaCdr(Comprobante comprobante, string ruc)
    {
        return Carpeta(comprobante, ruc) + "R-" + Nombre(comprobante, ruc) + ".zip";
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="c">Valor de entrada 'c'.</param>
    /// <param name="ruc">Valor de entrada 'ruc'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static string Carpeta(Comprobante c, string ruc)
    {
        return string.Create(CultureInfo.InvariantCulture, $"{ruc}/{c.FechaEmision:yyyy}/{c.FechaEmision:MM}/");
    }
}