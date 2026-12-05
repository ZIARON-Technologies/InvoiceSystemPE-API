using OpenTelemetry;
using System.Diagnostics;

namespace InvoiceSystemPE.Infrastructure.Observabilidad;

/// <summary>
/// Última barrera antes de exportar una traza. No depende de la configuración de cada instrumentación:
/// <list type="bullet">
/// <item><c>url.full</c> queda solo en esquema, servidor y puerto (la ruta y la consulta pueden llevar tokens o
/// identificadores del proveedor); <c>url.path</c> se reemplaza por la plantilla <c>http.route</c> o se quita;
/// <c>url.query</c> se quita.</item>
/// <item>Se quitan IP y navegador del cliente, cabeceras, parámetros SQL, mensajes y pilas de excepción y, salvo que se
/// habilite, el texto SQL.</item>
/// <item>La descripción del estado de error se vacía (puede repetir el mensaje de una excepción).</item>
/// <item>Cualquier otro valor de texto que parezca un token (JWT o <c>Bearer</c>) se reemplaza.</item>
/// </list>
/// Los eventos de excepción no se pueden quitar de una actividad: por eso toda instrumentación se registra con
/// <c>RecordException = false</c>.
/// </summary>
/// <param name="incluirTextoSql">Conserva el texto SQL.</param>
public sealed class ProcesadorDatosSensibles(bool incluirTextoSql) : BaseProcessor<Activity>
{
    /// <summary>Etiquetas con texto SQL según las distintas versiones de las convenciones.</summary>
    private static readonly string[] EtiquetasSql = ["db.statement", "db.query.text"];

    /// <summary>Etiquetas que nunca se exportan (datos personales del cliente o detalles de errores).</summary>
    private static readonly string[] EtiquetasProhibidas =
    [
        "url.query", "client.address", "client.port", "network.peer.address", "network.peer.port", "user_agent.original",
        "http.user_agent", "http.client_ip", "net.peer.ip", "net.sock.peer.addr", "http.url", "http.target",
        "exception.message", "exception.stacktrace", "db.user", "enduser.id", "enduser.role"
    ];

    /// <summary>Prefijos de etiquetas que nunca se exportan.</summary>
    private static readonly string[] PrefijosProhibidos = ["http.request.header.", "http.response.header.", "db.query.parameter.", "db.parameter.", "enduser."];

    /// <inheritdoc />
    public override void OnEnd(Activity data)
    {
        foreach (var etiqueta in EtiquetasProhibidas)
        {
            data.SetTag(etiqueta, null);
        }

        if (data.GetTagItem("url.path") is not null)
        {
            data.SetTag("url.path", data.GetTagItem("http.route") as string);
        }

        if (data.GetTagItem("url.full") is string completa)
        {
            data.SetTag("url.full", SoloServidor(completa));
        }

        if (!incluirTextoSql)
        {
            foreach (var etiqueta in EtiquetasSql)
            {
                data.SetTag(etiqueta, null);
            }
        }

        var revisar = data.TagObjects.ToList();
        foreach (var (clave, valor) in revisar)
        {
            if (PrefijosProhibidos.Any(p => clave.StartsWith(p, StringComparison.Ordinal)))
            {
                data.SetTag(clave, null);
            }
            else if (valor is string texto && PareceToken(texto))
            {
                data.SetTag(clave, "[oculto]");
            }
        }

        if (data.Status == ActivityStatusCode.Error && data.StatusDescription is not null)
        {
            data.SetStatus(ActivityStatusCode.Error);
        }
    }

    /// <summary>
    /// Deja de una URL solo el esquema, el servidor y el puerto.
    /// </summary>
    /// <param name="url">URL completa.</param>
    /// <returns><c>https://servidor[:puerto]</c>, o null si no es una URL absoluta.</returns>
    public static string SoloServidor(string url)
    {
        return Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https"
            ? uri.GetLeftPart(UriPartial.Authority).Replace(uri.UserInfo + "@", string.Empty, StringComparison.Ordinal)
            : null;
    }

    /// <summary>
    /// Indica si un texto contiene algo con forma de token.
    /// </summary>
    /// <param name="texto">Valor de la etiqueta.</param>
    /// <returns>Verdadero si parece un JWT o una cabecera Bearer.</returns>
    private static bool PareceToken(string texto)
    {
        return texto.Contains("Bearer ", StringComparison.OrdinalIgnoreCase)
            || texto.Split([' ', '"', '\'', '=', ':', ',', ';', '&', '?', '/'], StringSplitOptions.RemoveEmptyEntries).Any(EsJwt);
    }

    /// <summary>
    /// Indica si una palabra tiene la forma de un JWT: empieza con <c>eyJ</c> y tiene tres partes separadas por punto,
    /// las dos primeras de al menos 5 caracteres Base64Url.
    /// </summary>
    /// <param name="palabra">Palabra a revisar.</param>
    /// <returns>Verdadero si parece un JWT.</returns>
    private static bool EsJwt(string palabra)
    {
        var partes = palabra.Split('.');
        return palabra.StartsWith("eyJ", StringComparison.Ordinal) && partes.Length == 3 && partes[0].Length >= 5 && partes[1].Length >= 5 && partes.All(parte => parte.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_'));
    }
}