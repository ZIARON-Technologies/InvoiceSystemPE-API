using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace InvoiceSystemPE.WebAPI.Respuestas;

/// <summary>
/// Envuelve globalmente las respuestas JSON MVC y conserva intactas las descargas y respuestas 204.
/// </summary>
public sealed class ApiResponseFilter : IAlwaysRunResultFilter
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="context">Valor de entrada 'context'.</param>
#pragma warning disable S3776
    public void OnResultExecuting(ResultExecutingContext context)
#pragma warning restore S3776
    {
        if (context.ActionDescriptor.EndpointMetadata?.OfType<SkipStatusCodePagesAttribute>().Any() == true)
        {
            return;
        }

        if (context.Result is StatusCodeResult { StatusCode: >= 200 and < 300 and not 204 and not 205 } emptyResult)
        {
            context.Result = new ObjectResult(null) { StatusCode = emptyResult.StatusCode };
        }

        if (context.Result is not ObjectResult result || result.Value is IApiResponse)
        {
            return;
        }

        var problem = result.Value as ProblemDetails;
        var statusCode = result.StatusCode ?? problem?.Status ?? StatusCodes.Status200OK;
        var isSuccess = statusCode is >= StatusCodes.Status200OK and < StatusCodes.Status300MultipleChoices;
        var message = isSuccess ? GetSuccessMessage(context.HttpContext.Request.Method) : problem?.Title ?? AppResponseMessages.Error.Operation;
        var errorCode = isSuccess ? null : GetErrorCode(problem, statusCode);
        var messageCode = problem?.Extensions.TryGetValue("messageCode", out var code) == true ? code?.ToString() : null;
        object metadata = problem is ValidationProblemDetails validation ? validation.Errors : null;
        Dictionary<string, string[]> messageCodes = problem is ValidationProblemDetails details
            ? details.Errors
                .Select(entry => new { entry.Key, Codes = entry.Value.Select(AppResponseCodes.FindMessageCode).Where(value => value is not null).ToArray() })
                .Where(entry => entry.Codes.Length > 0)
                .ToDictionary(entry => entry.Key, entry => entry.Codes)
            : null;
        if (problem?.Extensions.TryGetValue("messageCodes", out var explicitCodes) == true
            && explicitCodes is IReadOnlyDictionary<string, string[]> providedCodes)
        {
            var combined = messageCodes?.ToDictionary(entry => entry.Key, entry => entry.Value)
                ?? [];
            foreach (var entry in providedCodes)
            {
                combined[entry.Key] = entry.Value;
            }

            messageCodes = combined;
        }
        if (messageCodes?.Count == 0)
        {
            messageCodes = null;
        }
        if (metadata is null && problem?.Extensions.Count > 0)
        {
            var extensions = problem.Extensions.Where(x => x.Key != "codigo" && x.Key != "messageCode" && x.Key != "messageCodes").ToDictionary(x => x.Key, x => x.Value);
            metadata = extensions.Count > 0 ? extensions : null;
        }
        context.Result = new ObjectResult(new ApiResponse<object>(isSuccess, isSuccess ? result.Value : null, message, errorCode, metadata, messageCode, messageCodes)) { StatusCode = statusCode };
    }

    /// <summary>
    /// Código del error para el cliente: el que trae el ProblemDetails (por ejemplo, <c>empresa-cambiada</c>) o, si no
    /// lo trae, el código HTTP.
    /// </summary>
    /// <param name="problem">Detalle del error (puede ser null).</param>
    /// <param name="statusCode">Código HTTP de la respuesta.</param>
    /// <returns>El código del error.</returns>
    private static string GetErrorCode(ProblemDetails problem, int statusCode)
    {
        if (problem?.Extensions.TryGetValue("codigo", out var value) == true)
        {
            return value?.ToString();
        }

        return statusCode.ToString(System.Globalization.CultureInfo.InvariantCulture);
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
    /// <param name="method">Valor de entrada 'method'.</param>
    /// <returns>El mensaje común de la operación.</returns>
    private static string GetSuccessMessage(string method)
    {
        return string.Equals(method, "GET", StringComparison.OrdinalIgnoreCase)
            ? AppResponseMessages.Success.Query
            : AppResponseMessages.Success.Operation;
    }
}