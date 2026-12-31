using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Observability;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.WebAPI.Middleware;

/// <summary>
/// Captura cualquier excepción no controlada, la registra en el log y responde
/// sin exponer detalles internos al cliente; conserva el estado 413 de solicitudes excesivas.
/// </summary>
/// <param name="next">Siguiente middleware del pipeline.</param>
/// <param name="logger">Registro de la excepción.</param>
/// <param name="events">Cola de eventos técnicos (sin bloquear la respuesta).</param>
public class ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger, ITechnicalEventLog events)
{
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="context">Valor de entrada 'context'.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task Invoke(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // El cliente canceló o cerró la conexión; no se convierte en un fallo interno.
        }
        catch (BadHttpRequestException ex) when (ex.StatusCode == StatusCodes.Status413PayloadTooLarge)
        {
            if (context.Response.HasStarted)
            {
                throw;
            }

            context.Response.Clear();
            context.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
            await context.Response.WriteAsJsonAsync(new ApiResponse<object>(false, null, AppResponseMessages.Error.RequestTooLarge, AppResponseCodes.PayloadTooLarge, messageCode: AppResponseCodes.Messages.Error.RequestTooLarge), context.RequestAborted);
        }
        catch (Exception ex)
        {
            // La excepción puede contener tokens o datos del proveedor; se registra solo su tipo y el identificador de seguimiento.
#pragma warning disable S6667
            logger.LogError(AppResponseMessages.TechnicalLogs.Message037, ex.GetType().Name, context.Request.Method, context.TraceIdentifier);
#pragma warning restore S6667
            var type = ex is TimeoutException or OperationCanceledException ? TechnicalEvents.ExhaustedTime : TechnicalEvents.ControlledNotError;
            var eventItem = RequestTraceabilityMiddleware.Event(context, type, RequestTraceabilityMiddleware.Template(context), null, ex.GetType().Name);
            eventItem.Code = StatusCodes.Status500InternalServerError;
            events.Register(eventItem);

            if (context.Response.HasStarted)
            {
                throw;
            }

            context.Response.Clear();
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            await context.Response.WriteAsJsonAsync(new ApiResponse<object>(false, null, AppResponseMessages.Error.UnexpectedError, AppResponseCodes.InternalError, new { traceId = context.TraceIdentifier }, messageCode: AppResponseCodes.Messages.Error.UnexpectedError), context.RequestAborted);
        }
    }
}