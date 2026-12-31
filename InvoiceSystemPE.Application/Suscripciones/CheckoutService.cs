using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using System.Diagnostics.CodeAnalysis;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Prepara el checkout de prueba con una reserva persistente previa a la llamada externa.</summary>
[SuppressMessage("SonarAnalyzer.CSharp", "S107", Justification = "Constructor receives cohesive authentication dependencies through dependency injection.")]
public sealed class CheckoutService(IRepositorioEmpresas empresas, IRepositorioSeguridad seguridad, IRepositorioUsuarios usuarios, IRepositorioIntentosPago intentos, IRepositorioPagosVerificados pagos, IRepositorioAplicacionPagos aplicacionPagos, IRepositorioCupones cupones, ICotizacionPlanesService cotizaciones, IOrdenesContratacionService ordenes, IPasarelaOrdenes pasarela, OpcionesCheckout opciones, TimeProvider reloj) : ICheckoutService
{
    /// <inheritdoc />
#pragma warning disable S3776
    public async Task<ApiResponse<CheckoutDetalle>> PrepararAsync(int empresaId, Guid usuarioIdPublico, Guid ordenId, SolicitudCheckout solicitud, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        var telefono = solicitud?.Telefono?.Trim();
        if (ordenId == Guid.Empty || string.IsNullOrWhiteSpace(telefono) || telefono.Length > 20
            || telefono.Count(char.IsAsciiDigit) < 7 || telefono.Skip(telefono[0] == '+' ? 1 : 0).Any(c => !char.IsAsciiDigit(c)))
        {
            return ApiResponse<CheckoutDetalle>.Invalid("telefono", AppResponseMessages.BusinessErrors.Validation076, AppResponseCodes.Messages.BusinessErrors.Validation076);
        }

        var cuenta = await CuentaPropiaAsync(empresaId, usuarioIdPublico, cancellationToken);
        if (cuenta is null)
        {
            return ApiResponse<CheckoutDetalle>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden016, AppResponseCodes.Messages.BusinessErrors.Forbidden016);
        }

        var orden = await intentos.ObtenerOrdenAsync(cuenta.Value, ordenId, cancellationToken);
        if (orden is null)
        {
            return ApiResponse<CheckoutDetalle>.NotFound(AppResponseMessages.BusinessErrors.NotFound018, AppResponseCodes.Messages.BusinessErrors.NotFound018);
        }

        if (orden.PropuestaPersonalizadaId is not null && !ValidadorOrdenPersonalizada.Coincide(orden, usuarioIdPublico, reloj.GetUtcNow().UtcDateTime))
        {
            return ApiResponse<CheckoutDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict030, AppResponseCodes.Messages.BusinessErrors.Conflict030);
        }

        var reservaCupon = await cupones.ObtenerReservaAsync(cuenta.Value, orden.Id, cancellationToken);
        var condiciones = solicitud.Condiciones;
        if (!solicitud.AceptaCondiciones || condiciones is null || !string.Equals(condiciones.CodigoPlan, orden.CodigoPlan, StringComparison.Ordinal)
            || !string.Equals(condiciones.Ciclo.ToString(), orden.Ciclo, StringComparison.Ordinal) || condiciones.Importe != orden.Importe
            || condiciones.MaxEmpresas != orden.MaxEmpresas || condiciones.MaxUsuarios != orden.MaxUsuarios
            || condiciones.MaxComprobantesMes != orden.MaxComprobantesMes || condiciones.PermiteApi != orden.PermiteApi
            || !ValidadorCondicionesCupon.Coincide(orden, reservaCupon, condiciones.Cupon))
        {
            return ApiResponse<CheckoutDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict049, AppResponseCodes.Messages.BusinessErrors.Conflict049);
        }

        var existente = await intentos.ObtenerAsync(orden.Id, cancellationToken);
        if (existente is not null)
        {
            if (existente.Medio != MedioIntentoPago.Orden || existente.AceptadoPor is null || existente.AceptadoEl is null)
            {
                return ApiResponse<CheckoutDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict050, AppResponseCodes.Messages.BusinessErrors.Conflict050);
            }

            return ApiResponse<CheckoutDetalle>.Ok(Mapear(existente), AppResponseMessages.EndpointOperations.SuscripcionPrepararCheckout, AppResponseCodes.Messages.EndpointOperations.SuscripcionPrepararCheckout);
        }

        var minutos = opciones.MinutosVigencia;
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var vence = VencimientoOrden(orden, reservaCupon, minutos);
        if (minutos <= 0 || vence is null || vence <= ahora || orden.Importe <= 0)
        {
            return ApiResponse<CheckoutDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict051, AppResponseCodes.Messages.BusinessErrors.Conflict051);
        }

        if (reservaCupon is not null && (reservaCupon.Estado != EstadoRedencionCupon.Reservada || !reservaCupon.Cupon.Activo))
        {
            return ApiResponse<CheckoutDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict034, AppResponseCodes.Messages.BusinessErrors.Conflict034);
        }

        if (!Enum.TryParse<CicloFacturacion>(orden.Ciclo, out var ciclo) || !Enum.IsDefined(ciclo))
        {
            return ApiResponse<CheckoutDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict052, AppResponseCodes.Messages.BusinessErrors.Conflict052);
        }

        if (orden.PeriodoOrigenId is not null)
        {
            if (orden.CambioAceptadoPor != usuarioIdPublico || orden.CambioAceptadoEl is null)
            {
                return ApiResponse<CheckoutDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict035, AppResponseCodes.Messages.BusinessErrors.Conflict035);
            }

            var detalle = new OrdenContratacionDetalle(orden.IdPublico, orden.CodigoPlan, orden.NombrePlan, ciclo, orden.Importe, orden.CreadoEl, orden.MaxEmpresas, orden.MaxUsuarios, orden.MaxComprobantesMes, orden.PermiteApi, orden.CambioAlFinalizar, orden.InicioPropuesto, orden.FinPropuesto, orden.CreditoPropuesto, orden.CostoPropuesto, orden.CotizacionVenceEl, orden.PrecioPeriodoPropuesto, orden.DescuentoPromocional, orden.PropuestaPersonalizadaId is not null);
            var vigente = await ordenes.AceptarCambioAsync(empresaId, usuarioIdPublico, ordenId, new SolicitudAceptacionCambio(true, detalle), cancellationToken);
            if (!vigente.Status)
            {
                return ApiResponse<CheckoutDetalle>.Conflict(vigente.Message, vigente.MessageCode);
            }
        }
        else if (orden.PropuestaPersonalizadaId is null)
        {
            var cotizacion = await cotizaciones.ConsultarAsync(empresaId, usuarioIdPublico, new SolicitudCotizacionPlan(orden.CodigoPlan, ciclo), cancellationToken);
            if (!cotizacion.Status || cotizacion.Value.ImporteReferencial != orden.Importe + (reservaCupon?.Descuento ?? 0))
            {
                return ApiResponse<CheckoutDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict053, AppResponseCodes.Messages.BusinessErrors.Conflict053);
            }
        }

        if (!pasarela.Disponible())
        {
            return ApiResponse<CheckoutDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict054, AppResponseCodes.Messages.BusinessErrors.Conflict054);
        }

        var usuario = await usuarios.ObtenerPorIdPublicoAsync(usuarioIdPublico, cancellationToken);
        if (usuario is null || !usuario.Activo || string.IsNullOrWhiteSpace(usuario.Correo))
        {
            return ApiResponse<CheckoutDetalle>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden017, AppResponseCodes.Messages.BusinessErrors.Forbidden017);
        }

        var intento = new IntentoPago { OrdenContratacionId = orden.Id, Estado = EstadoIntentoPago.Preparando, ExpiraEl = vence.Value, AceptadoPor = usuarioIdPublico, AceptadoEl = ahora };
        var reserva = await intentos.ReservarAsync(cuenta.Value, intento, cancellationToken);
        if (reserva == ResultadoReservaPago.ExisteOtraOrdenPendiente)
        {
            return ApiResponse<CheckoutDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict055, AppResponseCodes.Messages.BusinessErrors.Conflict055);
        }

        if (reserva == ResultadoReservaPago.ExisteMismaOrden)
        {
            var reservado = await intentos.ObtenerAsync(orden.Id, cancellationToken);
            return reservado is null || reservado.Medio != MedioIntentoPago.Orden
                ? ApiResponse<CheckoutDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict056, AppResponseCodes.Messages.BusinessErrors.Conflict056)
                : ApiResponse<CheckoutDetalle>.Ok(Mapear(reservado), AppResponseMessages.EndpointOperations.SuscripcionPrepararCheckout, AppResponseCodes.Messages.EndpointOperations.SuscripcionPrepararCheckout);
        }

        string referenciaPreparada = null;
        try
        {
            var solicitudPasarela = new SolicitudOrdenPasarela(orden.IdPublico, orden.Importe, usuario.Nombres, $"{usuario.ApellidoPaterno} {usuario.ApellidoMaterno}", usuario.Correo, telefono, intento.ExpiraEl);
            var respuesta = await pasarela.CrearAsync(solicitudPasarela, cancellationToken);
            var centimos = checked((long)(orden.Importe * 100));
#pragma warning disable S1192
            if (respuesta is not null && respuesta.Id?.StartsWith("ord_test_", StringComparison.Ordinal) == true && respuesta.Centimos == centimos && respuesta.Moneda == "PEN" && respuesta.Numero == orden.IdPublico.ToString("N") && respuesta.Estado == "pending")
            {
                referenciaPreparada = respuesta.Id;
            }
#pragma warning restore S1192
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or InvalidOperationException or ArgumentException or OverflowException)
        {
            // No se reenvía: el proveedor pudo crear la orden aunque no se recibiera su respuesta.
            referenciaPreparada = null;
        }

        // Registrar el resultado aunque el navegador se haya desconectado después de la llamada externa.
        intento = await intentos.FinalizarPreparacionAsync(intento.Id, referenciaPreparada, CancellationToken.None);

        return ApiResponse<CheckoutDetalle>.Ok(Mapear(intento), AppResponseMessages.EndpointOperations.SuscripcionPrepararCheckout, AppResponseCodes.Messages.EndpointOperations.SuscripcionPrepararCheckout);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<CheckoutDetalle>> ObtenerAsync(int empresaId, Guid usuarioIdPublico, Guid ordenId, CancellationToken cancellationToken = default)
    {
        var cuenta = await CuentaPropiaAsync(empresaId, usuarioIdPublico, cancellationToken);
        if (cuenta is null)
        {
            return ApiResponse<CheckoutDetalle>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden018, AppResponseCodes.Messages.BusinessErrors.Forbidden018);
        }

        var orden = await intentos.ObtenerOrdenAsync(cuenta.Value, ordenId, cancellationToken);
        var intento = orden is null ? null : await intentos.ObtenerAsync(orden.Id, cancellationToken);

        if (intento is null)
        {
            return ApiResponse<CheckoutDetalle>.NotFound(AppResponseMessages.BusinessErrors.NotFound021, AppResponseCodes.Messages.BusinessErrors.NotFound021);
        }

        if (intento.Medio != MedioIntentoPago.Orden || intento.AceptadoPor is null || intento.AceptadoEl is null)
        {
            return ApiResponse<CheckoutDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict050, AppResponseCodes.Messages.BusinessErrors.Conflict050);
        }

        return ApiResponse<CheckoutDetalle>.Ok(Mapear(intento), AppResponseMessages.EndpointOperations.SuscripcionObtenerCheckout, AppResponseCodes.Messages.EndpointOperations.SuscripcionObtenerCheckout);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<VerificacionPagoDetalle>> VerificarPagoAsync(int empresaId, Guid usuarioIdPublico, Guid ordenId, CancellationToken cancellationToken = default)
    {
        var cuenta = await CuentaPropiaAsync(empresaId, usuarioIdPublico, cancellationToken);
        if (cuenta is null)
        {
            return ApiResponse<VerificacionPagoDetalle>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden019, AppResponseCodes.Messages.BusinessErrors.Forbidden019);
        }

        var orden = await intentos.ObtenerOrdenAsync(cuenta.Value, ordenId, cancellationToken);
        var intento = orden is null ? null : await intentos.ObtenerAsync(orden.Id, cancellationToken);
        return (await VerificarIntentoAsync(cuenta.Value, orden, intento, cancellationToken)).WithSuccessMessage(AppResponseMessages.EndpointOperations.SuscripcionVerificarPago, AppResponseCodes.Messages.EndpointOperations.SuscripcionVerificarPago);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<VerificacionPagoDetalle>> VerificarReferenciaProveedorAsync(string referencia, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(referencia) || !referencia.StartsWith("ord_test_", StringComparison.Ordinal) || referencia.Length > 100 || referencia.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_'))
        {
            return ApiResponse<VerificacionPagoDetalle>.Invalid("referencia", AppResponseMessages.BusinessErrors.Validation077, AppResponseCodes.Messages.BusinessErrors.Validation077);
        }

        var intento = await intentos.ObtenerPorReferenciaAsync(referencia, cancellationToken);
        if (intento?.Orden is null)
        {
            return ApiResponse<VerificacionPagoDetalle>.NotFound(AppResponseMessages.BusinessErrors.NotFound022, AppResponseCodes.Messages.BusinessErrors.NotFound022);
        }

        return await VerificarIntentoAsync(intento.Orden.CuentaId, intento.Orden, intento, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> ProcesarOrdenConsultadaAsync(OrdenPasarela ordenProveedor, CancellationToken cancellationToken = default)
    {
        if (ordenProveedor is null || string.IsNullOrWhiteSpace(ordenProveedor.Id) || !ordenProveedor.Id.StartsWith("ord_test_", StringComparison.Ordinal)
            || ordenProveedor.Id.Length > 100 || ordenProveedor.Id.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_')
            || !Guid.TryParseExact(ordenProveedor.Numero, "N", out var ordenId) || ordenProveedor.Moneda != "PEN"
            || ordenProveedor.Estado is not ("pending" or "paid"))
        {
            return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict057, AppResponseCodes.Messages.BusinessErrors.Conflict057);
        }

        var intento = await intentos.ObtenerPorOrdenPublicaAsync(ordenId, cancellationToken);
        if (intento?.Orden is null || intento.Medio != MedioIntentoPago.Orden || ordenProveedor.Numero != intento.Orden.IdPublico.ToString("N") || ordenProveedor.Centimos != checked((long)(intento.Orden.Importe * 100)))
        {
            return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict058, AppResponseCodes.Messages.BusinessErrors.Conflict058);
        }

        if (intento.Estado is EstadoIntentoPago.ResultadoDesconocido or EstadoIntentoPago.Preparando && intento.ReferenciaProveedor is null)
        {
            if (!await intentos.VincularReferenciaConciliadaAsync(intento.Id, ordenProveedor.Id, cancellationToken))
            {
                return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict059, AppResponseCodes.Messages.BusinessErrors.Conflict059);
            }
        }
        else if (intento.Estado != EstadoIntentoPago.Preparado || intento.ReferenciaProveedor != ordenProveedor.Id)
        {
            return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict060, AppResponseCodes.Messages.BusinessErrors.Conflict060);
        }

        if (ordenProveedor.Estado == "pending")
        {
            return ApiResponse<bool>.Ok(false);
        }

        var pago = await VerificarReferenciaProveedorAsync(ordenProveedor.Id, cancellationToken);
        return pago.Status ? ApiResponse<bool>.Ok(true) : ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict061, AppResponseCodes.Messages.BusinessErrors.Conflict061);
    }

    private async Task<ApiResponse<VerificacionPagoDetalle>> VerificarIntentoAsync(int cuentaId, OrdenContratacion orden, IntentoPago intento, CancellationToken cancellationToken)
    {
        if (intento is null || intento.Medio != MedioIntentoPago.Orden || intento.Estado != EstadoIntentoPago.Preparado || string.IsNullOrWhiteSpace(intento.ReferenciaProveedor))
        {
            return ApiResponse<VerificacionPagoDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict062, AppResponseCodes.Messages.BusinessErrors.Conflict062);
        }

        var previo = await pagos.ObtenerAsync(intento.Id, cancellationToken);
        if (previo is not null)
        {
            return ApiResponse<VerificacionPagoDetalle>.Ok(await AplicarYMapearAsync(cuentaId, previo, cancellationToken));
        }

        if (!pasarela.Disponible())
        {
            return ApiResponse<VerificacionPagoDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict063, AppResponseCodes.Messages.BusinessErrors.Conflict063);
        }

        OrdenPasarela respuesta;
        try
        {
            respuesta = await pasarela.ConsultarAsync(intento.ReferenciaProveedor, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or InvalidOperationException or ArgumentException)
        {
            return ApiResponse<VerificacionPagoDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict064, AppResponseCodes.Messages.BusinessErrors.Conflict064);
        }

        var centimos = checked((long)(orden.Importe * 100));
        if (respuesta is null || respuesta.Id != intento.ReferenciaProveedor || respuesta.Numero != orden.IdPublico.ToString("N") || respuesta.Centimos != centimos || respuesta.Moneda != "PEN")
        {
            return ApiResponse<VerificacionPagoDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict065, AppResponseCodes.Messages.BusinessErrors.Conflict065);
        }

        if (respuesta.Estado != "paid")
        {
            return ApiResponse<VerificacionPagoDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict066, AppResponseCodes.Messages.BusinessErrors.Conflict066);
        }

        var pago = new PagoVerificado { IntentoPagoId = intento.Id, ReferenciaProveedor = respuesta.Id, Importe = orden.Importe, Moneda = respuesta.Moneda, VerificadoEl = reloj.GetUtcNow().UtcDateTime };
        var registrado = await pagos.RegistrarAsync(pago, cancellationToken);

        return ApiResponse<VerificacionPagoDetalle>.Ok(await AplicarYMapearAsync(cuentaId, registrado, cancellationToken));
    }

    /// <inheritdoc />
#pragma warning disable S3776
    public async Task<ApiResponse<VerificacionPagoDetalle>> ConciliarAsync(int empresaId, Guid usuarioIdPublico, Guid ordenId, SolicitudConciliacionPago solicitud, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        var referencia = solicitud?.ReferenciaProveedor?.Trim();
        if (string.IsNullOrWhiteSpace(referencia) || referencia.Length > 100 || !referencia.StartsWith("ord_test_", StringComparison.Ordinal) || referencia.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_'))
        {
            return ApiResponse<VerificacionPagoDetalle>.Invalid("referenciaProveedor", AppResponseMessages.BusinessErrors.Validation078, AppResponseCodes.Messages.BusinessErrors.Validation078);
        }

        var cuenta = await CuentaPropiaAsync(empresaId, usuarioIdPublico, cancellationToken);
        if (cuenta is null)
        {
            return ApiResponse<VerificacionPagoDetalle>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden020, AppResponseCodes.Messages.BusinessErrors.Forbidden020);
        }

        var orden = await intentos.ObtenerOrdenAsync(cuenta.Value, ordenId, cancellationToken);
        var intento = orden is null ? null : await intentos.ObtenerAsync(orden.Id, cancellationToken);
        if (intento is null)
        {
            return ApiResponse<VerificacionPagoDetalle>.NotFound(AppResponseMessages.BusinessErrors.NotFound021, AppResponseCodes.Messages.BusinessErrors.NotFound021);
        }

        if (intento.Medio != MedioIntentoPago.Orden)
        {
            return ApiResponse<VerificacionPagoDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict067, AppResponseCodes.Messages.BusinessErrors.Conflict067);
        }

        if (intento.Estado == EstadoIntentoPago.Preparado && intento.ReferenciaProveedor == referencia)
        {
            return (await VerificarPagoAsync(empresaId, usuarioIdPublico, ordenId, cancellationToken)).WithSuccessMessage(AppResponseMessages.EndpointOperations.SuscripcionConciliarPago, AppResponseCodes.Messages.EndpointOperations.SuscripcionConciliarPago);
        }

        if (intento.Estado != EstadoIntentoPago.ResultadoDesconocido || intento.ReferenciaProveedor is not null || !pasarela.Disponible())
        {
            return ApiResponse<VerificacionPagoDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict068, AppResponseCodes.Messages.BusinessErrors.Conflict068);
        }

        OrdenPasarela respuesta;
        try
        {
            respuesta = await pasarela.ConsultarAsync(referencia, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or InvalidOperationException or ArgumentException)
        {
            return ApiResponse<VerificacionPagoDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict069, AppResponseCodes.Messages.BusinessErrors.Conflict069);
        }

        if (respuesta is null || respuesta.Id != referencia || respuesta.Numero != orden.IdPublico.ToString("N") || respuesta.Centimos != checked((long)(orden.Importe * 100)) || respuesta.Moneda != "PEN" || respuesta.Estado != "paid")
        {
            return ApiResponse<VerificacionPagoDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict070, AppResponseCodes.Messages.BusinessErrors.Conflict070);
        }

        if (!await intentos.VincularReferenciaConciliadaAsync(intento.Id, referencia, cancellationToken))
        {
            return ApiResponse<VerificacionPagoDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict071, AppResponseCodes.Messages.BusinessErrors.Conflict071);
        }

        return (await VerificarPagoAsync(empresaId, usuarioIdPublico, ordenId, cancellationToken)).WithSuccessMessage(AppResponseMessages.EndpointOperations.SuscripcionConciliarPago, AppResponseCodes.Messages.EndpointOperations.SuscripcionConciliarPago);
    }

    private async Task<int?> CuentaPropiaAsync(int empresaId, Guid usuarioIdPublico, CancellationToken cancellationToken)
    {
        if (!await empresas.EsPropietarioAsync(empresaId, usuarioIdPublico, cancellationToken))
        {
            return null;
        }

        return await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken);
    }

    private CheckoutDetalle Mapear(IntentoPago intento)
    {
        var clavePublica = intento.Estado == EstadoIntentoPago.Preparado ? pasarela.ClavePublica() : null;

        return new CheckoutDetalle(intento.IdPublico, intento.Estado, intento.ReferenciaProveedor, clavePublica, intento.ExpiraEl);
    }

    private async Task<VerificacionPagoDetalle> AplicarYMapearAsync(int cuentaId, PagoVerificado pago, CancellationToken cancellationToken)
    {
        var periodo = await aplicacionPagos.AplicarDesdePruebaAsync(cuentaId, pago.Id, reloj.GetUtcNow().UtcDateTime, cancellationToken)
            ?? await aplicacionPagos.AplicarCambioAsync(cuentaId, pago.Id, reloj.GetUtcNow().UtcDateTime, cancellationToken);

        return new VerificacionPagoDetalle(pago.IdPublico, pago.Importe, pago.Moneda, pago.VerificadoEl, periodo is null, periodo?.Inicio, periodo?.Fin, pago.RevisionRequerida, pago.CentimosDevueltos / 100m, pago.DisputaDetectada, pago.ReversionDetectada);
    }

    /// <summary>
    /// Hasta cuándo se puede pagar la orden: la reserva del cupón, la cotización (cambio de plan) o, si no, los minutos
    /// de vigencia desde que se creó.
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