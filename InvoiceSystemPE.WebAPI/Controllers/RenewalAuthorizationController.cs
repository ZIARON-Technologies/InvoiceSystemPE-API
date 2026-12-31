using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Application.Subscriptions;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.WebAPI.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>Condiciones voluntarias de renovación; no ejecuta cobros.</summary>
[Authorize]
[Route("api/settings/plan/renewal")]
public sealed class RenewalAuthorizationController(IRenewalAuthorizationService renewal, IRenewalProjectionService projection) : ApiController
{
    /// <summary>Evita almacenar respuestas con información sensible.</summary>
    private const string WithoutStorage = "no-store";

    /// <summary>Obtiene la versión y enlace de las condiciones que deben mostrarse antes de aceptar.</summary>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Versión, enlace, texto, huella SHA-256 y disponibilidad de cobro automático.</returns>
    [HttpGet("terms")]
    [RequiresPermission(Permissions.CompanyEdit)]
    [ProducesResponseType<ApiResponse<PublishedRenewalTerms>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Terms(CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = WithoutStorage;
        var operationResponse = await renewal.TermsAsync(CurrentCompany, CurrentUser, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Simula la siguiente renovación y compara el importe con el límite aceptado.</summary>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Cálculo informativo que no reserva ni ejecuta cobros.</returns>
    [HttpGet("projection")]
    [RequiresPermission(Permissions.CompanyEdit)]
    [ProducesResponseType<ApiResponse<RenewalProjection>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Project(CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = WithoutStorage;
        var operationResponse = await projection.QueryAsync(CurrentCompany, CurrentUser, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Consulta la autorización vigente del propietario.</summary>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Condiciones registradas, si existen.</returns>
    [HttpGet]
    [RequiresPermission(Permissions.CompanyEdit)]
    [ProducesResponseType<ApiResponse<RenewalAuthorizationDetail>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = WithoutStorage;
        var operationResponse = await renewal.GetAsync(CurrentCompany, CurrentUser, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Registra condiciones aceptadas; no activa ni programa cobros automáticos.</summary>
    /// <param name="request">Tarjeta y condiciones aceptadas.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Autorización registrada y disponibilidad de ejecución.</returns>
    [HttpPost]
    [RequiresPermission(Permissions.CompanyEdit)]
    [RequiresReauthentication]
    [ProducesResponseType<ApiResponse<RenewalAuthorizationDetail>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Authorize(RenewalAuthorizationRequest request, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = WithoutStorage;
        var operationResponse = await renewal.AuthorizeAsync(CurrentCompany, CurrentUser, request, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Revoca la autorización para nuevos cobros.</summary>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Resultado de la revocación y si existe un cargo iniciado pendiente.</returns>
    [HttpPost("revoke")]
    [RequiresPermission(Permissions.CompanyEdit)]
    [RequiresReauthentication]
    [ProducesResponseType<ApiResponse<RenewalRevocationResult>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Revoke(CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = WithoutStorage;
        var operationResponse = await renewal.RevokeAsync(CurrentCompany, CurrentUser, cancellationToken);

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