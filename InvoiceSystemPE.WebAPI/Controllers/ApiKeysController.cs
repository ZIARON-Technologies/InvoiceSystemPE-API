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
    public async Task<IActionResult> Listar(CancellationToken cancellationToken)
    {
        return Responder(await apiKeys.ListarAsync(EmpresaActual, cancellationToken), Ok);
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
    public async Task<IActionResult> Crear(SolicitudApiKey solicitud, CancellationToken cancellationToken)
    {
        return Responder(await apiKeys.CrearAsync(EmpresaActual, UsuarioActual, solicitud, cancellationToken), r => StatusCode(StatusCodes.Status201Created, r));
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
    public async Task<IActionResult> Revocar(Guid idPublico, CancellationToken cancellationToken)
    {
        return Responder(await apiKeys.RevocarAsync(EmpresaActual, UsuarioActual, idPublico, cancellationToken), Ok);
    }
}