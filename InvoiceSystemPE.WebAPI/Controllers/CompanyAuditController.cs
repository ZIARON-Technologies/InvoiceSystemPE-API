using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Application.Traceability;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.Domain.Traceability;
using InvoiceSystemPE.WebAPI.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics.CodeAnalysis;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>
/// Actividad de la empresa activa para sus administradores. Siempre se limita a la empresa del token (aunque se envíe
/// otra) y no muestra la IP de las personas. Pide confirmar la identidad y la consulta queda auditada.
/// </summary>
[Authorize]
[Route("api/security/audit")]
[RequiresPermission(Permissions.ViewAudit)]
public sealed class CompanyAuditController(IAuditQueryService query) : ApiController
{
    /// <summary>Lista la actividad de la empresa activa, de la más reciente a la más antigua.</summary>
    /// <param name="userId">Usuario que actuó (opcional).</param>
    /// <param name="action">Inicio del código de acción, por ejemplo <c>comprobante.</c> (opcional).</param>
    /// <param name="result">exito, denegado o fallido (opcional).</param>
    /// <param name="from">Desde (UTC); por defecto, hace 7 días.</param>
    /// <param name="until">Hasta (UTC); por defecto, ahora. Máximo 93 días de rango.</param>
    /// <param name="pageNumber">Página, desde 1.</param>
    /// <param name="size">Registros por página, entre 1 y 100.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Una página de registros; <c>haySiguiente</c> indica si hay más.</returns>
    [HttpGet]
    [RequiresReauthentication]
    [SuppressMessage("SonarAnalyzer.CSharp", "S107", Justification = "Constructor receives cohesive authentication dependencies through dependency injection.")]
    [ProducesResponseType<ApiResponse<PageQuery<AuditLogEntry>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List([FromQuery] Guid? userId, [FromQuery] string action, [FromQuery] string result, [FromQuery] DateTime? from, [FromQuery] DateTime? until, [FromQuery] int pageNumber = 1, [FromQuery] int size = 50, CancellationToken cancellationToken = default)
    {
        Response.Headers.CacheControl = "no-store";
        var filters = new AuditQuery(null, null, userId, action, result, from, until, null, pageNumber, size);
        var operationResponse = await query.ListCompanyAsync(CurrentCompany, filters, cancellationToken);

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