using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Sunat;
using System.Collections.Frozen;
using System.Globalization;

namespace InvoiceSystemPE.Sunat.Errores;

/// <summary>
/// Códigos de retorno de SUNAT (hoja "CódigosRetorno" del Excel de reglas de validación) y su traducción a
/// mensajes claros para el usuario final. Rangos según el Manual del programador:
/// <list type="table">
/// <item><term>0100–0999</term><description>Excepciones de SUNAT o de las credenciales: el comprobante no se recibió.</description></item>
/// <item><term>1000–1999</term><description>Excepciones del contribuyente (formato, nombre del archivo…): no se recibió.</description></item>
/// <item><term>2000–3999</term><description>Rechazo: el número queda usado.</description></item>
/// <item><term>4000 en adelante</term><description>Observaciones: el comprobante es válido.</description></item>
/// </list>
/// La lista se regenera con <c>tools/sunat/generar_codigos_retorno.py</c>; no se edita a mano.
/// </summary>
public static class CodigosRetornoSunat
{

    /// <summary>
    /// Define el valor constante Recurso.
    /// </summary>
    private const string Recurso = "InvoiceSystemPE.Sunat.Errores.Data.codigos-retorno.tsv";

    /// <summary>
    /// Fallas pasajeras del servicio de SUNAT: conviene reintentar más tarde sin cambiar nada.
    /// 0100–0138: "El sistema no puede responder su solicitud"; 0140: "Existe un documento igual en proceso";
    /// 0200–0254: "No se pudo procesar su solicitud".
    /// </summary>
    private static readonly FrozenSet<int> Temporales =
        new[] { 100, 109, 110, 125, 130, 131, 132, 133, 134, 135, 136, 137, 138, 140, 200, 201, 202, 250, 251, 252, 253, 254 }.ToFrozenSet();

    /// <summary>
    /// Mensajes propios para los códigos en los que el texto de SUNAT no le dice al usuario qué hacer.
    /// </summary>
    private static readonly FrozenDictionary<string, string> MensajesClaros = new Dictionary<string, string>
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
    /// Almacena el estado asociado a Descripciones.
    /// </summary>
    private static readonly Lazy<FrozenDictionary<string, string>> Descripciones = new(Cargar);

    /// <summary>
    /// Cantidad de códigos cargados (para las pruebas).
    /// </summary>
    public static int Cantidad
    {
        get
        {
            return Descripciones.Value.Count;
        }
    }

    /// <summary>Descripción oficial de SUNAT para el código, o <c>null</c> si no está en la lista.</summary>
    /// <param name="codigo">Código con o sin ceros a la izquierda ("100" o "0100").</param>
    /// <returns>El resultado de la operación.</returns>
    public static string Descripcion(string codigo)
    {
        var normalizado = Normalizar(codigo);

        return normalizado is not null && Descripciones.Value.TryGetValue(normalizado, out var texto) ? texto : null;
    }

    /// <summary>
    /// Mensaje para el usuario final: el propio si lo hay; si no, la descripción oficial de SUNAT con el código,
    /// o el texto que vino en la respuesta si el código no está en la lista.
    /// </summary>
    /// <param name="codigo">Código de SUNAT.</param>
    /// <param name="textoRespuesta">Texto que vino en la respuesta (se usa si el código no es conocido).</param>
    /// <returns>El resultado de la operación.</returns>
    public static string MensajeParaUsuario(string codigo, string textoRespuesta)
    {
        var normalizado = Normalizar(codigo);
        if (normalizado is not null && MensajesClaros.TryGetValue(normalizado, out var claro))
        {
            return claro;
        }

        var descripcion = Descripcion(normalizado) ?? textoRespuesta?.Trim();
        if (string.IsNullOrEmpty(descripcion))
        {
            return normalizado is null ? AppResponseMessages.ProviderMessages.NoErrorDetail : string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.SunatTemplates.UnknownCode, normalizado);
        }

        descripcion = char.ToUpper(descripcion[0], CultureInfo.GetCultureInfo("es-PE")) + descripcion[1..];

        return normalizado is null ? descripcion : string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.SunatTemplates.CodeDescription, descripcion, normalizado);
    }

    /// <summary>
    /// Qué significa el código de un error (no de un CDR aceptado) para el envío.
    /// </summary>
    /// <param name="codigo">Valor de entrada 'codigo'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static ResultadoEnvio Clasificar(string codigo)
    {
        var normalizado = Normalizar(codigo);
        if (normalizado is null)
        {
            return ResultadoEnvio.ErrorTemporal;
        }

        var numero = int.Parse(normalizado, CultureInfo.InvariantCulture);

        return numero switch
        {
            _ when Temporales.Contains(numero) => ResultadoEnvio.ErrorTemporal,
            1032 => ResultadoEnvio.Rechazado,
            < 2000 => ResultadoEnvio.NoRecibido,
            < 4000 => ResultadoEnvio.Rechazado,
            _ => ResultadoEnvio.AceptadoConObservaciones
        };
    }

    /// <summary>"100" → "0100". <c>null</c> si no es un número de 1 a 4 dígitos.</summary>
    /// <param name="codigo">Valor de entrada 'codigo'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static string Normalizar(string codigo)
    {
        var limpio = codigo?.Trim();

        return !string.IsNullOrEmpty(limpio) && limpio.Length <= 4 && limpio.All(char.IsAsciiDigit) ? limpio.PadLeft(4, '0') : null;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    private static FrozenDictionary<string, string> Cargar()
    {
        using var flujo = typeof(CodigosRetornoSunat).Assembly.GetManifestResourceStream(Recurso)
            ?? throw new InvalidOperationException(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.TechnicalTemplates.Message017, (object)(Recurso)));
        using var lector = new StreamReader(flujo);

        var codigos = new Dictionary<string, string>(StringComparer.Ordinal);
        while (lector.ReadLine() is { } linea)
        {
            var partes = linea.Split('\t', 2);
            if (partes.Length == 2 && partes[0].Length > 0)
            {
                codigos[partes[0]] = partes[1];
            }
        }

        return codigos.ToFrozenDictionary(StringComparer.Ordinal);
    }
}