using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Middleware
{
    /// <summary>
    /// Captura cualquier excepción no controlada, la registra en el log y responde
    /// con un ProblemDetails (RFC 9457) sin exponer detalles internos al cliente.
    /// </summary>
    public class ExceptionMiddleware
    {

        /// <summary>
        /// Almacena el estado asociado a _next.
        /// </summary>
        private readonly RequestDelegate _next;

        /// <summary>
        /// Almacena el estado asociado a _logger.
        /// </summary>
        private readonly ILogger<ExceptionMiddleware> _logger;

        public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        /// <param name="context">Valor de entrada 'context'.</param>
        /// <returns>El resultado de la operación.</returns>
        public async Task Invoke(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Excepción no controlada en {Method} {Path}", context.Request.Method, context.Request.Path);

                if (context.Response.HasStarted)
                {
                    throw;
                }

                var problem = new ProblemDetails
                {
                    Status = StatusCodes.Status500InternalServerError,
                    Title = "Ocurrió un error inesperado.",
                    Detail = "Intenta nuevamente. Si el problema continúa, comunícate con soporte indicando el código de seguimiento.",
                    Instance = context.Request.Path
                };
                problem.Extensions["traceId"] = context.TraceIdentifier;

                context.Response.Clear();
                context.Response.StatusCode = StatusCodes.Status500InternalServerError;
                await context.Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json");
            }
        }
    }
}