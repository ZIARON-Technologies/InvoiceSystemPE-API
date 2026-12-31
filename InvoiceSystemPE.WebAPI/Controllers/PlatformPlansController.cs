using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Application.Subscriptions;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.WebAPI.Security;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>Administración del catálogo comercial de la plataforma.</summary>
[Authorize]
[Route("api/platform/plans")]
public sealed class PlatformPlansController(ICommercialPlanService plans) : ApiController
{
    /// <summary>Lista planes y sus condiciones actuales para operadores autorizados.</summary>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Planes activos y desactivados con su versión.</returns>
    [HttpGet]
    [RequiresPlatformPermission(PlatformPermissions.PaymentsQuery)]
    [ProducesResponseType<ApiResponse<IReadOnlyList<CommercialPlanDetail>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        var response = await plans.ListAsync(cancellationToken);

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
    /// <param name="code">Código estable del plan.</param>
    /// <param name="changes">Condiciones nuevas y versión previamente observada.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Resultado auditado de la actualización.</returns>
    [HttpPut("{code}")]
    [RequiresPlatformPermission(PlatformPermissions.PaymentsConfigure)]
    [ProducesResponseType<ApiResponse<bool>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(string code, CommercialPlanChanges changes, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        var operationResponse = await plans.UpdateAsync(CurrentUser, code, changes, cancellationToken);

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
    /// <param name="code">Código estable del plan.</param>
    /// <param name="changes">Beneficios y versión previamente observada.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Resultado auditado de la actualización.</returns>
    [HttpPut("{code}/benefits")]
    [RequiresPlatformPermission(PlatformPermissions.PaymentsConfigure)]
    [ProducesResponseType<ApiResponse<bool>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateBenefits(string code, PlanBenefitChanges changes, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        var operationResponse = await plans.UpdateBenefitsAsync(CurrentUser, code, changes, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Crea o reemplaza la traducción del plan a otro idioma: nombre, descripción y beneficios.</summary>
    /// <param name="code">Código estable del plan.</param>
    /// <param name="language">Código BCP 47 del idioma de la traducción ("en-US").</param>
    /// <param name="changes">Textos traducidos y versión previamente observada.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Resultado auditado de la actualización.</returns>
    [HttpPut("{code}/translations/{language}")]
    [RequiresPlatformPermission(PlatformPermissions.PaymentsConfigure)]
    [ProducesResponseType<ApiResponse<bool>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateTranslation(string code, string language, PlanTranslationChanges changes, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        var operationResponse = await plans.UpdateTranslationAsync(CurrentUser, code, language, changes, cancellationToken);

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