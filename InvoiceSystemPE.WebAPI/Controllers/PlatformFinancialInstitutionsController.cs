using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Application.Subscriptions;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.WebAPI.Security;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>Catálogo de entidades financieras utilizadas en revisión de transferencias.</summary>
[Authorize]
[Route("api/platform/financial-institutions")]
public sealed class PlatformFinancialInstitutionsController(IFinancialInstitutionService entities) : ApiController
{
    /// <summary>Lista las entidades registradas para los operadores de pagos.</summary>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Entidades y estado de disponibilidad.</returns>
    [HttpGet]
    [RequiresPlatformPermission(PlatformPermissions.PaymentsQuery)]
    [ProducesResponseType<ApiResponse<IReadOnlyList<FinancialInstitutionDetail>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        var response = await entities.ListAsync(cancellationToken);

        if (response.Status)
        {
            return Ok(response);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
    }

    /// <summary>Registra una entidad con código estable y audita la acción.</summary>
    /// <param name="request">Código y nombre de la entidad.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Entidad registrada.</returns>
    [HttpPost]
    [RequiresPlatformPermission(PlatformPermissions.PaymentsConfigure)]
    [ProducesResponseType<ApiResponse<FinancialInstitutionDetail>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Create(FinancialInstitutionRequest request, CancellationToken cancellationToken)
    {
        var operationResponse = await entities.CreateAsync(CurrentUser, request, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Actualiza el nombre y disponibilidad sin cambiar el código histórico.</summary>
    /// <param name="publicId">Identificador de la entidad.</param>
    /// <param name="request">Nombre y estado nuevos.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Resultado de la actualización.</returns>
    [HttpPut("{publicId:guid}")]
    [RequiresPlatformPermission(PlatformPermissions.PaymentsConfigure)]
    [ProducesResponseType<ApiResponse<bool>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(Guid publicId, FinancialInstitutionUpdate request, CancellationToken cancellationToken)
    {
        var operationResponse = await entities.UpdateAsync(CurrentUser, publicId, request, cancellationToken);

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