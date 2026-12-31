using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Application.Subscriptions;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.WebAPI.Security;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>Administra los destinos bancarios de la plataforma.</summary>
[Authorize]
[Route("api/platform/transfer-destinations")]
public sealed class PlatformTransferDestinationsController(ITransferDestinationService destinations) : ApiController
{
    /// <summary>Lista destinos activos e históricos.</summary>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Destinos registrados.</returns>
    [HttpGet]
    [RequiresPlatformPermission(PlatformPermissions.PaymentsConfigure)]
    [ProducesResponseType<ApiResponse<IReadOnlyList<TransferDestinationDetail>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var operationResponse = await destinations.ListAsync(CurrentUser, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Crea un destino bancario; no confirma pagos.</summary>
    /// <param name="request">Datos del destino.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Destino creado.</returns>
    [HttpPost]
    [RequiresPlatformPermission(PlatformPermissions.PaymentsConfigure)]
    [ProducesResponseType<ApiResponse<TransferDestinationDetail>>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(TransferDestinationRequest request, CancellationToken cancellationToken)
    {
        var operationResponse = await destinations.CreateAsync(CurrentUser, request, cancellationToken);

        if (operationResponse.Status)
        {
            return StatusCode(StatusCodes.Status201Created, operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Desactiva un destino sin borrar el historial.</summary>
    /// <param name="destinationId">Identificador público del destino.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Resultado de la desactivación.</returns>
    [HttpPost("{destinationId:guid}/deactivate")]
    [RequiresPlatformPermission(PlatformPermissions.PaymentsConfigure)]
    [ProducesResponseType<ApiResponse<bool>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Deactivate(Guid destinationId, CancellationToken cancellationToken)
    {
        var operationResponse = await destinations.DeactivateAsync(CurrentUser, destinationId, cancellationToken);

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