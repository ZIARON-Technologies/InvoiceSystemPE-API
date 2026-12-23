using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Observabilidad;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.Observabilidad;
using InvoiceSystemPE.WebAPI.Seguridad;
using System.Diagnostics;

namespace InvoiceSystemPE.WebAPI.Middleware;

/// <summary>
/// Trazabilidad de cada solicitud: mide la duración (métrica por método, plantilla de ruta y estado), deja un evento
/// técnico cuando pasa el umbral de lentitud y audita los accesos denegados (403) de usuarios con sesión. Nunca guarda
/// cuerpos, cabeceras ni parámetros: solo la plantilla de la ruta (<c>api/comprobantes/{idPublico}</c>).
/// </summary>
/// <param name="next">Siguiente middleware.</param>
/// <param name="opciones">Umbral de lentitud.</param>
/// <param name="eventos">Cola de eventos técnicos.</param>
/// <param name="alcances">Crea un alcance aparte para auditar la denegación.</param>
/// <param name="logger">Log de respaldo si la auditoría falla.</param>
public sealed class TrazabilidadSolicitudMiddleware(RequestDelegate next, OpcionesObservabilidad opciones, IRegistroEventosTecnicos eventos, IServiceScopeFactory alcances, ILogger<TrazabilidadSolicitudMiddleware> logger)
{
    /// <summary>
    /// Procesa la solicitud.
    /// </summary>
    /// <param name="context">Solicitud actual.</param>
    /// <returns>Una tarea que termina con la solicitud.</returns>
    public async Task Invoke(HttpContext context)
    {
        var inicio = Stopwatch.GetTimestamp();
        // Une la traza exportada con la auditoría y el traceId que ve el usuario en un error 500.
        Activity.Current?.SetTag("invoicesystem.correlacion", context.TraceIdentifier);
        try
        {
            await next(context);
        }
        finally
        {
            var duracion = Stopwatch.GetElapsedTime(inicio).TotalMilliseconds;
            var ruta = Plantilla(context);
            TelemetriaSistema.DuracionSolicitud.Record(duracion,
                new KeyValuePair<string, object>("metodo", context.Request.Method),
                new KeyValuePair<string, object>("ruta", ruta),
                new KeyValuePair<string, object>("estado", context.Response.StatusCode));
            if (duracion >= opciones.UmbralSolicitudLentaMs)
            {
                eventos.Registrar(Evento(context, EventosTecnicos.SolicitudLenta, ruta, (int)Math.Min(int.MaxValue, duracion), null));
            }
        }

        if (context.Response.StatusCode == StatusCodes.Status403Forbidden && context.User.UsuarioIdPublico() is not null)
        {
            await AuditarDenegacionAsync(context);
        }
    }

    /// <summary>
    /// Evento técnico de una solicitud, con la identidad tomada del token.
    /// </summary>
    /// <param name="context">Solicitud.</param>
    /// <param name="tipo">Tipo de evento.</param>
    /// <param name="ruta">Plantilla de la ruta.</param>
    /// <param name="duracionMs">Duración, si aplica.</param>
    /// <param name="mensaje">Texto breve sin datos sensibles.</param>
    /// <returns>El evento.</returns>
    public static EventoTecnico Evento(HttpContext context, string tipo, string ruta, int? duracionMs, string mensaje)
    {
        return new EventoTecnico
        {
            Fecha = DateTime.UtcNow,
            Origen = EventosTecnicos.OrigenApi,
            Tipo = tipo,
            Ruta = ruta,
            Metodo = context.Request.Method,
            Codigo = context.Response.StatusCode,
            DuracionMs = duracionMs,
            Mensaje = mensaje,
            Correlacion = context.TraceIdentifier,
            UsuarioIdPublico = context.User.UsuarioIdPublico(),
            EmpresaIdPublico = Guid.TryParse(context.User.FindFirst(Infrastructure.Seguridad.ClaimsSesion.Empresa)?.Value, out var empresa) ? empresa : null
        };
    }

    /// <summary>
    /// Plantilla de la ruta (sin valores), o "sin-ruta" cuando no hubo endpoint.
    /// </summary>
    /// <param name="context">Solicitud.</param>
    /// <returns>La plantilla, acotada a 200 caracteres.</returns>
    public static string Plantilla(HttpContext context)
    {
        var plantilla = (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText ?? "sin-ruta";
        return plantilla.Length > 200 ? plantilla[..200] : plantilla;
    }

    /// <summary>
    /// Audita el acceso denegado en un alcance propio, para no guardar por accidente cambios a medio hacer de la solicitud.
    /// Si la base de datos no responde, queda en el log y la respuesta no cambia.
    /// </summary>
    /// <param name="context">Solicitud denegada.</param>
    /// <returns>Una tarea que termina al registrar.</returns>
    private async Task AuditarDenegacionAsync(HttpContext context)
    {
        try
        {
            var empresaId = context.RequestServices.GetService<IEmpresaActual>()?.EmpresaId;
            using var alcance = alcances.CreateScope();
            await alcance.ServiceProvider.GetRequiredService<IRegistroAuditoria>().RegistrarAsync(new Auditoria
            {
                Accion = AccionesAuditoria.AccesoDenegado,
                Resultado = ResultadosAuditoria.Denegado,
                EmpresaId = empresaId,
                Entidad = "Ruta",
                EntidadId = context.Request.Method + " " + Plantilla(context)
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