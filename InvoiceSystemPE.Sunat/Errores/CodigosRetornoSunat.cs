using System.Collections.Frozen;
using System.Globalization;

using InvoiceSystemPE.Domain.Sunat;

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
        ["0100"] = "SUNAT no está respondiendo en este momento. Lo volveremos a enviar automáticamente.",
        ["0101"] = "SUNAT no aceptó el usuario SOL. Revisa el usuario y la clave SOL de la empresa.",
        ["0102"] = "El usuario o la clave SOL no son correctos. Revísalos en la configuración de la empresa.",
        ["0103"] = "El usuario SOL no existe en SUNAT. Revisa el usuario SOL de la empresa.",
        ["0104"] = "La clave SOL no es correcta. Actualízala en la configuración de la empresa.",
        ["0105"] = "El usuario SOL está desactivado en SUNAT. Actívalo desde SUNAT Operaciones en Línea.",
        ["0106"] = "El usuario SOL no es válido para enviar comprobantes. Revisa el usuario SOL de la empresa.",
        ["0109"] = "El servicio de autenticación de SUNAT no está disponible. Lo volveremos a enviar automáticamente.",
        ["0111"] = "El usuario SOL no tiene el perfil de emisor electrónico. Dale ese perfil desde SUNAT Operaciones en Línea.",
        ["0112"] = "Para enviar comprobantes se necesita un usuario SOL secundario. Créalo en SUNAT Operaciones en Línea.",
        ["0113"] = "La empresa no está afiliada a la facturación electrónica en SUNAT.",
        ["0140"] = "SUNAT está procesando un comprobante igual. Lo volveremos a consultar automáticamente.",
        ["0154"] = "El usuario SOL no pertenece al RUC de la empresa, o el proveedor no está autorizado a enviar por ella.",
        ["1032"] = "SUNAT ya tiene este comprobante registrado como anulado o rechazado.",
        ["1033"] = "SUNAT ya tiene registrado este comprobante (probablemente de un envío anterior). Hay que consultar su constancia.",
        ["1083"] = "El RUC del cliente no existe en SUNAT. Revisa el número de RUC.",
        ["2800"] = "El tipo de documento del cliente no está permitido para este comprobante. En una factura, el cliente debe tener RUC.",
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
            return normalizado is null ? "SUNAT respondió con un error sin detalle." : $"SUNAT respondió con el código {normalizado}.";
        }

        descripcion = char.ToUpper(descripcion[0], CultureInfo.GetCultureInfo("es-PE")) + descripcion[1..];

        return normalizado is null ? descripcion : $"SUNAT: {descripcion} (código {normalizado}).";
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
            ?? throw new InvalidOperationException($"No se encontró el recurso incrustado '{Recurso}'.");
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