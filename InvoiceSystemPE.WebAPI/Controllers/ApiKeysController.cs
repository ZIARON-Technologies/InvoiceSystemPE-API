using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Application.Integrations;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.WebAPI.Security;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>
/// API keys de integración de la empresa activa. La clave completa solo se entrega al crearla.
/// </summary>
[Authorize]
[Route("api/settings/api-keys")]
public sealed class ApiKeysController(IApiKeyService apiKeys) : ApiController
{
    /// <summary>
    /// Lista las API keys sin exponer sus secretos.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet]
    [RequiresPermission(Permissions.IntegrationsManage)]
    [ProducesResponseType<ApiResponse<IReadOnlyList<ApiKeyDetail>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var response = await apiKeys.ListAsync(CurrentCompany, cancellationToken);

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
    /// <param name="request">Datos solicitados para la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpPost]
    [RequiresReauthentication]
    [RequiresPermission(Permissions.IntegrationsManage)]
    [ProducesResponseType<ApiResponse<CreatedApiKey>>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(ApiKeyRequest request, CancellationToken cancellationToken)
    {
        var response = await apiKeys.CreateAsync(CurrentCompany, CurrentUser, request, cancellationToken);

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
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpPost("{publicId:guid}/revoke")]
    [RequiresReauthentication]
    [RequiresPermission(Permissions.IntegrationsManage)]
    [ProducesResponseType<ApiResponse<ApiKeyDetail>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Revoke(Guid publicId, CancellationToken cancellationToken)
    {
        var response = await apiKeys.RevokeAsync(CurrentCompany, CurrentUser, publicId, cancellationToken);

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