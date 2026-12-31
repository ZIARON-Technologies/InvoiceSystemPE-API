using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Observability;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.Observability;
using InvoiceSystemPE.WebAPI.Security;
using System.Diagnostics;

namespace InvoiceSystemPE.WebAPI.Middleware;

/// <summary>
/// Trazabilidad de cada solicitud: mide la duración (métrica por método, plantilla de ruta y estado), deja un evento
/// técnico cuando pasa el umbral de lentitud y audita los accesos denegados (403) de usuarios con sesión. Nunca guarda
/// cuerpos, cabeceras ni parámetros: solo la plantilla de la ruta (<c>api/comprobantes/{publicId}</c>).
/// </summary>
/// <param name="next">Siguiente middleware.</param>
/// <param name="options">Umbral de lentitud.</param>
/// <param name="events">Cola de eventos técnicos.</param>
/// <param name="scopes">Crea un alcance aparte para auditar la denegación.</param>
/// <param name="logger">Log de respaldo si la auditoría falla.</param>
public sealed class RequestTraceabilityMiddleware(RequestDelegate next, ObservabilityOptions options, ITechnicalEventLog events, IServiceScopeFactory scopes, ILogger<RequestTraceabilityMiddleware> logger)
{
    /// <summary>
    /// Procesa la solicitud.
    /// </summary>
    /// <param name="context">Solicitud actual.</param>
    /// <returns>Una tarea que termina con la solicitud.</returns>
    public async Task Invoke(HttpContext context)
    {
        var start = Stopwatch.GetTimestamp();
        // Une la traza exportada con la auditoría y el traceId que ve el usuario en un error 500.
        Activity.Current?.SetTag("invoicesystem.correlation", context.TraceIdentifier);
        try
        {
            await next(context);
        }
        finally
        {
            var duration = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            var path = Template(context);
            SystemTelemetry.RequestDuration.Record(duration,
                new KeyValuePair<string, object>("method", context.Request.Method),
                new KeyValuePair<string, object>("path", path),
                new KeyValuePair<string, object>("status", context.Response.StatusCode));
            if (duration >= options.SlowRequestThresholdMs)
            {
                events.Register(Event(context, TechnicalEvents.SlowRequest, path, (int)Math.Min(int.MaxValue, duration), null));
            }
        }

        if (context.Response.StatusCode == StatusCodes.Status403Forbidden && context.User.UserPublicId() is not null)
        {
            await AuditDenialAsync(context);
        }
    }

    /// <summary>
    /// Evento técnico de una solicitud, con la identidad tomada del token.
    /// </summary>
    /// <param name="context">Solicitud.</param>
    /// <param name="type">Tipo de evento.</param>
    /// <param name="path">Plantilla de la ruta.</param>
    /// <param name="durationMs">Duración, si aplica.</param>
    /// <param name="message">Texto breve sin datos sensibles.</param>
    /// <returns>El evento.</returns>
    public static TechnicalEvent Event(HttpContext context, string type, string path, int? durationMs, string message)
    {
        return new TechnicalEvent
        {
            Date = DateTime.UtcNow,
            Source = TechnicalEvents.ApiSource,
            Type = type,
            Path = path,
            Method = context.Request.Method,
            Code = context.Response.StatusCode,
            DurationMs = durationMs,
            Message = message,
            Correlation = context.TraceIdentifier,
            UserPublicId = context.User.UserPublicId(),
            CompanyPublicId = Guid.TryParse(context.User.FindFirst(Infrastructure.Security.SessionClaims.Company)?.Value, out var company) ? company : null
        };
    }

    /// <summary>
    /// Plantilla de la ruta (sin valores), o "no-path" cuando no hubo endpoint.
    /// </summary>
    /// <param name="context">Solicitud.</param>
    /// <returns>La plantilla, acotada a 200 caracteres.</returns>
    public static string Template(HttpContext context)
    {
        var template = (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText ?? "no-path";
        return template.Length > 200 ? template[..200] : template;
    }

    /// <summary>
    /// Audita el acceso denegado en un alcance propio, para no guardar por accidente cambios a medio hacer de la solicitud.
    /// Si la base de datos no responde, queda en el log y la respuesta no cambia.
    /// </summary>
    /// <param name="context">Solicitud denegada.</param>
    /// <returns>Una tarea que termina al registrar.</returns>
    private async Task AuditDenialAsync(HttpContext context)
    {
        try
        {
            var companyId = context.RequestServices.GetService<ICurrentCompany>()?.CompanyId;
            using var scope = scopes.CreateScope();
            await scope.ServiceProvider.GetRequiredService<IAuditLog>().RegisterAsync(new AuditLog
            {
                Action = AuditActions.DeniedAccess,
                Result = AuditResults.Denied,
                CompanyId = companyId,
                Entity = "Ruta",
                EntityId = context.Request.Method + " " + Template(context)
            }, CancellationToken.None);
        }
        catch (Exception ex)
        {
            // La excepción puede contener datos sensibles; solo se registra su tipo y la correlación.
#pragma warning disable S6667
            logger.LogWarning(AppResponseMessages.TechnicalLogs.Message038, ex.GetType().Name, context.TraceIdentifier);
#pragma warning restore S6667
        }
    }
}