using InvoiceSystemPE.Common;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Respuestas;

/// <summary>Unifica los errores de lectura y conversión del modelo HTTP.</summary>
public static class ModelValidationResponseFactory
{
    /// <summary>Construye el detalle de campos sin exponer el contenido recibido.</summary>
    /// <param name="context">Contexto de la acción con los errores de vinculación.</param>
    /// <returns>Respuesta de validación con mensajes y códigos centralizados.</returns>
    public static IActionResult Create(ActionContext context)
    {
        var errores = context.ModelState
            .Where(campo => campo.Value?.Errors.Count > 0)
            .ToDictionary(campo => campo.Key, campo => campo.Value.Errors.Select(_ => AppResponseMessages.Error.InvalidFieldValue).ToArray());
        var codigos = errores.ToDictionary(campo => campo.Key, campo => campo.Value.Select(_ => AppResponseCodes.Messages.Error.InvalidFieldValue).ToArray());
        var detalle = new ValidationProblemDetails(errores) { Title = AppResponseMessages.Error.InvalidData };
        detalle.Extensions["messageCode"] = AppResponseCodes.Messages.Error.InvalidData;
        detalle.Extensions["messageCodes"] = codigos;

        return new BadRequestObjectResult(detalle);
    }
}