using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Sunat;
using System.Collections.Frozen;
using System.Globalization;

namespace InvoiceSystemPE.Sunat.Errors;

/// <summary>
/// Códigos de retorno de SUNAT (hoja "CódigosRetorno" del Excel de reglas de validación) y su traducción a
/// mensajes claros para el usuario final. Rangos según el Manual del programador:
/// <list type="table">
/// <item><term>0100–0999</term><description>Excepciones de SUNAT o de las credenciales: el comprobante no se recibió.</description></item>
/// <item><term>1000–1999</term><description>Excepciones del contribuyente (formato, nombre del archivo…): no se recibió.</description></item>
/// <item><term>2000–3999</term><description>Rechazo: el número queda usado.</description></item>
/// <item><term>4000 en adelante</term><description>Observaciones: el comprobante es válido.</description></item>
/// </list>
/// Las descripciones oficiales están en la tabla <c>Catalog.SunatResponseCode</c> (<see cref="ISunatResponseCodeRepository"/>).
/// </summary>
public static class SunatResponseCodes
{

    /// <summary>
    /// Fallas pasajeras del servicio de SUNAT: conviene reintentar más tarde sin cambiar nada.
    /// 0100–0138: "El sistema no puede responder su solicitud"; 0140: "Existe un documento igual en proceso";
    /// 0200–0254: "No se pudo procesar su solicitud".
    /// </summary>
    private static readonly FrozenSet<int> Temporary =
        new[] { 100, 109, 110, 125, 130, 131, 132, 133, 134, 135, 136, 137, 138, 140, 200, 201, 202, 250, 251, 252, 253, 254 }.ToFrozenSet();

    /// <summary>
    /// Mensajes propios para los códigos en los que el texto de SUNAT no le dice al usuario qué hacer.
    /// </summary>
    private static readonly FrozenDictionary<string, string> LightMessages = new Dictionary<string, string>
    {
        ["0100"] = AppResponseMessages.Sunat.Message020,
        ["0101"] = AppResponseMessages.Sunat.Message021,
        ["0102"] = AppResponseMessages.Sunat.Message022,
        ["0103"] = AppResponseMessages.Sunat.Message042,
        ["0104"] = AppResponseMessages.Sunat.Message023,
        ["0105"] = AppResponseMessages.Sunat.Message024,
        ["0106"] = AppResponseMessages.Sunat.Message025,
        ["0109"] = AppResponseMessages.Sunat.Message026,
        ["0111"] = AppResponseMessages.Sunat.Message027,
        ["0112"] = AppResponseMessages.Sunat.Message028,
        ["0113"] = AppResponseMessages.Sunat.Message029,
        ["0140"] = AppResponseMessages.Sunat.Message030,
        ["0154"] = AppResponseMessages.Sunat.Message031,
        ["1032"] = AppResponseMessages.Sunat.Message043,
        ["1033"] = AppResponseMessages.Sunat.Message032,
        ["1083"] = AppResponseMessages.Sunat.Message033,
        ["2800"] = AppResponseMessages.Sunat.Message034,
    }.ToFrozenDictionary(StringComparer.Ordinal);

    /// <summary>
    /// Mensaje para el usuario final: el propio si lo hay; si no, la descripción oficial de SUNAT con el código,
    /// o el texto que vino en la respuesta si el código no está en la tabla.
    /// </summary>
    /// <param name="code">Código de SUNAT.</param>
    /// <param name="officialDescription">Descripción oficial de la tabla <c>Catalog.SunatResponseCode</c>, o <c>null</c>.</param>
    /// <param name="responseText">Texto que vino en la respuesta (se usa si el código no es conocido).</param>
    /// <returns>El mensaje para el usuario.</returns>
    public static string MessageForUser(string code, string officialDescription, string responseText)
    {
        var normalized = Normalize(code);
        if (normalized is not null && LightMessages.TryGetValue(normalized, out var light))
        {
            return light;
        }

        var description = officialDescription ?? responseText?.Trim();
        if (string.IsNullOrEmpty(description))
        {
            return normalized is null ? AppResponseMessages.ProviderMessages.NoErrorDetail : string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.SunatTemplates.UnknownCode, normalized);
        }

        description = char.ToUpper(description[0], CultureInfo.GetCultureInfo("es-PE")) + description[1..];

        return normalized is null ? description : string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.SunatTemplates.CodeDescription, description, normalized);
    }

    /// <summary>
    /// Qué significa el código de un error (no de un CDR aceptado) para el envío.
    /// </summary>
    /// <param name="code">Código de SUNAT.</param>
    /// <returns>El resultado de la operación.</returns>
    public static SubmissionResult Classify(string code)
    {
        var normalized = Normalize(code);
        if (normalized is null)
        {
            return SubmissionResult.TemporaryError;
        }

        var number = int.Parse(normalized, CultureInfo.InvariantCulture);

        return number switch
        {
            _ when Temporary.Contains(number) => SubmissionResult.TemporaryError,
            1032 => SubmissionResult.Rejected,
            < 2000 => SubmissionResult.NotReceived,
            < 4000 => SubmissionResult.Rejected,
            _ => SubmissionResult.AcceptedWithObservations
        };
    }

    /// <summary>"100" → "0100". <c>null</c> si no es un número de 1 a 4 dígitos.</summary>
    /// <param name="code">Código de SUNAT.</param>
    /// <returns>El resultado de la operación.</returns>
    public static string Normalize(string code)
    {
        var clean = code?.Trim();

        return !string.IsNullOrEmpty(clean) && clean.Length <= 4 && clean.All(char.IsAsciiDigit) ? clean.PadLeft(4, '0') : null;
    }
}