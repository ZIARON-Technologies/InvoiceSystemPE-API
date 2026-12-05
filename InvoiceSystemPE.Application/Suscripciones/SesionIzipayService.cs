using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>
/// Prepara sesiones de prueba de Izipay para órdenes iniciales, con cupón, cambios de plan aceptados y propuestas
/// personalizadas, con las mismas comprobaciones del checkout. No acredita pagos: eso solo ocurre al procesar una
/// notificación firmada (<see cref="ProcesadorNotificacionesIzipay"/>).
/// </summary>
[SuppressMessage("SonarAnalyzer.CSharp", "S107", Justification = "Constructor receives cohesive authentication dependencies through dependency injection.")]
public sealed class SesionIzipayService(IRepositorioEmpresas empresas, IRepositorioSeguridad seguridad, IRepositorioIntentosPago intentos, IRepositorioCupones cupones, ICotizacionPlanesService cotizaciones, IOrdenesContratacionService ordenes, IPasarelaSesionIzipay pasarela, OpcionesCheckout opcionesOrden, OpcionesCheckoutIzipay opcionesSesion, TimeProvider reloj, IRepositorioPagosVerificados pagos = null, IRegistroAuditoria auditoria = null)
{
    /// <summary>Reserva la correlación antes de solicitar el token de un solo uso.</summary>
    /// <param name="empresaId">Empresa activa.</param>
    /// <param name="usuarioId">Usuario del token (debe ser el propietario de la cuenta).</param>
    /// <param name="ordenId">Orden de contratación.</param>
    /// <param name="solicitud">Condiciones aceptadas.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>El token efímero y la correlación; nunca se guarda el token.</returns>
#pragma warning disable S3776 // Las comprobaciones replican las del checkout, una tras otra.
    public async Task<Resultado<SesionCheckoutIzipay>> PrepararAsync(int empresaId, Guid usuarioId, Guid ordenId, SolicitudSesionIzipay solicitud, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (ordenId == Guid.Empty || solicitud is not { AceptaCondiciones: true, Condiciones: not null })
        {
            return Resultado<SesionCheckoutIzipay>.Invalido("condiciones", "Revisa y acepta las condiciones de la orden.");
        }

        if (!await empresas.EsPropietarioAsync(empresaId, usuarioId, cancellationToken))
        {
            return Resultado<SesionCheckoutIzipay>.Prohibido("Solo el propietario de la cuenta puede preparar el pago.");
        }

        var cuentaId = await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken);
        var orden = cuentaId is null ? null : await intentos.ObtenerOrdenAsync(cuentaId.Value, ordenId, cancellationToken);
        if (orden is null)
        {
            return Resultado<SesionCheckoutIzipay>.NoEncontrado("No encontramos la orden de contratación.");
        }

        var ahora = reloj.GetUtcNow().UtcDateTime;
        if (orden.PropuestaPersonalizadaId is not null && !ValidadorOrdenPersonalizada.Coincide(orden, usuarioId, ahora))
        {
            return Resultado<SesionCheckoutIzipay>.Conflicto("La propuesta personalizada ya no está vigente o sus condiciones cambiaron.");
        }

        var reservaCupon = await cupones.ObtenerReservaAsync(cuentaId.Value, orden.Id, cancellationToken);
        var condiciones = solicitud.Condiciones;
        if (!Enum.TryParse<CicloFacturacion>(orden.Ciclo, out var ciclo) || !Enum.IsDefined(ciclo) || condiciones.CodigoPlan != orden.CodigoPlan || condiciones.Ciclo != ciclo
            || condiciones.Importe != orden.Importe || condiciones.MaxEmpresas != orden.MaxEmpresas || condiciones.MaxUsuarios != orden.MaxUsuarios
            || condiciones.MaxComprobantesMes != orden.MaxComprobantesMes || condiciones.PermiteApi != orden.PermiteApi || !ValidadorCondicionesCupon.Coincide(orden, reservaCupon, condiciones.Cupon))
        {
            return Resultado<SesionCheckoutIzipay>.Conflicto("Las condiciones de la orden cambiaron. Revísalas nuevamente.");
        }

        if (reservaCupon is not null && (reservaCupon.Estado != EstadoRedencionCupon.Reservada || !reservaCupon.Cupon.Activo))
        {
            return Resultado<SesionCheckoutIzipay>.Conflicto("La reserva del cupón ya no está disponible.");
        }

        var datosPublicos = pasarela.Disponible() ? pasarela.DatosPublicos() : null;
        if (opcionesOrden.MinutosVigencia is <= 0 or > 525600 || opcionesSesion.MinutosSesion is <= 0 or > 15 || string.IsNullOrWhiteSpace(datosPublicos?.CodigoComercio))
        {
            return Resultado<SesionCheckoutIzipay>.Conflicto("La sesión de prueba todavía no está configurada.");
        }

        var venceOrden = VencimientoOrden(orden, reservaCupon, opcionesOrden.MinutosVigencia);
        if (venceOrden is null || venceOrden <= ahora || orden.Importe <= 0)
        {
            return Resultado<SesionCheckoutIzipay>.Conflicto("La solicitud venció. Consulta el plan nuevamente.");
        }

        if (orden.PeriodoOrigenId is not null)
        {
            // Cambio de plan: debe estar aceptado por el mismo titular y seguir vigente (período, precio y crédito).
            if (orden.CambioAceptadoPor != usuarioId || orden.CambioAceptadoEl is null)
            {
                return Resultado<SesionCheckoutIzipay>.Conflicto("Acepta primero las condiciones completas del cambio de plan.");
            }

            var detalle = new OrdenContratacionDetalle(orden.IdPublico, orden.CodigoPlan, orden.NombrePlan, ciclo, orden.Importe, orden.CreadoEl, orden.MaxEmpresas, orden.MaxUsuarios, orden.MaxComprobantesMes, orden.PermiteApi, orden.CambioAlFinalizar, orden.InicioPropuesto, orden.FinPropuesto, orden.CreditoPropuesto, orden.CostoPropuesto, orden.CotizacionVenceEl, orden.PrecioPeriodoPropuesto, orden.DescuentoPromocional);
            var vigente = await ordenes.AceptarCambioAsync(empresaId, usuarioId, ordenId, new SolicitudAceptacionCambio(true, detalle), cancellationToken);
            if (!vigente.Exito)
            {
                return Resultado<SesionCheckoutIzipay>.Conflicto(vigente.Mensaje);
            }
        }
        else if (orden.PropuestaPersonalizadaId is null)
        {
            var cotizacion = await cotizaciones.ConsultarAsync(empresaId, usuarioId, new SolicitudCotizacionPlan(orden.CodigoPlan, ciclo), cancellationToken);
            if (!cotizacion.Exito || cotizacion.Valor.ImporteReferencial != orden.Importe + (reservaCupon?.Descuento ?? 0))
            {
                return Resultado<SesionCheckoutIzipay>.Conflicto("El plan, su precio o la vigencia cambiaron. Consulta nuevamente.");
            }
        }

        var transaccion = Guid.NewGuid().ToString("N");
        var numero = "I" + Convert.ToHexString(RandomNumberGenerator.GetBytes(7));
        var venceSesion = new[] { venceOrden.Value, ahora.AddMinutes(opcionesSesion.MinutosSesion) }.Min();
        var intento = new IntentoPago { OrdenContratacionId = orden.Id, Medio = MedioIntentoPago.Izipay, Estado = EstadoIntentoPago.Preparando, ExpiraEl = venceOrden.Value, AceptadoPor = usuarioId, AceptadoEl = ahora, SesionIzipay = new SesionIzipay { Transaccion = transaccion, NumeroOrden = numero, ExpiraEl = venceSesion } };
        var reserva = await intentos.ReservarAsync(cuentaId.Value, intento, cancellationToken);
        if (reserva != ResultadoReservaPago.Creada)
        {
            return Resultado<SesionCheckoutIzipay>.Conflicto("Ya existe un intento o las condiciones cambiaron. Consulta el estado antes de continuar.");
        }

        string token = null;
        try
        {
            token = await pasarela.GenerarAsync(transaccion, numero, orden.Importe, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or InvalidOperationException or ArgumentException)
        {
            // La respuesta pudo perderse; la reserva se conserva para conciliación.
        }

        var recibida = !string.IsNullOrWhiteSpace(token) && reloj.GetUtcNow().UtcDateTime < venceSesion;
        var finalizada = await intentos.FinalizarSesionIzipayAsync(intento.Id, transaccion, recibida, CancellationToken.None);
        if (!recibida || !finalizada)
        {
            return Resultado<SesionCheckoutIzipay>.Conflicto("No se pudo confirmar la preparación. Consulta el intento antes de volver a pagar.");
        }

        if (auditoria is not null)
        {
            await auditoria.RegistrarAsync(new Auditoria { CuentaId = cuentaId, EmpresaId = empresaId, Accion = Common.Seguridad.AccionesAuditoria.SesionIzipayPreparada, Entidad = nameof(SesionIzipay), EntidadId = transaccion, Detalle = System.Text.Json.JsonSerializer.Serialize(new { Orden = orden.IdPublico, orden.Importe }) }, CancellationToken.None);
        }

        return Resultado<SesionCheckoutIzipay>.Ok(new SesionCheckoutIzipay
        {
            Token = token,
            Transaccion = transaccion,
            NumeroOrden = numero,
            ExpiraEl = venceSesion,
            CodigoComercio = datosPublicos.CodigoComercio,
            Importe = orden.Importe,
            Moneda = "PEN",
            ClaveRsa = datosPublicos.ClaveRsa,
            UrlNotificacion = datosPublicos.UrlNotificacion
        });
    }

    /// <summary>Consulta el intento Izipay de una orden propia. No consulta al proveedor ni entrega el token.</summary>
    /// <param name="empresaId">Empresa activa.</param>
    /// <param name="usuarioId">Usuario del token (debe ser el propietario).</param>
    /// <param name="ordenId">Orden de contratación.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>El estado del intento.</returns>
    public async Task<Resultado<EstadoSesionIzipay>> ObtenerAsync(int empresaId, Guid usuarioId, Guid ordenId, CancellationToken cancellationToken = default)
    {
        if (!await empresas.EsPropietarioAsync(empresaId, usuarioId, cancellationToken))
        {
            return Resultado<EstadoSesionIzipay>.Prohibido("Solo el propietario de la cuenta puede consultar el pago.");
        }

        var cuentaId = await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken);
        var orden = cuentaId is null ? null : await intentos.ObtenerOrdenAsync(cuentaId.Value, ordenId, cancellationToken);
        var intento = orden is null ? null : await intentos.ObtenerAsync(orden.Id, cancellationToken);
        var sesion = intento?.SesionIzipay?.Transaccion is null ? null : (await intentos.ObtenerPorTransaccionIzipayAsync(intento.SesionIzipay.Transaccion, cancellationToken))?.SesionIzipay;
        if (intento is null || intento.Medio != MedioIntentoPago.Izipay || sesion is null)
        {
            return Resultado<EstadoSesionIzipay>.NoEncontrado("No encontramos un pago con Izipay para esta orden.");
        }

        var pago = pagos is null ? null : await pagos.ObtenerAsync(intento.Id, cancellationToken);
        var estado = pago switch
        {
            { RevisionRequerida: true } => "en-revision",
            not null => "pago-registrado",
            _ => intento.Estado switch
            {
                EstadoIntentoPago.Preparando => "preparando",
                EstadoIntentoPago.Preparado => "preparado",
                EstadoIntentoPago.CerradoSinPago => "cerrado-sin-pago",
                _ => "resultado-desconocido"
            }
        };

        return Resultado<EstadoSesionIzipay>.Ok(new EstadoSesionIzipay(estado, sesion.Transaccion, sesion.NumeroOrden, sesion.ExpiraEl, pago is not null, pago?.RevisionRequerida == true));
    }

    /// <summary>
    /// Hasta cuándo se puede pagar la orden: la reserva del cupón, la cotización (cambio de plan) o, si no, los minutos
    /// de vigencia desde que se creó (o la propuesta personalizada, si vence antes).
    /// </summary>
    /// <param name="orden">Orden de contratación.</param>
    /// <param name="reservaCupon">Reserva del cupón aplicado (puede ser null).</param>
    /// <param name="minutosVigencia">Minutos de vigencia de una orden nueva.</param>
    /// <returns>La fecha UTC de vencimiento, o null si no tiene.</returns>
    private static DateTime? VencimientoOrden(OrdenContratacion orden, RedencionCupon reservaCupon, int minutosVigencia)
    {
        if (reservaCupon is not null)
        {
            return reservaCupon.ReservaVenceEl;
        }

        if (orden.PeriodoOrigenId is null)
        {
            var vencimiento = orden.CreadoEl.AddMinutes(minutosVigencia);
            return orden.PropuestaPersonalizada is { } propuesta && propuesta.VenceEl < vencimiento ? propuesta.VenceEl : vencimiento;
        }

        return orden.CotizacionVenceEl;
    }
}