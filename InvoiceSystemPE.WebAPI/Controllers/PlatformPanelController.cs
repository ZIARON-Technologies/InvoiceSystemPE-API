using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Application.Subscriptions;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.WebAPI.Security;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>Indicadores operativos para el personal autorizado de plataforma.</summary>
[Authorize]
[Route("api/platform/panel")]
[RequiresPlatformPermission(PlatformPermissions.PaymentsQuery)]
public sealed class PlatformPanelController(IPlatformPanelService panel, IAdministrativeReconciliationService reconciliation, ICardReconciliationService cardReconciliation) : ApiController
{
    /// <summary>Evita almacenar respuestas con información sensible.</summary>
    private const string WithoutStorage = "no-store";

    /// <summary>Consulta en la pasarela el estado de una eliminación de tarjeta pendiente.</summary>
    /// <param name="cardId">Identificador público local.</param>
    /// <param name="request">Motivo de la revisión.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Estado observado; no confirma por sí solo la eliminación.</returns>
    [HttpPost("cards/{cardId:guid}/query-deletion")]
    [RequiresPlatformPermission(PlatformPermissions.PaymentsResolve)]
    [RequiresReauthentication]
    [ProducesResponseType<ApiResponse<CardDeletionStatus>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> QueryCardDeletion(Guid cardId, IncidentReviewRequest request, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = WithoutStorage;
        var operationResponse = await cardReconciliation.QueryDeletionAsync(CurrentUser, cardId, request?.Reason, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Verifica en la pasarela una referencia de tarjeta cuyo registro quedó incierto.</summary>
    /// <param name="cardId">Identificador público local.</param>
    /// <param name="request">Referencia de prueba y motivo de la revisión.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Resultado de la revisión sin revelar la referencia.</returns>
    [HttpPost("cards/{cardId:guid}/reconcile-record")]
    [RequiresPlatformPermission(PlatformPermissions.PaymentsResolve)]
    [RequiresReauthentication]
    [ProducesResponseType<ApiResponse<bool>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ReconcileCard(Guid cardId, CardReconciliationRequest request, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = WithoutStorage;
        var operationResponse = await cardReconciliation.ReconcileRecordAsync(CurrentUser, cardId, request, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Lista registros y eliminaciones de tarjetas que requieren seguimiento.</summary>
    /// <param name="pageNumber">Página desde uno.</param>
    /// <param name="size">Resultados por página, entre uno y cien.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Datos mínimos sin referencias de la pasarela.</returns>
    [HttpGet("pending-cards")]
    [ProducesResponseType<ApiResponse<Page<PendingCardDetail>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListPendingCards([FromQuery] int pageNumber = 1, [FromQuery] int size = 20, CancellationToken cancellationToken = default)
    {
        Response.Headers.CacheControl = WithoutStorage;
        var operationResponse = await panel.ListPendingCardsAsync(CurrentUser, pageNumber, size, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Verifica una referencia de prueba con el proveedor antes de conciliar una orden.</summary>
    /// <param name="orderId">Identificador público de la orden.</param>
    /// <param name="request">Referencia de prueba y motivo de la revisión.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Resultado de la conciliación sin reenviar el cobro.</returns>
    [HttpPost("orders/{orderId:guid}/reconcile")]
    [RequiresPlatformPermission(PlatformPermissions.PaymentsResolve)]
    [RequiresReauthentication]
    [ProducesResponseType<ApiResponse<bool>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Reconcile(Guid orderId, AdministrativeReconciliationRequest request, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = WithoutStorage;
        var operationResponse = await reconciliation.ReconcileAsync(CurrentUser, orderId, request, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>
    /// Cierra sin cobro el intento vencido de una orden para que deje de bloquear nuevos pagos de la cuenta. Requiere el
    /// plazo de gracia configurado, que el operador confirme que revisó el proveedor y, si hay referencia de Culqi, que el
    /// proveedor no informe un cobro. No reenvía ni anula cobros; uno que llegue después queda para revisión.
    /// </summary>
    /// <param name="orderId">Identificador público de la orden.</param>
    /// <param name="request">Motivo y confirmación de que no hubo cobro.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Verdadero si quedó cerrado.</returns>
    [HttpPost("orders/{orderId:guid}/close-attempt")]
    [RequiresPlatformPermission(PlatformPermissions.PaymentsResolve)]
    [RequiresReauthentication]
    [ProducesResponseType<ApiResponse<bool>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> CloseAttempt(Guid orderId, AttemptClosingRequest request, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = WithoutStorage;
        var operationResponse = await reconciliation.CloseWithoutPaymentAsync(CurrentUser, orderId, request, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>
    /// Levanta el bloqueo de los períodos vigentes de una cuenta (por devolución, disputa o reversión) cuando todas sus
    /// incidencias de pago ya fueron revisadas. La decisión es del operador y queda auditada con su motivo.
    /// </summary>
    /// <param name="accountId">Identificador público de la cuenta.</param>
    /// <param name="request">Motivo de la rehabilitación.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Cantidad de períodos rehabilitados.</returns>
    [HttpPost("accounts/{accountId:guid}/reinstate")]
    [RequiresPlatformPermission(PlatformPermissions.PaymentsResolve)]
    [RequiresReauthentication]
    [ProducesResponseType<ApiResponse<int>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ReinstatePeriods(Guid accountId, IncidentReviewRequest request, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = WithoutStorage;
        var operationResponse = await panel.ReinstatePeriodsAsync(CurrentUser, accountId, request, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Lista intentos online que aún no tienen un período aplicado.</summary>
    /// <param name="pageNumber">Página desde uno.</param>
    /// <param name="size">Resultados por página, entre uno y cien.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Intentos para seguimiento, sin datos de tarjeta ni credenciales.</returns>
    [HttpGet("pending-attempts")]
    [ProducesResponseType<ApiResponse<Page<PendingAttemptDetail>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListPendingAttempts([FromQuery] int pageNumber = 1, [FromQuery] int size = 20, CancellationToken cancellationToken = default)
    {
        Response.Headers.CacheControl = WithoutStorage;
        var operationResponse = await panel.ListPendingAttemptsAsync(CurrentUser, pageNumber, size, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Registra la revisión de una incidencia sin levantar la suspensión.</summary>
    /// <param name="paymentId">Identificador del pago.</param>
    /// <param name="request">Motivo de la revisión.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Resultado de la revisión auditada.</returns>
    [HttpPost("payment-incidents/{paymentId:guid}/review")]
    [RequiresPlatformPermission(PlatformPermissions.PaymentsResolve)]
    [ProducesResponseType<ApiResponse<bool>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ReviewIncident(Guid paymentId, IncidentReviewRequest request, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = WithoutStorage;
        var operationResponse = await panel.ReviewIncidentAsync(CurrentUser, paymentId, request, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Lista las incidencias de pago pendientes de revisión administrativa.</summary>
    /// <param name="pageNumber">Página desde uno.</param>
    /// <param name="size">Resultados por página, entre uno y cien.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Incidencias sin información de tarjeta.</returns>
    [HttpGet("payment-incidents")]
    [ProducesResponseType<ApiResponse<Page<PaymentIncidentDetail>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListIncidents([FromQuery] int pageNumber = 1, [FromQuery] int size = 20, CancellationToken cancellationToken = default)
    {
        Response.Headers.CacheControl = WithoutStorage;
        var operationResponse = await panel.ListIncidentsAsync(CurrentUser, pageNumber, size, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>
    /// Indicadores por mes calendario de Perú: cuentas nuevas, primeras contrataciones, planes vencidos sin renovar,
    /// períodos aplicados y lo cobrado por pasarela (en soles). El importe de períodos no es ingreso conciliado.
    /// </summary>
    /// <param name="months">Meses hacia atrás, incluido el actual (de 3 a 24; 12 por defecto).</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Un indicador por mes, del más antiguo al actual.</returns>
    [HttpGet("trends")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<PlatformMonthlyTrend>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Trends([FromQuery] int months = 12, CancellationToken cancellationToken = default)
    {
        Response.Headers.CacheControl = WithoutStorage;
        var operationResponse = await panel.TrendsAsync(CurrentUser, months, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Consulta cuentas, planes, pagos pendientes y períodos aplicados del mes UTC.</summary>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Indicadores agregados; el importe aplicado no es ingreso conciliado.</returns>
    [HttpGet]
    [ProducesResponseType<ApiResponse<PlatformSummary>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = WithoutStorage;
        var operationResponse = await panel.GetAsync(CurrentUser, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Lista pagos verificados de una cuenta y si se aplicaron a un período.</summary>
    /// <param name="accountId">Identificador público de la cuenta.</param>
    /// <param name="pageNumber">Página desde uno.</param>
    /// <param name="size">Resultados por página, entre uno y cien.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Pagos, devoluciones e incidencias sin referencias de proveedor.</returns>
    [HttpGet("accounts/{accountId:guid}/payments")]
    [ProducesResponseType<ApiResponse<Page<PlatformAccountPaymentDetail>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListAccountPayments(Guid accountId, [FromQuery] int pageNumber = 1, [FromQuery] int size = 20, CancellationToken cancellationToken = default)
    {
        Response.Headers.CacheControl = WithoutStorage;
        var operationResponse = await panel.ListAccountPaymentsAsync(CurrentUser, accountId, pageNumber, size, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Lista el historial de períodos contratados de una cuenta.</summary>
    /// <param name="accountId">Identificador público de la cuenta.</param>
    /// <param name="pageNumber">Página desde uno.</param>
    /// <param name="size">Resultados por página, entre uno y cien.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Períodos y condiciones, sin datos de tarjeta ni referencias de pago.</returns>
    [HttpGet("accounts/{accountId:guid}/periods")]
    [ProducesResponseType<ApiResponse<Page<PlatformAccountPeriodDetail>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListAccountPeriods(Guid accountId, [FromQuery] int pageNumber = 1, [FromQuery] int size = 20, CancellationToken cancellationToken = default)
    {
        Response.Headers.CacheControl = WithoutStorage;
        var operationResponse = await panel.ListAccountPeriodsAsync(CurrentUser, accountId, pageNumber, size, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Lista cuentas activas y suscripciones, con filtros de estado y próximos vencimientos.</summary>
    /// <param name="text">Nombre o correo de contacto opcional.</param>
    /// <param name="status">Estado comercial opcional.</param>
    /// <param name="expireInDays">Plazo opcional de vencimiento futuro, entre uno y 365 días.</param>
    /// <param name="pageNumber">Página desde uno.</param>
    /// <param name="size">Resultados por página, entre uno y cien.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Cuentas y datos comerciales mínimos.</returns>
    [HttpGet("accounts")]
    [ProducesResponseType<ApiResponse<Page<PlatformAccountDetail>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListAccounts([FromQuery] string text, [FromQuery] PlatformAccountStatus? status, [FromQuery] int? expireInDays, [FromQuery] int pageNumber = 1, [FromQuery] int size = 20, CancellationToken cancellationToken = default)
    {
        Response.Headers.CacheControl = WithoutStorage;
        var operationResponse = await panel.ListAccountsAsync(CurrentUser, text, status, expireInDays, pageNumber, size, cancellationToken);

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