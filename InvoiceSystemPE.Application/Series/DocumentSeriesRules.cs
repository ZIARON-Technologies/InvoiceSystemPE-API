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
public static partial class DocumentSeriesRules
{
    /// <summary>
    /// Número más alto que admite SUNAT (8 dígitos).
    /// </summary>
    public const int MaxNumber = 99_999_999;

    /// <summary>
    /// Tipos de documento con serie (catálogo 01) y su nombre para la pantalla. Cada comprobante que emite el sistema es
    /// electrónico ("Factura electrónica", "Boleta de venta electrónica" en las Reglas de validación de SUNAT; la
    /// boleta se abrevia "Boleta electrónica"). El catálogo 01 guarda la descripción oficial corta ("Factura").
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string> DocumentTypes = new Dictionary<string, string>
    {
        [DocumentType.Invoice] = AppResponseMessages.SeriesLabels.Message001,
        [DocumentType.Receipt] = AppResponseMessages.SeriesLabels.Message002,
        [DocumentType.CreditNote] = AppResponseMessages.SeriesLabels.Message003,
        [DocumentType.DebitNote] = AppResponseMessages.SeriesLabels.Message004,
        [DocumentType.SenderDespatchAdvice] = AppResponseMessages.SeriesLabels.Message005,
        [DocumentType.CarrierDespatchAdvice] = AppResponseMessages.SeriesLabels.Message006
    };

    /// <summary>
    /// Código limpio (sin espacios, en mayúsculas) y el error si no cumple el formato del tipo.
    /// </summary>
    /// <param name="documentType">Tipo de documento ya validado.</param>
    /// <param name="code">Código escrito por el usuario.</param>
    /// <returns>El resultado de la operación.</returns>
    public static (string Code, string Error) ValidateCode(string documentType, string code)
    {
        var clean = (code ?? string.Empty).Trim().ToUpperInvariant();
        if (documentType is DocumentType.SenderDespatchAdvice or DocumentType.CarrierDespatchAdvice)
        {
            var isSender = documentType == DocumentType.SenderDespatchAdvice;
            var letter = isSender ? 'T' : 'V';
            var name = isSender ? AppResponseMessages.SeriesLabels.Message007 : AppResponseMessages.SeriesLabels.Message008;
            if (DespatchAdviceFormat().IsMatch(clean) && clean[0] == letter)
            {
                return (clean, null);
            }

            return (clean, string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.SeriesLabels.GuideFormat, name, letter));
        }

        if (!Format().IsMatch(clean))
        {
            return (clean, AppResponseMessages.Availability.InvalidSeriesFormat);
        }

        var error = documentType switch
        {
            DocumentType.Invoice when clean[0] != 'F' => AppResponseMessages.SeriesLabels.Message009,
            DocumentType.Receipt when clean[0] != 'B' => AppResponseMessages.SeriesLabels.Message010,
            DocumentType.CreditNote or DocumentType.DebitNote when clean[0] is not ('F' or 'B') => AppResponseMessages.SeriesLabels.Message011,
            _ => null
        };

        return (clean, error);
    }

    /// <summary>Obtiene el identificador del error de formato de la serie.</summary>
    /// <param name="documentType">Tipo de documento validado.</param>
    /// <param name="message">Mensaje devuelto por la validación.</param>
    /// <returns>Código estable de la regla, si se reconoce.</returns>
    public static string ErrorCode(string documentType, string message)
    {
        if (message is null)
        {
            return null;
        }

        if (documentType is DocumentType.SenderDespatchAdvice or DocumentType.CarrierDespatchAdvice)
        {
            return AppResponseCodes.Messages.SeriesLabels.GuideFormat;
        }

        return message switch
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
    private static partial Regex Format();

    /// <summary>
    /// Formato de la serie de una guía de remisión electrónica (T### o V###).
    /// </summary>
    /// <returns>La expresión regular.</returns>
    [GeneratedRegex("^[TV][A-Z0-9]{3}$")]
    private static partial Regex DespatchAdviceFormat();
}