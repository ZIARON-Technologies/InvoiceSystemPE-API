using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Application.Subscriptions;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.WebAPI.Security;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>Tarjetas tokenizadas de prueba de la cuenta propietaria.</summary>
[Authorize]
[Route("api/settings/plan/cards")]
public sealed class PaymentCardsController(IPaymentCardService cards) : ApiController
{
    /// <summary>Evita almacenar respuestas con información sensible.</summary>
    private const string WithoutStorage = "no-store";

    /// <summary>Obtiene las condiciones que deben mostrarse antes de guardar una tarjeta.</summary>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Versión, enlace, texto, huella SHA-256 y disponibilidad del registro de prueba.</returns>
    [HttpGet("terms")]
    [RequiresPermission(Permissions.CompanyEdit)]
    [ProducesResponseType<ApiResponse<PublishedCardTerms>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Terms(CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = WithoutStorage;
        var operationResponse = await cards.TermsAsync(CurrentCompany, CurrentUser, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Consulta las tarjetas de la cuenta sin revelar referencias del proveedor.</summary>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Estado y datos visibles de cada tarjeta.</returns>
    [HttpGet]
    [RequiresPermission(Permissions.CompanyEdit)]
    [ProducesResponseType<ApiResponse<IReadOnlyList<PaymentCardDetail>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = WithoutStorage;
        var operationResponse = await cards.ListAsync(CurrentCompany, CurrentUser, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Registra una tarjeta de prueba mediante un token temporal y aceptación expresa.</summary>
    /// <param name="request">Token de prueba y condiciones aceptadas.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Estado de la operación; un resultado desconocido requiere conciliación.</returns>
    [HttpPost]
    [RequiresPermission(Permissions.CompanyEdit)]
    [RequiresReauthentication]
    [ProducesResponseType<ApiResponse<PaymentCardDetail>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Register(PaymentCardRequest request, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = WithoutStorage;
        var operationResponse = await cards.RegisterAsync(CurrentCompany, CurrentUser, request, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Consulta las condiciones que el titular aceptó para una tarjeta.</summary>
    /// <param name="cardId">Identificador público de la tarjeta de la cuenta.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Texto, versión y huella de la aceptación.</returns>
    [HttpGet("{cardId:guid}/acceptance")]
    [RequiresPermission(Permissions.CompanyEdit)]
    [ProducesResponseType<ApiResponse<AcceptedCardTerms>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Acceptance(Guid cardId, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = WithoutStorage;
        var operationResponse = await cards.AcceptanceAsync(CurrentCompany, CurrentUser, cardId, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Deshabilita una tarjeta para futuros usos en el sistema; no la elimina del proveedor.</summary>
    /// <param name="cardId">Identificador público de la tarjeta de la cuenta.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Estado local de la tarjeta.</returns>
    [HttpPost("{cardId:guid}/disable")]
    [RequiresPermission(Permissions.CompanyEdit)]
    [RequiresReauthentication]
    [ProducesResponseType<ApiResponse<PaymentCardDetail>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Disable(Guid cardId, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = WithoutStorage;
        var operationResponse = await cards.DisableAsync(CurrentCompany, CurrentUser, cardId, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Solicita eliminar una tarjeta deshabilitada de la pasarela de prueba.</summary>
    /// <param name="cardId">Identificador público de la tarjeta de la cuenta.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Confirmación o resultado pendiente de conciliación.</returns>
    [HttpPost("{cardId:guid}/delete-provider")]
    [RequiresPermission(Permissions.CompanyEdit)]
    [RequiresReauthentication]
    [ProducesResponseType<ApiResponse<PaymentCardDetail>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> DeleteInProvider(Guid cardId, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = WithoutStorage;
        var operationResponse = await cards.DeleteInProviderAsync(CurrentCompany, CurrentUser, cardId, cancellationToken);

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