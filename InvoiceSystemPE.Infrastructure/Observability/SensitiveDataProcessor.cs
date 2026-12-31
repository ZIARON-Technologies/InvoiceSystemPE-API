using OpenTelemetry;
using System.Diagnostics;

namespace InvoiceSystemPE.Infrastructure.Observability;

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
/// <param name="includeSqlText">Conserva el texto SQL.</param>
public sealed class SensitiveDataProcessor(bool includeSqlText) : BaseProcessor<Activity>
{
    /// <summary>Etiquetas con texto SQL según las distintas versiones de las convenciones.</summary>
    private static readonly string[] SqlLabels = ["db.statement", "db.query.text"];

    /// <summary>Etiquetas que nunca se exportan (datos personales del cliente o detalles de errores).</summary>
    private static readonly string[] ForbiddenLabels =
    [
        "url.query", "client.address", "client.port", "network.peer.address", "network.peer.port", "user_agent.original",
        "http.user_agent", "http.client_ip", "net.peer.ip", "net.sock.peer.addr", "http.url", "http.target",
        "exception.message", "exception.stacktrace", "db.user", "enduser.id", "enduser.role"
    ];

    /// <summary>Prefijos de etiquetas que nunca se exportan.</summary>
    private static readonly string[] ForbiddenPrefixes = ["http.request.header.", "http.response.header.", "db.query.parameter.", "db.parameter.", "enduser."];

    /// <summary>
    /// Quita los datos personales y sensibles de la actividad antes de exportarla.
    /// </summary>
    /// <param name="data">Actividad que termina.</param>
    public override void OnEnd(Activity data)
    {
        foreach (var label in ForbiddenLabels)
        {
            data.SetTag(label, null);
        }

        if (data.GetTagItem("url.path") is not null)
        {
            data.SetTag("url.path", data.GetTagItem("http.route") as string);
        }

        if (data.GetTagItem("url.full") is string complete)
        {
            data.SetTag("url.full", ServerOnly(complete));
        }

        if (!includeSqlText)
        {
            foreach (var label in SqlLabels)
            {
                data.SetTag(label, null);
            }
        }

        var review = data.TagObjects.ToList();
        foreach (var (password, value) in review)
        {
            if (ForbiddenPrefixes.Any(p => password.StartsWith(p, StringComparison.Ordinal)))
            {
                data.SetTag(password, null);
            }
            else if (value is string text && SeemsToken(text))
            {
                data.SetTag(password, "[oculto]");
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
    public static string ServerOnly(string url)
    {
        return Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https"
            ? uri.GetLeftPart(UriPartial.Authority).Replace(uri.UserInfo + "@", string.Empty, StringComparison.Ordinal)
            : null;
    }

    /// <summary>
    /// Indica si un texto contiene algo con forma de token.
    /// </summary>
    /// <param name="text">Valor de la etiqueta.</param>
    /// <returns>Verdadero si parece un JWT o una cabecera Bearer.</returns>
    private static bool SeemsToken(string text)
    {
        return text.Contains("Bearer ", StringComparison.OrdinalIgnoreCase)
            || text.Split([' ', '"', '\'', '=', ':', ',', ';', '&', '?', '/'], StringSplitOptions.RemoveEmptyEntries).Any(IsJwt);
    }

    /// <summary>
    /// Indica si una palabra tiene la forma de un JWT: empieza con <c>eyJ</c> y tiene tres partes separadas por punto,
    /// las dos primeras de al menos 5 caracteres Base64Url.
    /// </summary>
    /// <param name="word">Palabra a revisar.</param>
    /// <returns>Verdadero si parece un JWT.</returns>
    private static bool IsJwt(string word)
    {
        var parts = word.Split('.');
        return word.StartsWith("eyJ", StringComparison.Ordinal) && parts.Length == 3 && parts[0].Length >= 5 && parts[1].Length >= 5 && parts.All(part => part.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_'));
    }
}