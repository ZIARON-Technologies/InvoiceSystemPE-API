using InvoiceSystemPE.Application.Suscripciones;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.WebAPI.Seguridad;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>Catálogo de entidades financieras utilizadas en revisión de transferencias.</summary>
[Authorize]
[Route("api/plataforma/entidades-financieras")]
public sealed class PlataformaEntidadesFinancierasController(IEntidadesFinancierasService entidades) : ApiController
{
    /// <summary>Lista las entidades registradas para los operadores de pagos.</summary>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Entidades y estado de disponibilidad.</returns>
    [HttpGet]
    [RequierePermisoPlataforma(PermisosPlataforma.PagosConsultar)]
    public async Task<IActionResult> Listar(CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        return Ok(await entidades.ListarAsync(cancellationToken));
    }

    /// <summary>Registra una entidad con código estable y audita la acción.</summary>
    /// <param name="solicitud">Código y nombre de la entidad.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Entidad registrada.</returns>
    [HttpPost]
    [RequierePermisoPlataforma(PermisosPlataforma.PagosConfigurar)]
    public async Task<IActionResult> Crear(SolicitudEntidadFinanciera solicitud, CancellationToken cancellationToken)
    {
        return Responder(await entidades.CrearAsync(UsuarioActual, solicitud, cancellationToken), Ok);
    }

    /// <summary>Actualiza el nombre y disponibilidad sin cambiar el código histórico.</summary>
    /// <param name="idPublico">Identificador de la entidad.</param>
    /// <param name="solicitud">Nombre y estado nuevos.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Resultado de la actualización.</returns>
    [HttpPut("{idPublico:guid}")]
    [RequierePermisoPlataforma(PermisosPlataforma.PagosConfigurar)]
    public async Task<IActionResult> Actualizar(Guid idPublico, ActualizacionEntidadFinanciera solicitud, CancellationToken cancellationToken)
    {
        return Responder(await entidades.ActualizarAsync(UsuarioActual, idPublico, solicitud, cancellationToken), resultado => Ok(resultado));
    }
}