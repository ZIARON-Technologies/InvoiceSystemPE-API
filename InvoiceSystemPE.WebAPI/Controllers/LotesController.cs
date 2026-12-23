using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.WebAPI.Respuestas;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Application.Lotes;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.WebAPI.Seguridad;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>
/// Consulta los resúmenes diarios y comunicaciones de baja de la empresa activa.
/// </summary>
[Authorize]
[Route("api/lotes")]
public sealed class LotesController(ILotesSunatService lotes) : ApiController
{
    /// <summary>
    /// Lista los lotes RA y RC de la empresa activa con su ticket y resultado SUNAT.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet]
    [RequierePermiso(Permisos.ComprobantesAnular)]
    [ProducesResponseType<ApiResponse<IReadOnlyList<LoteSunatResumen>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Listar(CancellationToken cancellationToken)
    {
        var response = await lotes.ListarAsync(cancellationToken);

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
    /// <param name="identificador">Valor de entrada 'identificador'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet("{identificador}")]
    [RequierePermiso(Permisos.ComprobantesAnular)]
    [ProducesResponseType<ApiResponse<LoteSunatDetalle>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Obtener(string identificador, CancellationToken cancellationToken)
    {
        var operationResponse = await lotes.ObtenerAsync(identificador, cancellationToken);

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