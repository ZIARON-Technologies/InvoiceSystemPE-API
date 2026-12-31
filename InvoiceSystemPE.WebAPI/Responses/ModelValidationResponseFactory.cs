using InvoiceSystemPE.Common;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Responses;

/// <summary>Unifica los errores de lectura y conversión del modelo HTTP.</summary>
public static class ModelValidationResponseFactory
{
    /// <summary>Construye el detalle de campos sin exponer el contenido recibido.</summary>
    /// <param name="context">Contexto de la acción con los errores de vinculación.</param>
    /// <returns>Respuesta de validación con mensajes y códigos centralizados.</returns>
    public static IActionResult Create(ActionContext context)
    {
        var errors = context.ModelState
            .Where(field => field.Value?.Errors.Count > 0)
            .ToDictionary(field => field.Key, field => field.Value.Errors.Select(_ => AppResponseMessages.Error.InvalidFieldValue).ToArray());
        var codes = errors.ToDictionary(field => field.Key, field => field.Value.Select(_ => AppResponseCodes.Messages.Error.InvalidFieldValue).ToArray());
        var detail = new ValidationProblemDetails(errors) { Title = AppResponseMessages.Error.InvalidData };
        detail.Extensions["messageCode"] = AppResponseCodes.Messages.Error.InvalidData;
        detail.Extensions["messageCodes"] = codes;

        return new BadRequestObjectResult(detail);
    }
}