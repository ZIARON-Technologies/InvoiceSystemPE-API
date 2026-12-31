using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Application.Subscriptions;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.WebAPI.Security;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>Consulta administrativa de solicitudes comerciales.</summary>
[Authorize]
[Route("api/platform/custom-plans/requests")]
public sealed class PlatformCustomPlanRequestsController(IPlatformCustomPlanRequestService requests, ICustomProposalService proposals) : ApiController
{
    /// <summary>Cierra una solicitud sin propuestas aceptadas, conservando un motivo visible para su titular.</summary>
    /// <param name="requestId">Identificador público de la solicitud.</param>
    /// <param name="input">Motivo del cierre.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Resultado del cierre.</returns>
    [HttpPost("{requestId:guid}/close")]
    [RequiresPlatformPermission(PlatformPermissions.PaymentsConfigure)]
    [RequiresReauthentication]
    [ProducesResponseType<ApiResponse<bool>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Close(Guid requestId, CustomPlanClosingRequest input, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        var operationResponse = await requests.CloseAsync(CurrentUser, requestId, input?.Reason, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Publica una versión inmutable de la propuesta de una solicitud.</summary>
    /// <param name="requestId">Identificador público de la solicitud.</param>
    /// <param name="input">Condiciones y vencimiento de la propuesta.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Propuesta publicada sin contratación ni cobro.</returns>
    [HttpPost("{requestId:guid}/proposal")]
    [RequiresPlatformPermission(PlatformPermissions.PaymentsConfigure)]
    [RequiresReauthentication]
    [ProducesResponseType<ApiResponse<CustomProposalDetail>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Propose(Guid requestId, CustomProposalInput input, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        var operationResponse = await proposals.ProposeAsync(CurrentUser, requestId, input, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Lista solicitudes de cuentas para operadores autorizados de plataforma.</summary>
    /// <param name="beforeOf">Cursor anterior; cero para la primera página.</param>
    /// <param name="limit">Máximo de resultados entre 1 y 100.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Solicitudes comerciales e identificadores públicos de cuenta.</returns>
    [HttpGet]
    [RequiresPlatformPermission(PlatformPermissions.PaymentsQuery)]
    [ProducesResponseType<ApiResponse<IReadOnlyList<PlatformCustomPlanRequest>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List(long beforeOf = 0, int limit = 20, CancellationToken cancellationToken = default)
    {
        Response.Headers.CacheControl = "no-store";
        var operationResponse = await requests.ListAsync(CurrentUser, beforeOf, limit, cancellationToken);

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