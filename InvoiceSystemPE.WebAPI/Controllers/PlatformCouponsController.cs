using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Application.Subscriptions;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.WebAPI.Security;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>Configuración de reglas promocionales de la plataforma.</summary>
[Authorize]
[Route("api/platform/coupons")]
public sealed class PlatformCouponsController(ICouponService coupons) : ApiController
{
    /// <summary>Lista cupones configurados; no indica redenciones.</summary>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Reglas promocionales de la plataforma.</returns>
    [HttpGet]
    [RequiresPlatformPermission(PlatformPermissions.PaymentsQuery)]
    [ProducesResponseType<ApiResponse<IReadOnlyList<PromoCouponDetail>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        var response = await coupons.ListAsync(cancellationToken);

        if (response.Status)
        {
            return Ok(response);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
    }

    /// <summary>Crea un cupón sin aplicarlo ni modificar suscripciones.</summary>
    /// <param name="request">Condiciones y destinatarios opcionales.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Regla promocional registrada.</returns>
    [HttpPost]
    [RequiresPlatformPermission(PlatformPermissions.PaymentsConfigure)]
    [ProducesResponseType<ApiResponse<PromoCouponDetail>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Create(PromoCouponRequest request, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        var operationResponse = await coupons.CreateAsync(CurrentUser, request, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Desactiva un cupón conservando su historial.</summary>
    /// <param name="publicId">Identificador del cupón.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Resultado de la desactivación.</returns>
    [HttpPost("{publicId:guid}/deactivate")]
    [RequiresPlatformPermission(PlatformPermissions.PaymentsConfigure)]
    [ProducesResponseType<ApiResponse<bool>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Deactivate(Guid publicId, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        var operationResponse = await coupons.DeactivateAsync(CurrentUser, publicId, cancellationToken);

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