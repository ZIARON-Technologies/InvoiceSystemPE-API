using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.WebAPI.Respuestas;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Application.Suscripciones;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.WebAPI.Seguridad;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>
/// Estado y consumos del plan de la empresa activa.
/// </summary>
[Authorize]
[Route("api/configuracion/plan")]
public sealed class SuscripcionController(ISuscripcionesService suscripciones, ICotizacionPlanesService cotizaciones, ICotizacionCuponService cupones, ICotizacionCambioService cambios, IOrdenesContratacionService ordenes, ICheckoutService checkout, ICargosTokenizadosService cargos, IVouchersTransferenciaService vouchers, InformacionTransferenciaService informacionTransferencia, DisponibilidadPagosService disponibilidadPagos, SesionIzipayService izipay) : ApiController
{
    /// <summary>Evita almacenar respuestas que contienen información sensible.</summary>
    private const string SinAlmacenamiento = "no-store";

    /// <summary>Consulta la configuración local de medios de pago disponibles para el titular.</summary>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Configuración de medios; no comprueba conectividad ni registra pagos.</returns>
    [HttpGet("medios-pago")]
    [RequierePermiso(Permisos.EmpresaEditar)]
    [ProducesResponseType<ApiResponse<DisponibilidadPagos>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ConsultarMediosPago(CancellationToken cancellationToken)
    {
        var operationResponse = await disponibilidadPagos.ObtenerAsync(EmpresaActual, UsuarioActual, cancellationToken);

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
    [HttpGet("transferencia")]
    [RequierePermiso(Permisos.EmpresaEditar)]
    [ProducesResponseType<ApiResponse<InformacionTransferencia>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ConsultarTransferencia(CancellationToken cancellationToken)
    {
        var operationResponse = await informacionTransferencia.ObtenerAsync(EmpresaActual, UsuarioActual, cancellationToken);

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
    [HttpGet("catalogo")]
    [AllowAnonymous]
    [ProducesResponseType<ApiResponse<IReadOnlyList<PlanDisponible>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarPlanes(CancellationToken cancellationToken)
    {
        var response = await suscripciones.ListarPlanesAsync(cancellationToken);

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
    [RequierePermiso(Permisos.EmpresaEditar)]
    [ProducesResponseType<ApiResponse<EstadoPlan>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Obtener(CancellationToken cancellationToken)
    {
        var operationResponse = await suscripciones.ObtenerAsync(EmpresaActual, cancellationToken);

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
    /// <param name="solicitud">Código del plan y ciclo que se desea consultar.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Precio referencial vigente para el propietario de la cuenta.</returns>
    [HttpPost("cotizacion")]
    [RequierePermiso(Permisos.EmpresaEditar)]
    [ProducesResponseType<ApiResponse<CotizacionPlan>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Cotizar(SolicitudCotizacionPlan solicitud, CancellationToken cancellationToken)
    {
        var operationResponse = await cotizaciones.ConsultarAsync(EmpresaActual, UsuarioActual, solicitud, cancellationToken);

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
    /// <param name="solicitud">Plan, ciclo y cupón que se desean consultar.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Desglose referencial sin garantía de disponibilidad ni cobro.</returns>
    [HttpPost("cotizacion-cupon")]
    [RequierePermiso(Permisos.EmpresaEditar)]
    [ProducesResponseType<ApiResponse<CotizacionCupon>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> CotizarCupon(SolicitudCotizacionCupon solicitud, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = SinAlmacenamiento;
        var operationResponse = await cupones.ConsultarAsync(EmpresaActual, UsuarioActual, solicitud, cancellationToken);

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
    /// <param name="solicitud">Plan, ciclo y momento del cambio propuesto.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Desglose referencial sujeto a cambios; no crea una orden ni programa el cambio.</returns>
    [HttpPost("cotizacion-cambio")]
    [RequierePermiso(Permisos.EmpresaEditar)]
    [ProducesResponseType<ApiResponse<CotizacionCambio>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> CotizarCambio(SolicitudCotizacionCambio solicitud, CancellationToken cancellationToken)
    {
        var operationResponse = await cambios.ConsultarAsync(EmpresaActual, UsuarioActual, solicitud, cancellationToken);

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
    /// <param name="solicitud">Plan, ciclo, precio confirmado y clave de idempotencia.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Solicitud registrada o previamente creada con la misma clave y datos.</returns>
    [HttpPost("ordenes")]
    [RequierePermiso(Permisos.EmpresaEditar)]
    [ProducesResponseType<ApiResponse<OrdenContratacionDetalle>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> CrearOrden(SolicitudOrdenContratacion solicitud, CancellationToken cancellationToken)
    {
        var operationResponse = await ordenes.CrearAsync(EmpresaActual, UsuarioActual, solicitud, cancellationToken);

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
    /// <param name="solicitud">Plan, cupón, desglose confirmado y clave de idempotencia.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Orden y reserva promocional, pendientes de contratación.</returns>
    [HttpPost("ordenes/cupon")]
    [RequierePermiso(Permisos.EmpresaEditar)]
    [RequiereReautenticacion]
    [ProducesResponseType<ApiResponse<OrdenCuponDetalle>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> CrearOrdenConCupon(SolicitudOrdenCupon solicitud, CancellationToken cancellationToken)
    {
        var operationResponse = await ordenes.CrearConCuponAsync(EmpresaActual, UsuarioActual, solicitud, cancellationToken);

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
    /// <param name="idPublico">Identificador de la orden.</param>
    /// <param name="solicitud">Aceptación expresa y condiciones completas.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Resultado de la activación.</returns>
    [HttpPost("ordenes/cupon/{idPublico:guid}/aplicar-sin-cobro")]
    [RequierePermiso(Permisos.EmpresaEditar)]
    [RequiereReautenticacion]
    [ProducesResponseType<ApiResponse<bool>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> AplicarCuponSinCobro(Guid idPublico, SolicitudCheckout solicitud, CancellationToken cancellationToken)
    {
        var operationResponse = await ordenes.AplicarCuponSinCobroAsync(EmpresaActual, UsuarioActual, idPublico, solicitud?.AceptaCondiciones == true, solicitud?.Condiciones, cancellationToken);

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
    /// <param name="idPublico">Identificador de la orden.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Resultado de la liberación.</returns>
    [HttpPost("ordenes/cupon/{idPublico:guid}/liberar")]
    [RequierePermiso(Permisos.EmpresaEditar)]
    [RequiereReautenticacion]
    [ProducesResponseType<ApiResponse<bool>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> LiberarCupon(Guid idPublico, CancellationToken cancellationToken)
    {
        var operationResponse = await ordenes.LiberarCuponAsync(EmpresaActual, UsuarioActual, idPublico, cancellationToken);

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
    /// <param name="solicitud">Plan, momento, importe confirmado y clave de idempotencia.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Condiciones propuestas, sujetas a verificación antes del pago.</returns>
    [HttpPost("ordenes/cambio")]
    [RequierePermiso(Permisos.EmpresaEditar)]
    [ProducesResponseType<ApiResponse<OrdenContratacionDetalle>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> CrearOrdenCambio(SolicitudOrdenCambio solicitud, CancellationToken cancellationToken)
    {
        var operationResponse = await ordenes.CrearCambioAsync(EmpresaActual, UsuarioActual, solicitud, cancellationToken);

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
    /// <param name="idPublico">Identificador de la orden de cambio.</param>
    /// <param name="solicitud">Condiciones completas y aceptación expresa.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Resultado de la aceptación.</returns>
    [HttpPost("ordenes/cambio/{idPublico:guid}/aceptar")]
    [RequierePermiso(Permisos.EmpresaEditar)]
    [RequiereReautenticacion]
    [ProducesResponseType<ApiResponse<bool>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> AceptarOrdenCambio(Guid idPublico, SolicitudAceptacionCambio solicitud, CancellationToken cancellationToken)
    {
        var operationResponse = await ordenes.AceptarCambioAsync(EmpresaActual, UsuarioActual, idPublico, solicitud, cancellationToken);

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
    /// <param name="idPublico">Identificador de la orden de cambio.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Resultado del cambio, sin crear un pago.</returns>
    [HttpPost("ordenes/cambio/{idPublico:guid}/aplicar-sin-cobro")]
    [RequierePermiso(Permisos.EmpresaEditar)]
    [RequiereReautenticacion]
    [ProducesResponseType<ApiResponse<bool>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> AplicarCambioSinCobro(Guid idPublico, CancellationToken cancellationToken)
    {
        var operationResponse = await ordenes.AplicarCambioSinCobroAsync(EmpresaActual, UsuarioActual, idPublico, cancellationToken);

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
    /// <param name="numeroPagina">Número de página, empezando en uno.</param>
    /// <param name="tamano">Cantidad de órdenes por página, entre uno y cien.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Órdenes y estados disponibles solo para el propietario de la cuenta.</returns>
    [HttpGet("ordenes")]
    [RequierePermiso(Permisos.EmpresaEditar)]
    [ProducesResponseType<ApiResponse<Pagina<OrdenContratacionResumen>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarOrdenes([FromQuery] int numeroPagina = 1, [FromQuery] int tamano = 20, CancellationToken cancellationToken = default)
    {
        var operationResponse = await ordenes.ListarAsync(EmpresaActual, UsuarioActual, numeroPagina, tamano, cancellationToken);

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
    /// <param name="idPublico">Identificador de la orden comercial.</param>
    /// <param name="solicitud">Teléfono y confirmación expresa de las condiciones devueltas por la orden.</param>
    /// <param name="cancellationToken">Cancela la petición.</param>
    /// <returns>Estado del intento y datos públicos del checkout cuando están disponibles.</returns>
    [HttpPost("ordenes/{idPublico:guid}/checkout")]
    [RequierePermiso(Permisos.EmpresaEditar)]
    [ProducesResponseType<ApiResponse<CheckoutDetalle>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> PrepararCheckout(Guid idPublico, SolicitudCheckout solicitud, CancellationToken cancellationToken)
    {
        var operationResponse = await checkout.PrepararAsync(EmpresaActual, UsuarioActual, idPublico, solicitud, cancellationToken);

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
    /// <param name="idPublico">Identificador de la orden comercial.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Estado del intento; no confirma pago.</returns>
    [HttpGet("ordenes/{idPublico:guid}/checkout")]
    [RequierePermiso(Permisos.EmpresaEditar)]
    [ProducesResponseType<ApiResponse<CheckoutDetalle>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerCheckout(Guid idPublico, CancellationToken cancellationToken)
    {
        var operationResponse = await checkout.ObtenerAsync(EmpresaActual, UsuarioActual, idPublico, cancellationToken);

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
    /// <param name="idPublico">Identificador de la orden comercial.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Constancia y período activado, o indicación de que requiere aplicación posterior.</returns>
    [HttpPost("ordenes/{idPublico:guid}/verificar-pago")]
    [RequierePermiso(Permisos.EmpresaEditar)]
    [ProducesResponseType<ApiResponse<VerificacionPagoDetalle>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> VerificarPago(Guid idPublico, CancellationToken cancellationToken)
    {
        var operationResponse = await checkout.VerificarPagoAsync(EmpresaActual, UsuarioActual, idPublico, cancellationToken);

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
    /// <param name="idPublico">Identificador de la orden propia.</param>
    /// <param name="solicitud">Referencia del proveedor facilitada por soporte.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Pago verificado y su aplicación, cuando el proveedor confirma los datos.</returns>
    [HttpPost("ordenes/{idPublico:guid}/conciliar-pago")]
    [RequierePermiso(Permisos.EmpresaEditar)]
    [RequiereReautenticacion]
    [ProducesResponseType<ApiResponse<VerificacionPagoDetalle>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ConciliarPago(Guid idPublico, SolicitudConciliacionPago solicitud, CancellationToken cancellationToken)
    {
        var operationResponse = await checkout.ConciliarAsync(EmpresaActual, UsuarioActual, idPublico, solicitud, cancellationToken);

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
    /// <param name="idPublico">Identificador de la orden propia.</param>
    /// <param name="solicitud">Token temporal y condiciones aceptadas.</param>
    /// <param name="cancellationToken">Cancela la solicitud; un resultado incierto no se reenvía automáticamente.</param>
    /// <returns>Estado del intento y pago verificado, si corresponde.</returns>
    [HttpPost("ordenes/{idPublico:guid}/cargo-tokenizado")]
    [RequierePermiso(Permisos.EmpresaEditar)]
    [RequiereReautenticacion]
    [EnableRateLimiting(Program.LimiteAutenticacion)]
    [ProducesResponseType<ApiResponse<CargoTokenizadoDetalle>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> CrearCargo(Guid idPublico, SolicitudCargoTokenizado solicitud, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = SinAlmacenamiento;
        var operationResponse = await cargos.CrearAsync(EmpresaActual, UsuarioActual, idPublico, solicitud, cancellationToken);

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
    /// <param name="idPublico">Identificador de la orden propia.</param>
    /// <param name="solicitud">Condiciones de la orden aceptadas por el titular.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Token, transacción, número de orden, comercio, importe, moneda y vencimiento.</returns>
    [HttpPost("ordenes/{idPublico:guid}/izipay/sesion")]
    [RequierePermiso(Permisos.EmpresaEditar)]
    [RequiereReautenticacion]
    [EnableRateLimiting(Program.LimiteAutenticacion)]
    [ProducesResponseType<ApiResponse<SesionCheckoutIzipay>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> PrepararSesionIzipay(Guid idPublico, SolicitudSesionIzipay solicitud, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = SinAlmacenamiento;
        var operationResponse = await izipay.PrepararAsync(EmpresaActual, UsuarioActual, idPublico, solicitud, cancellationToken);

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
    /// <param name="idPublico">Identificador de la orden propia.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>preparando, preparado, resultado-desconocido, pago-registrado o en-revision.</returns>
    [HttpGet("ordenes/{idPublico:guid}/izipay")]
    [RequierePermiso(Permisos.EmpresaEditar)]
    [ProducesResponseType<ApiResponse<EstadoSesionIzipay>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ConsultarIzipay(Guid idPublico, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = SinAlmacenamiento;
        var operationResponse = await izipay.ObtenerAsync(EmpresaActual, UsuarioActual, idPublico, cancellationToken);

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
    /// Continúa, una sola vez, un cargo de prueba que quedó en <c>RequiereAutenticacion</c> (desafío 3DS), con el mismo
    /// token y dispositivo y el resultado de la librería Culqi3DS. Deshabilitado mientras el contrato 3DS no esté
    /// confirmado y configurado. Una respuesta incierta no se reenvía; el pago se confirma consultando el cargo.
    /// </summary>
    /// <param name="idPublico">Identificador de la orden propia.</param>
    /// <param name="solicitud">Token, dispositivo y valores de la autenticación.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Estado del intento y pago verificado, si corresponde.</returns>
    [HttpPost("ordenes/{idPublico:guid}/cargo-tokenizado/autenticacion")]
    [RequierePermiso(Permisos.EmpresaEditar)]
    [RequiereReautenticacion]
    [EnableRateLimiting(Program.LimiteAutenticacion)]
    [ProducesResponseType<ApiResponse<CargoTokenizadoDetalle>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ContinuarCargo(Guid idPublico, SolicitudAutenticacionCargo solicitud, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = SinAlmacenamiento;
        var operationResponse = await cargos.ContinuarAutenticacionAsync(EmpresaActual, UsuarioActual, idPublico, solicitud, cancellationToken);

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
    /// <param name="idPublico">Identificador de la orden propia.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Estado del intento y pago verificado, si corresponde.</returns>
    [HttpGet("ordenes/{idPublico:guid}/cargo-tokenizado")]
    [RequierePermiso(Permisos.EmpresaEditar)]
    [ProducesResponseType<ApiResponse<CargoTokenizadoDetalle>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ConsultarCargo(Guid idPublico, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = SinAlmacenamiento;
        var operationResponse = await cargos.ConsultarAsync(EmpresaActual, UsuarioActual, idPublico, cancellationToken);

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
    /// <param name="idPublico">Identificador de la orden propia.</param>
    /// <param name="formulario">Archivo y condiciones aceptadas por el propietario.</param>
    /// <param name="cancellationToken">Cancela la carga.</param>
    /// <returns>Constancia de recepción pendiente de revisión.</returns>
    [HttpPost("ordenes/{idPublico:guid}/voucher")]
    [LimiteSolicitudVoucher]
    [Consumes("multipart/form-data")]
    [RequierePermiso(Permisos.EmpresaEditar)]
    [RequiereReautenticacion]
    [ProducesResponseType<ApiResponse<VoucherDetalle>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> RegistrarVoucher(Guid idPublico, [FromForm] VoucherTransferenciaFormulario formulario, CancellationToken cancellationToken)
    {
        await using var origen = formulario?.Archivo?.OpenReadStream();
        var carga = new CargaVoucher(origen, formulario?.Archivo?.Length ?? 0, formulario?.DestinoId ?? Guid.Empty, formulario?.AceptaCondiciones ?? false, formulario?.CondicionesJson);
        var operationResponse = await vouchers.RegistrarCargaAsync(EmpresaActual, UsuarioActual, idPublico, carga, cancellationToken);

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
    /// <param name="idPublico">Identificador de la orden.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Estado de revisión sin exponer el archivo ni su ruta privada.</returns>
    [HttpGet("ordenes/{idPublico:guid}/voucher")]
    [RequierePermiso(Permisos.EmpresaEditar)]
    [ProducesResponseType<ApiResponse<VoucherDetalle>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerVoucher(Guid idPublico, CancellationToken cancellationToken)
    {
        var operationResponse = await vouchers.ObtenerAsync(EmpresaActual, UsuarioActual, idPublico, cancellationToken);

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