using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Application.Subscriptions;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.WebAPI.Security;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>Solicitudes comerciales de la cuenta propietaria.</summary>
[Authorize]
[Route("api/settings/plan/custom")]
public sealed class CustomPlanRequestController(ICustomPlanRequestService requests, ICustomProposalService proposals, IImmediateProposalQuoteService quotes) : ApiController
{
    /// <summary>Evita almacenar respuestas con información sensible.</summary>
    private const string WithoutStorage = "no-store";

    /// <summary>Registra necesidades para una futura propuesta; no contrata ni inicia un cobro.</summary>
    /// <param name="input">Necesidades estimadas y clave de idempotencia.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Solicitud registrada o existente.</returns>
    [HttpPost]
    [RequiresPermission(Permissions.CompanyEdit)]
    [ProducesResponseType<ApiResponse<CustomPlanRequestDetail>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Register(CustomPlanRequestInput input, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = WithoutStorage;
        var operationResponse = await requests.RegisterAsync(CurrentCompany, CurrentUser, input, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Retira una solicitud sin propuesta aceptada.</summary>
    /// <param name="requestId">Identificador público de la solicitud.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Resultado del retiro.</returns>
    [HttpPost("{requestId:guid}/withdraw")]
    [RequiresPermission(Permissions.CompanyEdit)]
    [RequiresReauthentication]
    [ProducesResponseType<ApiResponse<bool>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Withdraw(Guid requestId, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = WithoutStorage;
        var operationResponse = await requests.WithdrawAsync(CurrentCompany, CurrentUser, requestId, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Obtiene la propuesta asociada a una solicitud propia.</summary>
    /// <param name="requestId">Identificador público de la solicitud.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Propuesta comercial sin contratación.</returns>
    [HttpGet("{requestId:guid}/proposal")]
    [RequiresPermission(Permissions.CompanyEdit)]
    [ProducesResponseType<ApiResponse<CustomProposalDetail>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetProposal(Guid requestId, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = WithoutStorage;
        var operationResponse = await proposals.GetAsync(CurrentCompany, CurrentUser, requestId, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Lista las versiones de propuesta de una solicitud propia.</summary>
    /// <param name="requestId">Identificador público de la solicitud.</param>
    /// <param name="beforeVersion">Versión anterior; cero para comenzar.</param>
    /// <param name="limit">Máximo de resultados entre 1 y 100.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Versiones vigentes y reemplazadas.</returns>
    [HttpGet("{requestId:guid}/proposals")]
    [RequiresPermission(Permissions.CompanyEdit)]
    [ProducesResponseType<ApiResponse<IReadOnlyList<CustomProposalDetail>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> History(Guid requestId, int beforeVersion = 0, int limit = 20, CancellationToken cancellationToken = default)
    {
        Response.Headers.CacheControl = WithoutStorage;
        var operationResponse = await proposals.HistoryAsync(CurrentCompany, CurrentUser, requestId, beforeVersion, limit, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Simula el importe de una mejora inmediata a una propuesta aceptada.</summary>
    /// <param name="requestId">Identificador de la solicitud comercial.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Cálculo informativo sin contratación ni pago.</returns>
    [HttpGet("{requestId:guid}/immediate-quote")]
    [RequiresPermission(Permissions.CompanyEdit)]
    [ProducesResponseType<ApiResponse<ImmediateProposalQuote>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> QuoteImmediate(Guid requestId, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = WithoutStorage;
        var operationResponse = await quotes.QueryAsync(CurrentCompany, CurrentUser, requestId, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Acepta una propuesta vigente sin contratar ni pagar.</summary>
    /// <param name="proposalId">Identificador público de la propuesta.</param>
    /// <param name="input">Confirmación expresa de aceptación.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Condiciones aceptadas.</returns>
    [HttpPost("proposals/{proposalId:guid}/accept")]
    [RequiresPermission(Permissions.CompanyEdit)]
    [RequiresReauthentication]
    [ProducesResponseType<ApiResponse<CustomProposalDetail>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Accept(Guid proposalId, AcceptCustomProposal input, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = WithoutStorage;
        var operationResponse = await proposals.AcceptAsync(CurrentCompany, CurrentUser, proposalId, input?.Accepts == true, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Crea una orden para una propuesta aceptada sin iniciar un pago.</summary>
    /// <param name="proposalId">Identificador público de la propuesta.</param>
    /// <param name="input">Clave de idempotencia de la orden.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Orden registrada; el pago o aplicación requieren pasos adicionales.</returns>
    [HttpPost("proposals/{proposalId:guid}/orders")]
    [RequiresPermission(Permissions.CompanyEdit)]
    [RequiresReauthentication]
    [ProducesResponseType<ApiResponse<SubscriptionOrderDetail>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> CreateOrder(Guid proposalId, CustomProposalOrderInput input, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = WithoutStorage;
        var operationResponse = await proposals.CreateOrderAsync(CurrentCompany, CurrentUser, proposalId, input?.IdempotencyKey ?? Guid.Empty, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Crea una orden inmediata con el desglose confirmado por el titular.</summary>
    /// <param name="input">Cotización informativa, aceptación y clave idempotente.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Orden registrada sin iniciar un cobro.</returns>
    [HttpPost("proposals/immediate-orders")]
    [RequiresPermission(Permissions.CompanyEdit)]
    [RequiresReauthentication]
    [ProducesResponseType<ApiResponse<SubscriptionOrderDetail>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> CreateImmediateOrder(CustomImmediateOrderInput input, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = WithoutStorage;
        var operationResponse = await proposals.CreateImmediateOrderAsync(CurrentCompany, CurrentUser, input, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Aplica una propuesta gratuita aceptada sin crear un pago.</summary>
    /// <param name="orderId">Identificador público de la orden gratuita.</param>
    /// <param name="input">Confirmación expresa del titular.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Resultado de la aplicación.</returns>
    [HttpPost("orders/{orderId:guid}/apply-free")]
    [RequiresPermission(Permissions.CompanyEdit)]
    [RequiresReauthentication]
    [ProducesResponseType<ApiResponse<bool>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ApplyFree(Guid orderId, AcceptCustomProposal input, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = WithoutStorage;
        var operationResponse = await proposals.ApplyFreeAsync(CurrentCompany, CurrentUser, orderId, input?.Accepts == true, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Lista las solicitudes del titular de la cuenta.</summary>
    /// <param name="beforeOf">Cursor anterior; cero para la primera página.</param>
    /// <param name="limit">Máximo de resultados entre 1 y 100.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Solicitudes de la cuenta ordenadas de forma descendente.</returns>
    [HttpGet]
    [RequiresPermission(Permissions.CompanyEdit)]
    [ProducesResponseType<ApiResponse<IReadOnlyList<CustomPlanRequestDetail>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List(long beforeOf = 0, int limit = 20, CancellationToken cancellationToken = default)
    {
        Response.Headers.CacheControl = WithoutStorage;
        var operationResponse = await requests.ListAsync(CurrentCompany, CurrentUser, beforeOf, limit, cancellationToken);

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