using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Application.Batches;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.WebAPI.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>
/// Consulta los resúmenes diarios y comunicaciones de baja de la empresa activa.
/// </summary>
[Authorize]
[Route("api/batches")]
public sealed class BatchController(ISunatBatchService batches) : ApiController
{
    /// <summary>
    /// Lista los lotes RA y RC de la empresa activa con su ticket y resultado SUNAT.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet]
    [RequiresPermission(Permissions.DocumentsVoid)]
    [ProducesResponseType<ApiResponse<IReadOnlyList<SunatBatchSummary>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var response = await batches.ListAsync(cancellationToken);

        if (response.Status)
        {
            return Ok(response);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
    }

    /// <summary>
    /// Obtiene el detalle y los comprobantes incluidos en un lote RA o RC.
    /// </summary>
    /// <param name="identifier">Valor de entrada 'identifier'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet("{identifier}")]
    [RequiresPermission(Permissions.DocumentsVoid)]
    [ProducesResponseType<ApiResponse<SunatBatchDetail>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(string identifier, CancellationToken cancellationToken)
    {
        var operationResponse = await batches.GetAsync(identifier, cancellationToken);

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