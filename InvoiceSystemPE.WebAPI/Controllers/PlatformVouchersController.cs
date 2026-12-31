using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Application.Subscriptions;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.WebAPI.Security;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>Consulta administrativa de vouchers de transferencia de la plataforma.</summary>
[Authorize]
[Route("api/platform/vouchers")]
[RequiresPlatformPermission(PlatformPermissions.PaymentsQuery)]
public sealed class PlatformVouchersController(IVoucherReviewService review) : ApiController
{
    /// <summary>Lista las transferencias pendientes de revisión.</summary>
    /// <param name="pageNumber">Número de página, desde uno.</param>
    /// <param name="size">Cantidad de resultados por página, entre uno y cien.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Datos mínimos para identificar las órdenes pendientes.</returns>
    [HttpGet]
    [ProducesResponseType<ApiResponse<Page<VoucherReview>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List([FromQuery] int pageNumber = 1, [FromQuery] int size = 20, CancellationToken cancellationToken = default)
    {
        Response.Headers.CacheControl = "no-store";
        var operationResponse = await review.ListAsync(CurrentUser, pageNumber, size, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Consulta el historial de transferencias aprobadas o rechazadas.</summary>
    /// <param name="accountId">Cuenta opcional para filtrar la consulta.</param>
    /// <param name="approved">Resultado opcional de la revisión.</param>
    /// <param name="pageNumber">Número de página, desde uno.</param>
    /// <param name="size">Cantidad por página, entre uno y cien.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Decisiones sin datos bancarios ni ruta del archivo.</returns>
    [HttpGet("resolved")]
    [ProducesResponseType<ApiResponse<Page<ResolvedVoucherDetail>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListResolved([FromQuery] Guid? accountId, [FromQuery] bool? approved, [FromQuery] int pageNumber = 1, [FromQuery] int size = 20, CancellationToken cancellationToken = default)
    {
        Response.Headers.CacheControl = "no-store";
        var operationResponse = await review.ListResolvedAsync(CurrentUser, accountId, approved, pageNumber, size, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Descarga una evidencia pendiente tras verificar su huella; la acción queda auditada.</summary>
    /// <param name="publicId">Identificador público del voucher.</param>
    /// <param name="cancellationToken">Cancela la descarga.</param>
    /// <returns>Archivo privado como descarga adjunta.</returns>
    [HttpGet("{publicId:guid}/file")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Download(Guid publicId, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        Response.Headers.XContentTypeOptions = "nosniff";
        var operationResponse = await review.DownloadAsync(CurrentUser, publicId, cancellationToken);

        if (operationResponse.Status)
        {
            return File(operationResponse.Value.Content, operationResponse.Value.ContentType, operationResponse.Value.Name);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Aprueba o rechaza un voucher; la aprobación exige confirmar el abono bancario.</summary>
    /// <param name="publicId">Identificador público del voucher.</param>
    /// <param name="request">Decisión, motivo y datos verificados del abono cuando se aprueba.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Resultado de la decisión; una aprobación aplica el primer período pagado en la misma transacción.</returns>
    [HttpPost("{publicId:guid}/resolve")]
    [RequiresPlatformPermission(PlatformPermissions.PaymentsResolve)]
    [ProducesResponseType<ApiResponse<bool>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Resolve(Guid publicId, VoucherResolutionRequest request, CancellationToken cancellationToken)
    {
        var operationResponse = await review.ResolveAsync(CurrentUser, publicId, request, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }
}