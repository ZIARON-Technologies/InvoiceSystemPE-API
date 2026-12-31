namespace InvoiceSystemPE.WebAPI.Middleware;

/// <summary>
/// Agrega a toda respuesta las cabeceras de seguridad del navegador: sin detección de tipo (nosniff), sin marcos
/// (frame-ancestors / X-Frame-Options), sin referer, sin acceso a cámara, micrófono, ubicación ni pagos, y con su
/// propia ventana (COOP). Las respuestas de <c>/api</c> son JSON o archivos: llevan una CSP que no permite cargar nada
/// y no se guardan en caché (tokens, datos de la empresa). Swagger (solo en Development) queda sin CSP para que cargue.
/// </summary>
public sealed class SecurityHeaderMiddleware(RequestDelegate next)
{
    /// <summary>CSP de las respuestas de la API: no carga ni ejecuta nada y no se puede incrustar.</summary>
    public const string ApiContentPolicy = "default-src 'none'; frame-ancestors 'none'; base-uri 'none'; form-action 'none'";

    /// <summary>Funciones del navegador que la API nunca necesita.</summary>
    public const string PermissionPolicy = "camera=(), microphone=(), geolocation=(), payment=(), usb=(), interest-cohort=()";

    /// <summary>
    /// Agrega las cabeceras justo antes de que salga la respuesta (también en errores y en 429).
    /// </summary>
    /// <param name="context">Contexto de la solicitud.</param>
    /// <returns>Una tarea que representa la operación asíncrona.</returns>
    public Task InvokeAsync(HttpContext context)
    {
        context.Response.OnStarting(() =>
        {
            var headers = context.Response.Headers;
            headers.XContentTypeOptions = "nosniff";
            headers.XFrameOptions = "DENY";
            headers["Referrer-Policy"] = "no-referrer";
            headers["Permissions-Policy"] = PermissionPolicy;
            headers["Cross-Origin-Opener-Policy"] = "same-origin";
            headers.Remove("X-Powered-By");
            if (context.Request.Path.StartsWithSegments("/api"))
            {
                headers.ContentSecurityPolicy = ApiContentPolicy;
                headers["Cross-Origin-Resource-Policy"] = "same-origin";
                headers.CacheControl = "no-store";
                headers.Pragma = "no-cache";
            }

            return Task.CompletedTask;
        });

        return next(context);
    }
}