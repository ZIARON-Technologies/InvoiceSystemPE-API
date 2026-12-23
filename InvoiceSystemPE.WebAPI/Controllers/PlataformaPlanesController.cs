using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.WebAPI.Respuestas;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Application.Suscripciones;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.WebAPI.Seguridad;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>Administración del catálogo comercial de la plataforma.</summary>
[Authorize]
[Route("api/plataforma/planes")]
public sealed class PlataformaPlanesController(IPlanesComercialesService planes) : ApiController
{
    /// <summary>Lista planes y sus condiciones actuales para operadores autorizados.</summary>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Planes activos y desactivados con su versión.</returns>
    [HttpGet]
    [RequierePermisoPlataforma(PermisosPlataforma.PagosConsultar)]
    [ProducesResponseType<ApiResponse<IReadOnlyList<PlanComercialDetalle>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Listar(CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        var response = await planes.ListarAsync(cancellationToken);

        if (response.Status)
        {
            return Ok(response);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
    }

    /// <summary>Actualiza el catálogo sin modificar condiciones de períodos ya contratados.</summary>
    /// <param name="codigo">Código estable del plan.</param>
    /// <param name="cambios">Condiciones nuevas y versión previamente observada.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Resultado auditado de la actualización.</returns>
    [HttpPut("{codigo}")]
    [RequierePermisoPlataforma(PermisosPlataforma.PagosConfigurar)]
    [ProducesResponseType<ApiResponse<bool>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Actualizar(string codigo, CambiosPlanComercial cambios, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        var operationResponse = await planes.ActualizarAsync(UsuarioActual, codigo, cambios, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Reemplaza la lista ordenada de beneficios comerciales del plan.</summary>
    /// <param name="codigo">Código estable del plan.</param>
    /// <param name="cambios">Beneficios y versión previamente observada.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Resultado auditado de la actualización.</returns>
    [HttpPut("{codigo}/beneficios")]
    [RequierePermisoPlataforma(PermisosPlataforma.PagosConfigurar)]
    [ProducesResponseType<ApiResponse<bool>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ActualizarBeneficios(string codigo, CambiosBeneficiosPlan cambios, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        var operationResponse = await planes.ActualizarBeneficiosAsync(UsuarioActual, codigo, cambios, cancellationToken);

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