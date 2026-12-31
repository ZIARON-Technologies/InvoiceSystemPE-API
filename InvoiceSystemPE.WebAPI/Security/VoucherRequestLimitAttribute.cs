using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;

using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.WebAPI.Security;

/// <summary>Limita el cuerpo completo antes de que MVC lea el formulario de un voucher.</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class VoucherRequestLimitAttribute : Attribute, IAsyncResourceFilter
{
    /// <summary>
    /// Rechaza la solicitud si el comprobante supera el tamaño permitido; si no, continúa.
    /// </summary>
    /// <param name="context">Contexto del recurso.</param>
    /// <param name="next">Siguiente paso del pipeline.</param>
    /// <returns>Una tarea que termina al procesar la solicitud.</returns>
    public async Task OnResourceExecutionAsync(ResourceExecutingContext context, ResourceExecutionDelegate next)
    {
        var options = context.HttpContext.RequestServices.GetRequiredService<TransferOptions>();
        var limit = options.MaxVoucherRequestBytes;
        if (!options.Enabled || options.MaxBytesVoucher <= 0 || limit <= options.MaxBytesVoucher)
        {
            context.Result = new ObjectResult(new ApiResponse<object>(false, null, AppResponseMessages.Error.TransferUnavailable, AppResponseCodes.Conflict, messageCode: AppResponseCodes.Messages.Error.TransferUnavailable)) { StatusCode = StatusCodes.Status409Conflict };
            return;
        }

        var request = context.HttpContext.Request;
        if (request.ContentLength > limit)
        {
            context.Result = new ObjectResult(new ApiResponse<object>(false, null, AppResponseMessages.Error.FormTooLarge, AppResponseCodes.PayloadTooLarge, messageCode: AppResponseCodes.Messages.Error.FormTooLarge)) { StatusCode = StatusCodes.Status413PayloadTooLarge };
            return;
        }

        var feature = context.HttpContext.Features.Get<IHttpMaxRequestBodySizeFeature>();
        if (feature is { IsReadOnly: false })
        {
            feature.MaxRequestBodySize = limit;
        }
        else if (feature?.MaxRequestBodySize is not long existing || existing > limit)
        {
            // Sin un límite verificable del servidor, no se procesa un cuerpo potencialmente ilimitado.
            context.Result = new ObjectResult(new ApiResponse<object>(false, null, AppResponseMessages.Error.UploadLimitUnavailable, AppResponseCodes.ServiceUnavailable, messageCode: AppResponseCodes.Messages.Error.UploadLimitUnavailable)) { StatusCode = StatusCodes.Status503ServiceUnavailable };
            return;
        }

        await next();
    }
}