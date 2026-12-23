using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Domain.Trazabilidad;
using InvoiceSystemPE.WebAPI.Respuestas;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Application.Trazabilidad;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.WebAPI.Seguridad;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics.CodeAnalysis;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>
/// Actividad de la empresa activa para sus administradores. Siempre se limita a la empresa del token (aunque se envíe
/// otra) y no muestra la IP de las personas. Pide confirmar la identidad y la consulta queda auditada.
/// </summary>
[Authorize]
[Route("api/seguridad/auditoria")]
[RequierePermiso(Permisos.SeguridadAdministrar)]
public sealed class AuditoriaEmpresaController(IConsultaAuditoriaService consulta) : ApiController
{
    /// <summary>Lista la actividad de la empresa activa, de la más reciente a la más antigua.</summary>
    /// <param name="usuarioId">Usuario que actuó (opcional).</param>
    /// <param name="accion">Inicio del código de acción, por ejemplo <c>comprobante.</c> (opcional).</param>
    /// <param name="resultado">exito, denegado o fallido (opcional).</param>
    /// <param name="desde">Desde (UTC); por defecto, hace 7 días.</param>
    /// <param name="hasta">Hasta (UTC); por defecto, ahora. Máximo 93 días de rango.</param>
    /// <param name="numeroPagina">Página, desde 1.</param>
    /// <param name="tamano">Registros por página, entre 1 y 100.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Una página de registros; <c>haySiguiente</c> indica si hay más.</returns>
    [HttpGet]
    [RequiereReautenticacion]
    [SuppressMessage("SonarAnalyzer.CSharp", "S107", Justification = "Constructor receives cohesive authentication dependencies through dependency injection.")]
    [ProducesResponseType<ApiResponse<PaginaConsulta<RegistroAuditoriaConsulta>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Listar([FromQuery] Guid? usuarioId, [FromQuery] string accion, [FromQuery] string resultado, [FromQuery] DateTime? desde, [FromQuery] DateTime? hasta, [FromQuery] int numeroPagina = 1, [FromQuery] int tamano = 50, CancellationToken cancellationToken = default)
    {
        Response.Headers.CacheControl = "no-store";
        var filtros = new ConsultaAuditoria(null, null, usuarioId, accion, resultado, desde, hasta, null, numeroPagina, tamano);
        var operationResponse = await consulta.ListarEmpresaAsync(EmpresaActual, filtros, cancellationToken);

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