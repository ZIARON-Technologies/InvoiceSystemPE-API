using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace InvoiceSystemPE.WebAPI.Respuestas;

/// <summary>
/// Envuelve globalmente las respuestas JSON MVC y conserva intactas las descargas y respuestas 204.
/// </summary>
public sealed class FiltroRespuestaApi : IAlwaysRunResultFilter
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="context">Valor de entrada 'context'.</param>
    public void OnResultExecuting(ResultExecutingContext context)
    {
        if (context.Result is not ObjectResult resultado || resultado.Value is ApiResponse<object>)
        {
            return;
        }

        var problema = resultado.Value as ProblemDetails;
        var estado = resultado.StatusCode ?? problema?.Status ?? StatusCodes.Status200OK;
        var correcto = estado is >= StatusCodes.Status200OK and < StatusCodes.Status300MultipleChoices;
        var mensaje = correcto
            ? MensajeExito(context.HttpContext.Request.Method, context.HttpContext.Request.Path)
            : problema?.Title ?? "No se pudo completar la operación.";
        var codigo = correcto ? null : CodigoError(problema, estado);
        object metadata = problema is ValidationProblemDetails validacion ? validacion.Errors : null;
        if (metadata is null && problema?.Extensions.Count > 0)
        {
            var extensiones = problema.Extensions.Where(x => x.Key != "codigo").ToDictionary(x => x.Key, x => x.Value);
            metadata = extensiones.Count > 0 ? extensiones : null;
        }
        context.Result = new ObjectResult(new ApiResponse<object>(correcto, correcto ? resultado.Value : null, mensaje, codigo, metadata)) { StatusCode = estado };
    }

    /// <summary>
    /// Código del error para el cliente: el que trae el ProblemDetails (por ejemplo, <c>empresa-cambiada</c>) o, si no
    /// lo trae, el código HTTP.
    /// </summary>
    /// <param name="problema">Detalle del error (puede ser null).</param>
    /// <param name="estado">Código HTTP de la respuesta.</param>
    /// <returns>El código del error.</returns>
    private static string CodigoError(ProblemDetails problema, int estado)
    {
        if (problema?.Extensions.TryGetValue("codigo", out var valor) == true)
        {
            return valor?.ToString();
        }

        return estado.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="context">Valor de entrada 'context'.</param>
    public void OnResultExecuted(ResultExecutedContext context)
    {
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="metodo">Valor de entrada 'metodo'.</param>
    /// <param name="ruta">Valor de entrada 'ruta'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static string MensajeExito(string metodo, PathString ruta)
    {
        var path = ruta.Value ?? string.Empty;
        if (path.Contains("iniciar-sesion", StringComparison.Ordinal))
        {
            return "Inicio de sesión correcto.";
        }

        if (path.Contains("registro", StringComparison.Ordinal))
        {
            return "Cuenta registrada correctamente.";
        }

        if (path.Contains("renovar", StringComparison.Ordinal))
        {
            return "Sesión renovada correctamente.";
        }

        if (path.Contains("reenviar", StringComparison.Ordinal))
        {
            return "Comprobante enviado a SUNAT correctamente.";
        }

        if (path.Contains("anular", StringComparison.Ordinal))
        {
            return "Solicitud de anulación registrada correctamente.";
        }

        return metodo switch
        {
            "GET" => "Consulta realizada correctamente.",
            "POST" => "Registro creado correctamente.",
            "PUT" or "PATCH" => "Registro actualizado correctamente.",
            "DELETE" => "Registro eliminado correctamente.",
            _ => "Operación realizada correctamente."
        };
    }
}