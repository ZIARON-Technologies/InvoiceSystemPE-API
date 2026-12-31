using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Application.Subscriptions;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.WebAPI.Security;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>
/// Estado y consumos del plan de la empresa activa.
/// </summary>
[Authorize]
[Route("api/settings/plan")]
public sealed class SubscriptionController(ISubscriptionService subscriptions, IPlanQuoteService quotes, ICouponQuoteService coupons, IChangeQuoteService changes, ISubscriptionOrderService orders, ICheckoutService checkout, ITokenizedChargesService charges, ITransferVoucherService vouchers, ITransferInformationService transferInformation, IPaymentAvailabilityService paymentAvailability, IIzipaySessionService izipay) : ApiController
{
    /// <summary>Evita almacenar respuestas que contienen información sensible.</summary>
    private const string WithoutStorage = "no-store";

    /// <summary>Consulta la configuración local de medios de pago disponibles para el titular.</summary>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Configuración de medios; no comprueba conectividad ni registra pagos.</returns>
    [HttpGet("payment-methods")]
    [RequiresPermission(Permissions.CompanyEdit)]
    [ProducesResponseType<ApiResponse<PaymentAvailability>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> QueryPaymentMethods(CancellationToken cancellationToken)
    {
        var operationResponse = await paymentAvailability.GetAsync(CurrentCompany, CurrentUser, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Consulta los destinos de transferencia configurados para el titular de la cuenta.</summary>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Datos de destino configurados; no registra ni confirma un pago.</returns>
    [HttpGet("transfer")]
    [RequiresPermission(Permissions.CompanyEdit)]
    [ProducesResponseType<ApiResponse<TransferInformation>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> QueryTransfer(CancellationToken cancellationToken)
    {
        var operationResponse = await transferInformation.GetAsync(CurrentCompany, CurrentUser, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Lista los planes vigentes, sus precios mensuales, límites y beneficios.</summary>
    /// <param name="cancellationToken">Token para cancelar la consulta.</param>
    /// <returns>Catálogo comercial de planes activos.</returns>
    [HttpGet("catalog")]
    [AllowAnonymous]
    [ProducesResponseType<ApiResponse<IReadOnlyList<AvailablePlan>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListPlans(CancellationToken cancellationToken)
    {
        var response = await subscriptions.ListPlansAsync(cancellationToken);

        if (response.Status)
        {
            return Ok(response);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
    }
    /// <summary>
    /// Devuelve plan vigente, límites y consumos del mes de la cuenta.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet]
    [RequiresPermission(Permissions.CompanyEdit)]
    [ProducesResponseType<ApiResponse<PlanStatus>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var operationResponse = await subscriptions.GetAsync(CurrentCompany, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Consulta el precio referencial mensual o anual de un plan sin contratarlo ni iniciar el pago.</summary>
    /// <param name="request">Código del plan y ciclo que se desea consultar.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Precio referencial vigente para el propietario de la cuenta.</returns>
    [HttpPost("quote")]
    [RequiresPermission(Permissions.CompanyEdit)]
    [ProducesResponseType<ApiResponse<PlanQuote>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Quote(PlanQuoteRequest request, CancellationToken cancellationToken)
    {
        var operationResponse = await quotes.QueryAsync(CurrentCompany, CurrentUser, request, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Simula el descuento del primer período con un cupón elegible, sin reservarlo.</summary>
    /// <param name="request">Plan, ciclo y cupón que se desean consultar.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Desglose referencial sin garantía de disponibilidad ni cobro.</returns>
    [HttpPost("coupon-quote")]
    [RequiresPermission(Permissions.CompanyEdit)]
    [ProducesResponseType<ApiResponse<CouponQuote>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> QuoteCoupon(CouponQuoteRequest request, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = WithoutStorage;
        var operationResponse = await coupons.QueryAsync(CurrentCompany, CurrentUser, request, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Simula el costo de mejorar ahora o cambiar al finalizar el período pagado, sin contratar ni cobrar.</summary>
    /// <param name="request">Plan, ciclo y momento del cambio propuesto.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Desglose referencial sujeto a cambios; no crea una orden ni programa el cambio.</returns>
    [HttpPost("change-quote")]
    [RequiresPermission(Permissions.CompanyEdit)]
    [ProducesResponseType<ApiResponse<ChangeQuote>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> QuoteChange(ChangeQuoteRequest request, CancellationToken cancellationToken)
    {
        var operationResponse = await changes.QueryAsync(CurrentCompany, CurrentUser, request, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Registra una intención de contratar un plan; todavía no inicia un pago ni activa la suscripción.</summary>
    /// <param name="request">Plan, ciclo, precio confirmado y clave de idempotencia.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Solicitud registrada o previamente creada con la misma clave y datos.</returns>
    [HttpPost("orders")]
    [RequiresPermission(Permissions.CompanyEdit)]
    [ProducesResponseType<ApiResponse<SubscriptionOrderDetail>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> CreateOrder(SubscriptionOrderRequest request, CancellationToken cancellationToken)
    {
        var operationResponse = await orders.CreateAsync(CurrentCompany, CurrentUser, request, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Reserva un cupón y registra una orden sin iniciar el cobro.</summary>
    /// <param name="request">Plan, cupón, desglose confirmado y clave de idempotencia.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Orden y reserva promocional, pendientes de contratación.</returns>
    [HttpPost("orders/coupon")]
    [RequiresPermission(Permissions.CompanyEdit)]
    [RequiresReauthentication]
    [ProducesResponseType<ApiResponse<CouponOrderDetail>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> CreateOrderWithCoupon(CouponOrderRequest request, CancellationToken cancellationToken)
    {
        var operationResponse = await orders.CreateWithCouponAsync(CurrentCompany, CurrentUser, request, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Confirma y activa una orden cubierta íntegramente por un cupón, sin generar un pago.</summary>
    /// <param name="publicId">Identificador de la orden.</param>
    /// <param name="request">Aceptación expresa y condiciones completas.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Resultado de la activación.</returns>
    [HttpPost("orders/coupon/{publicId:guid}/apply-without-charge")]
    [RequiresPermission(Permissions.CompanyEdit)]
    [RequiresReauthentication]
    [ProducesResponseType<ApiResponse<bool>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ApplyCouponWithoutCharge(Guid publicId, CheckoutRequest request, CancellationToken cancellationToken)
    {
        var operationResponse = await orders.ApplyCouponWithoutChargeAsync(CurrentCompany, CurrentUser, publicId, request?.AcceptsTerms == true, request?.Terms, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Libera una reserva sin intento de pago ni voucher pendiente o aprobado.</summary>
    /// <param name="publicId">Identificador de la orden.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Resultado de la liberación.</returns>
    [HttpPost("orders/coupon/{publicId:guid}/release")]
    [RequiresPermission(Permissions.CompanyEdit)]
    [RequiresReauthentication]
    [ProducesResponseType<ApiResponse<bool>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ReleaseCoupon(Guid publicId, CancellationToken cancellationToken)
    {
        var operationResponse = await orders.ReleaseCouponAsync(CurrentCompany, CurrentUser, publicId, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Registra una intención de cambio de plan sin cobrar ni modificar la suscripción.</summary>
    /// <param name="request">Plan, momento, importe confirmado y clave de idempotencia.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Condiciones propuestas, sujetas a verificación antes del pago.</returns>
    [HttpPost("orders/change")]
    [RequiresPermission(Permissions.CompanyEdit)]
    [ProducesResponseType<ApiResponse<SubscriptionOrderDetail>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> CreateChangeOrder(ChangeOrderRequest request, CancellationToken cancellationToken)
    {
        var operationResponse = await orders.CreateChangeAsync(CurrentCompany, CurrentUser, request, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Registra la aceptación de una cotización vigente sin iniciar el cobro.</summary>
    /// <param name="publicId">Identificador de la orden de cambio.</param>
    /// <param name="request">Condiciones completas y aceptación expresa.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Resultado de la aceptación.</returns>
    [HttpPost("orders/change/{publicId:guid}/accept")]
    [RequiresPermission(Permissions.CompanyEdit)]
    [RequiresReauthentication]
    [ProducesResponseType<ApiResponse<bool>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> AcceptChangeOrder(Guid publicId, ChangeAcceptanceRequest request, CancellationToken cancellationToken)
    {
        var operationResponse = await orders.AcceptChangeAsync(CurrentCompany, CurrentUser, publicId, request, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Aplica una orden de cambio aceptada cuyo importe sea cero.</summary>
    /// <param name="publicId">Identificador de la orden de cambio.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Resultado del cambio, sin crear un pago.</returns>
    [HttpPost("orders/change/{publicId:guid}/apply-without-charge")]
    [RequiresPermission(Permissions.CompanyEdit)]
    [RequiresReauthentication]
    [ProducesResponseType<ApiResponse<bool>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ApplyChangeWithoutCharge(Guid publicId, CancellationToken cancellationToken)
    {
        var operationResponse = await orders.ApplyChangeWithoutChargeAsync(CurrentCompany, CurrentUser, publicId, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Lista las órdenes de la cuenta y sus estados de pago, para recuperar operaciones pendientes.</summary>
    /// <param name="pageNumber">Número de página, empezando en uno.</param>
    /// <param name="size">Cantidad de órdenes por página, entre uno y cien.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Órdenes y estados disponibles solo para el propietario de la cuenta.</returns>
    [HttpGet("orders")]
    [RequiresPermission(Permissions.CompanyEdit)]
    [ProducesResponseType<ApiResponse<Page<SubscriptionOrderSummary>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListOrders([FromQuery] int pageNumber = 1, [FromQuery] int size = 20, CancellationToken cancellationToken = default)
    {
        var operationResponse = await orders.ListAsync(CurrentCompany, CurrentUser, pageNumber, size, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Prepara el checkout de prueba; no confirma pago ni activa la suscripción.</summary>
    /// <param name="publicId">Identificador de la orden comercial.</param>
    /// <param name="request">Teléfono y confirmación expresa de las condiciones devueltas por la orden.</param>
    /// <param name="cancellationToken">Cancela la petición.</param>
    /// <returns>Estado del intento y datos públicos del checkout cuando están disponibles.</returns>
    [HttpPost("orders/{publicId:guid}/checkout")]
    [RequiresPermission(Permissions.CompanyEdit)]
    [ProducesResponseType<ApiResponse<DetailCheckout>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> PrepareCheckout(Guid publicId, CheckoutRequest request, CancellationToken cancellationToken)
    {
        var operationResponse = await checkout.PrepareAsync(CurrentCompany, CurrentUser, publicId, request, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Consulta el estado de preparación del checkout de una orden de la cuenta.</summary>
    /// <param name="publicId">Identificador de la orden comercial.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Estado del intento; no confirma pago.</returns>
    [HttpGet("orders/{publicId:guid}/checkout")]
    [RequiresPermission(Permissions.CompanyEdit)]
    [ProducesResponseType<ApiResponse<DetailCheckout>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCheckout(Guid publicId, CancellationToken cancellationToken)
    {
        var operationResponse = await checkout.GetAsync(CurrentCompany, CurrentUser, publicId, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Consulta el pago a la pasarela y aplica el plan si la transición desde prueba es válida.</summary>
    /// <param name="publicId">Identificador de la orden comercial.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Constancia y período activado, o indicación de que requiere aplicación posterior.</returns>
    [HttpPost("orders/{publicId:guid}/verify-payment")]
    [RequiresPermission(Permissions.CompanyEdit)]
    [ProducesResponseType<ApiResponse<PaymentVerificationDetail>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> VerifyPayment(Guid publicId, CancellationToken cancellationToken)
    {
        var operationResponse = await checkout.VerifyPaymentAsync(CurrentCompany, CurrentUser, publicId, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Consulta al proveedor una referencia de prueba para conciliar un pago ambiguo.</summary>
    /// <param name="publicId">Identificador de la orden propia.</param>
    /// <param name="request">Referencia del proveedor facilitada por soporte.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Pago verificado y su aplicación, cuando el proveedor confirma los datos.</returns>
    [HttpPost("orders/{publicId:guid}/reconcile-payment")]
    [RequiresPermission(Permissions.CompanyEdit)]
    [RequiresReauthentication]
    [ProducesResponseType<ApiResponse<PaymentVerificationDetail>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ReconcilePayment(Guid publicId, PaymentReconciliationRequest request, CancellationToken cancellationToken)
    {
        var operationResponse = await checkout.ReconcileAsync(CurrentCompany, CurrentUser, publicId, request, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Solicita un cargo de prueba usando un token temporal del proveedor, sin recibir datos de tarjeta.</summary>
    /// <param name="publicId">Identificador de la orden propia.</param>
    /// <param name="request">Token temporal y condiciones aceptadas.</param>
    /// <param name="cancellationToken">Cancela la solicitud; un resultado incierto no se reenvía automáticamente.</param>
    /// <returns>Estado del intento y pago verificado, si corresponde.</returns>
    [HttpPost("orders/{publicId:guid}/tokenized-charge")]
    [RequiresPermission(Permissions.CompanyEdit)]
    [RequiresReauthentication]
    [EnableRateLimiting(Program.AuthenticationLimit)]
    [ProducesResponseType<ApiResponse<TokenizedChargeDetail>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> CreateCharge(Guid publicId, TokenizedChargeRequest request, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = WithoutStorage;
        var operationResponse = await charges.CreateAsync(CurrentCompany, CurrentUser, publicId, request, cancellationToken);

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
    /// Prepara una sesión de pago de Izipay (ambiente de prueba) para una orden propia: inicial, con cupón, cambio de plan
    /// aceptado o propuesta personalizada. Devuelve el token de un solo uso y los datos públicos del formulario; el token
    /// no se guarda. Una respuesta incierta del proveedor no se repite: consulta el estado antes de volver a intentar.
    /// Nada de esta respuesta acredita un pago: solo la notificación firmada de Izipay lo registra.
    /// </summary>
    /// <param name="publicId">Identificador de la orden propia.</param>
    /// <param name="request">Condiciones de la orden aceptadas por el titular.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Token, transacción, número de orden, comercio, importe, moneda y vencimiento.</returns>
    [HttpPost("orders/{publicId:guid}/izipay/session")]
    [RequiresPermission(Permissions.CompanyEdit)]
    [RequiresReauthentication]
    [EnableRateLimiting(Program.AuthenticationLimit)]
    [ProducesResponseType<ApiResponse<IzipayCheckoutSession>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> PrepareIzipaySession(Guid publicId, IzipaySessionRequest request, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = WithoutStorage;
        var operationResponse = await izipay.PrepareAsync(CurrentCompany, CurrentUser, publicId, request, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Consulta el estado del pago con Izipay de una orden propia (sin token ni datos del proveedor).</summary>
    /// <param name="publicId">Identificador de la orden propia.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>preparando, preparado, unknown-result, payment-recorded o in-review.</returns>
    [HttpGet("orders/{publicId:guid}/izipay")]
    [RequiresPermission(Permissions.CompanyEdit)]
    [ProducesResponseType<ApiResponse<IzipaySessionStatus>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> QueryIzipay(Guid publicId, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = WithoutStorage;
        var operationResponse = await izipay.GetAsync(CurrentCompany, CurrentUser, publicId, cancellationToken);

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
    /// Continúa, una sola vez, un cargo de prueba que quedó en <c>RequiresAuthentication</c> (desafío 3DS), con el mismo
    /// token y dispositivo y el resultado de la librería Culqi3DS. Deshabilitado mientras el contrato 3DS no esté
    /// confirmado y configurado. Una respuesta incierta no se reenvía; el pago se confirma consultando el cargo.
    /// </summary>
    /// <param name="publicId">Identificador de la orden propia.</param>
    /// <param name="request">Token, dispositivo y valores de la autenticación.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Estado del intento y pago verificado, si corresponde.</returns>
    [HttpPost("orders/{publicId:guid}/tokenized-charge/authentication")]
    [RequiresPermission(Permissions.CompanyEdit)]
    [RequiresReauthentication]
    [EnableRateLimiting(Program.AuthenticationLimit)]
    [ProducesResponseType<ApiResponse<TokenizedChargeDetail>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ContinueCharge(Guid publicId, ChargeAuthenticationRequest request, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = WithoutStorage;
        var operationResponse = await charges.ContinueAuthenticationAsync(CurrentCompany, CurrentUser, publicId, request, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Consulta el intento de cargo y verifica su estado directamente en la pasarela.</summary>
    /// <param name="publicId">Identificador de la orden propia.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Estado del intento y pago verificado, si corresponde.</returns>
    [HttpGet("orders/{publicId:guid}/tokenized-charge")]
    [RequiresPermission(Permissions.CompanyEdit)]
    [ProducesResponseType<ApiResponse<TokenizedChargeDetail>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> QueryCharge(Guid publicId, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = WithoutStorage;
        var operationResponse = await charges.QueryAsync(CurrentCompany, CurrentUser, publicId, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Recibe un voucher privado de transferencia; no confirma el pago ni activa el plan.</summary>
    /// <param name="publicId">Identificador de la orden propia.</param>
    /// <param name="form">Archivo y condiciones aceptadas por el propietario.</param>
    /// <param name="cancellationToken">Cancela la carga.</param>
    /// <returns>Constancia de recepción pendiente de revisión.</returns>
    [HttpPost("orders/{publicId:guid}/voucher")]
    [VoucherRequestLimit]
    [Consumes("multipart/form-data")]
    [RequiresPermission(Permissions.CompanyEdit)]
    [RequiresReauthentication]
    [ProducesResponseType<ApiResponse<DetailVoucher>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> RegisterVoucher(Guid publicId, [FromForm] TransferVoucherForm form, CancellationToken cancellationToken)
    {
        await using var source = form?.File?.OpenReadStream();
        var load = new VoucherLoad(source, form?.File?.Length ?? 0, form?.DestinationId ?? Guid.Empty, form?.AcceptsTerms ?? false, form?.JsonTerms);
        var operationResponse = await vouchers.RegisterLoadAsync(CurrentCompany, CurrentUser, publicId, load, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Consulta la constancia de recepción del voucher de una orden propia.</summary>
    /// <param name="publicId">Identificador de la orden.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Estado de revisión sin exponer el archivo ni su ruta privada.</returns>
    [HttpGet("orders/{publicId:guid}/voucher")]
    [RequiresPermission(Permissions.CompanyEdit)]
    [ProducesResponseType<ApiResponse<DetailVoucher>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetVoucher(Guid publicId, CancellationToken cancellationToken)
    {
        var operationResponse = await vouchers.GetAsync(CurrentCompany, CurrentUser, publicId, cancellationToken);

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