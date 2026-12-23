using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.WebAPI.Respuestas;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Application.Integraciones;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.WebAPI.Seguridad;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>
/// API keys de integración de la empresa activa. La clave completa solo se entrega al crearla.
/// </summary>
[Authorize]
[Route("api/configuracion/api-keys")]
public sealed class ApiKeysController(IApiKeysService apiKeys) : ApiController
{
    /// <summary>
    /// Lista las API keys sin exponer sus secretos.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet]
    [RequierePermiso(Permisos.EmpresaEditar)]
    [ProducesResponseType<ApiResponse<IReadOnlyList<ApiKeyDetalle>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Listar(CancellationToken cancellationToken)
    {
        var response = await apiKeys.ListarAsync(EmpresaActual, cancellationToken);

        if (response.Status)
        {
            return StatusCode(StatusCodes.Status200OK, response);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
    }

    /// <summary>
    /// Crea una API key para esta empresa; guarda el secreto porque no podrá volver a consultarse.
    /// </summary>
    /// <param name="solicitud">Datos solicitados para la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpPost]
    [RequiereReautenticacion]
    [RequierePermiso(Permisos.EmpresaEditar)]
    [ProducesResponseType<ApiResponse<ApiKeyCreada>>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Crear(SolicitudApiKey solicitud, CancellationToken cancellationToken)
    {
        var response = await apiKeys.CrearAsync(EmpresaActual, UsuarioActual, solicitud, cancellationToken);

        if (response.Status)
        {
            return StatusCode(StatusCodes.Status201Created, response);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
    }

    /// <summary>
    /// Revoca una API key de forma irreversible.
    /// </summary>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpPost("{idPublico:guid}/revocar")]
    [RequiereReautenticacion]
    [RequierePermiso(Permisos.EmpresaEditar)]
    [ProducesResponseType<ApiResponse<ApiKeyDetalle>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Revocar(Guid idPublico, CancellationToken cancellationToken)
    {
        var response = await apiKeys.RevocarAsync(EmpresaActual, UsuarioActual, idPublico, cancellationToken);

        if (response.Status)
        {
            return StatusCode(StatusCodes.Status200OK, response);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
    }
}