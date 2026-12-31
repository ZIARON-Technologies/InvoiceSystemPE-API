using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Catalogs;
using System.Text.RegularExpressions;

namespace InvoiceSystemPE.Application.Series;

/// <summary>
/// Qué series se pueden crear. Formato de SUNAT (Manual del programador y reglas de validación): 4 caracteres; la
/// factura y sus notas empiezan con F, la boleta y sus notas con B, la guía de remisión remitente con T y la
/// transportista con V. Las series que empiezan con un número son de contingencia (comprobantes físicos) y no se usan
/// aquí.
/// </summary>
public static partial class ReglasSerie
{
    /// <summary>
    /// Número más alto que admite SUNAT (8 dígitos).
    /// </summary>
    public const int NumeroMaximo = 99_999_999;

    /// <summary>
    /// Tipos de documento con serie (catálogo 01) y su nombre para la pantalla. Cada comprobante que emite el sistema es
    /// electrónico ("Factura electrónica", "Boleta de venta electrónica" en las Reglas de validación de SUNAT; la
    /// boleta se abrevia "Boleta electrónica"). El catálogo 01 guarda la descripción oficial corta ("Factura").
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string> TiposDocumento = new Dictionary<string, string>
    {
        [TipoDocumento.Factura] = AppResponseMessages.SeriesLabels.Message001,
        [TipoDocumento.Boleta] = AppResponseMessages.SeriesLabels.Message002,
        [TipoDocumento.NotaCredito] = AppResponseMessages.SeriesLabels.Message003,
        [TipoDocumento.NotaDebito] = AppResponseMessages.SeriesLabels.Message004,
        [TipoDocumento.GuiaRemisionRemitente] = AppResponseMessages.SeriesLabels.Message005,
        [TipoDocumento.GuiaRemisionTransportista] = AppResponseMessages.SeriesLabels.Message006
    };

    /// <summary>
    /// Código limpio (sin espacios, en mayúsculas) y el error si no cumple el formato del tipo.
    /// </summary>
    /// <param name="tipoDocumento">Tipo de documento ya validado.</param>
    /// <param name="codigo">Código escrito por el usuario.</param>
    /// <returns>El resultado de la operación.</returns>
    public static (string Codigo, string Error) ValidarCodigo(string tipoDocumento, string codigo)
    {
        var limpio = (codigo ?? string.Empty).Trim().ToUpperInvariant();
        if (tipoDocumento is TipoDocumento.GuiaRemisionRemitente or TipoDocumento.GuiaRemisionTransportista)
        {
            var esRemitente = tipoDocumento == TipoDocumento.GuiaRemisionRemitente;
            var letra = esRemitente ? 'T' : 'V';
            var nombre = esRemitente ? AppResponseMessages.SeriesLabels.Message007 : AppResponseMessages.SeriesLabels.Message008;
            if (FormatoGuia().IsMatch(limpio) && limpio[0] == letra)
            {
                return (limpio, null);
            }

            return (limpio, string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.SeriesLabels.GuideFormat, nombre, letra));
        }

        if (!Formato().IsMatch(limpio))
        {
            return (limpio, AppResponseMessages.Availability.InvalidSeriesFormat);
        }

        var error = tipoDocumento switch
        {
            TipoDocumento.Factura when limpio[0] != 'F' => AppResponseMessages.SeriesLabels.Message009,
            TipoDocumento.Boleta when limpio[0] != 'B' => AppResponseMessages.SeriesLabels.Message010,
            TipoDocumento.NotaCredito or TipoDocumento.NotaDebito when limpio[0] is not ('F' or 'B') => AppResponseMessages.SeriesLabels.Message011,
            _ => null
        };

        return (limpio, error);
    }

    /// <summary>Obtiene el identificador del error de formato de la serie.</summary>
    /// <param name="tipoDocumento">Tipo de documento validado.</param>
    /// <param name="mensaje">Mensaje devuelto por la validación.</param>
    /// <returns>Código estable de la regla, si se reconoce.</returns>
    public static string CodigoError(string tipoDocumento, string mensaje)
    {
        if (mensaje is null)
        {
            return null;
        }

        if (tipoDocumento is TipoDocumento.GuiaRemisionRemitente or TipoDocumento.GuiaRemisionTransportista)
        {
            return AppResponseCodes.Messages.SeriesLabels.GuideFormat;
        }

        return mensaje switch
        {
            AppResponseMessages.Availability.InvalidSeriesFormat => AppResponseCodes.Messages.Availability.InvalidSeriesFormat,
            AppResponseMessages.SeriesLabels.Message009 => AppResponseCodes.Messages.SeriesLabels.Message009,
            AppResponseMessages.SeriesLabels.Message010 => AppResponseCodes.Messages.SeriesLabels.Message010,
            AppResponseMessages.SeriesLabels.Message011 => AppResponseCodes.Messages.SeriesLabels.Message011,
            _ => null
        };
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [GeneratedRegex("^[FB][A-Z0-9]{3}$")]
    private static partial Regex Formato();

    /// <summary>
    /// Formato de la serie de una guía de remisión electrónica (T### o V###).
    /// </summary>
    /// <returns>La expresión regular.</returns>
    [GeneratedRegex("^[TV][A-Z0-9]{3}$")]
    private static partial Regex FormatoGuia();
}