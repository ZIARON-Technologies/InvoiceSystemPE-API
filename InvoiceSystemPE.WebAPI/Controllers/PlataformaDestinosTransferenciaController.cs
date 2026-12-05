using InvoiceSystemPE.Application.Suscripciones;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.WebAPI.Seguridad;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>Administra los destinos bancarios de la plataforma.</summary>
[Authorize]
[Route("api/plataforma/destinos-transferencia")]
public sealed class PlataformaDestinosTransferenciaController(DestinosTransferenciaService destinos) : ApiController
{
    /// <summary>Lista destinos activos e históricos.</summary>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Destinos registrados.</returns>
    [HttpGet]
    [RequierePermisoPlataforma(PermisosPlataforma.PagosConfigurar)]
    public async Task<IActionResult> Listar(CancellationToken cancellationToken)
    {
        return Responder(await destinos.ListarAsync(UsuarioActual, cancellationToken), Ok);
    }

    /// <summary>Crea un destino bancario; no confirma pagos.</summary>
    /// <param name="solicitud">Datos del destino.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Destino creado.</returns>
    [HttpPost]
    [RequierePermisoPlataforma(PermisosPlataforma.PagosConfigurar)]
    public async Task<IActionResult> Crear(SolicitudDestinoTransferencia solicitud, CancellationToken cancellationToken)
    {
        return Responder(await destinos.CrearAsync(UsuarioActual, solicitud, cancellationToken), resultado => StatusCode(StatusCodes.Status201Created, resultado));
    }

    /// <summary>Desactiva un destino sin borrar el historial.</summary>
    /// <param name="destinoId">Identificador público del destino.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Resultado de la desactivación.</returns>
    [HttpPost("{destinoId:guid}/desactivar")]
    [RequierePermisoPlataforma(PermisosPlataforma.PagosConfigurar)]
    public async Task<IActionResult> Desactivar(Guid destinoId, CancellationToken cancellationToken)
    {
        return Responder(await destinos.DesactivarAsync(UsuarioActual, destinoId, cancellationToken), resultado => Ok(resultado));
    }
}