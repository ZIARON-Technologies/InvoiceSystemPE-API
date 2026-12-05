using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.WebAPI.Respuestas;

using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace InvoiceSystemPE.WebAPI.Seguridad;

/// <summary>Limita el cuerpo completo antes de que MVC lea el formulario de un voucher.</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class LimiteSolicitudVoucherAttribute : Attribute, IAsyncResourceFilter
{
    /// <inheritdoc />
    public async Task OnResourceExecutionAsync(ResourceExecutingContext context, ResourceExecutionDelegate next)
    {
        var opciones = context.HttpContext.RequestServices.GetRequiredService<OpcionesTransferencia>();
        var limite = opciones.MaxBytesSolicitudVoucher;
        if (!opciones.Habilitado || opciones.MaxBytesVoucher <= 0 || limite <= opciones.MaxBytesVoucher)
        {
            context.Result = new ObjectResult(new ApiResponse<object>(false, null, "La recepción de transferencias no está disponible o su límite no está configurado.", "409")) { StatusCode = StatusCodes.Status409Conflict };
            return;
        }

        var solicitud = context.HttpContext.Request;
        if (solicitud.ContentLength > limite)
        {
            context.Result = new ObjectResult(new ApiResponse<object>(false, null, "El formulario supera el tamaño permitido.", "413")) { StatusCode = StatusCodes.Status413PayloadTooLarge };
            return;
        }

        var caracteristica = context.HttpContext.Features.Get<IHttpMaxRequestBodySizeFeature>();
        if (caracteristica is { IsReadOnly: false })
        {
            caracteristica.MaxRequestBodySize = limite;
        }
        else if (caracteristica?.MaxRequestBodySize is not long existente || existente > limite)
        {
            // Sin un límite verificable del servidor, no se procesa un cuerpo potencialmente ilimitado.
            context.Result = new ObjectResult(new ApiResponse<object>(false, null, "No se pudo verificar el límite de carga. Inténtalo más tarde.", "503")) { StatusCode = StatusCodes.Status503ServiceUnavailable };
            return;
        }

        await next();
    }
}