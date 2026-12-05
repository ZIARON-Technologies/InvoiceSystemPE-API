using InvoiceSystemPE.Application.Comun;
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
    public async Task<Resultado<CheckoutDetalle>> PrepararAsync(int empresaId, Guid usuarioIdPublico, Guid ordenId, SolicitudCheckout solicitud, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        var telefono = solicitud?.Telefono?.Trim();
        if (ordenId == Guid.Empty || string.IsNullOrWhiteSpace(telefono) || telefono.Length > 20
            || telefono.Count(char.IsAsciiDigit) < 7 || telefono.Skip(telefono[0] == '+' ? 1 : 0).Any(c => !char.IsAsciiDigit(c)))
        {
            return Resultado<CheckoutDetalle>.Invalido("telefono", "Ingresa un número de contacto válido para el pago.");
        }

        var cuenta = await CuentaPropiaAsync(empresaId, usuarioIdPublico, cancellationToken);
        if (cuenta is null)
        {
            return Resultado<CheckoutDetalle>.Prohibido("Solo el propietario de la cuenta puede gestionar el pago.");
        }

        var orden = await intentos.ObtenerOrdenAsync(cuenta.Value, ordenId, cancellationToken);
        if (orden is null)
        {
            return Resultado<CheckoutDetalle>.NoEncontrado("No encontramos la orden de contratación.");
        }

        if (orden.PropuestaPersonalizadaId is not null && !ValidadorOrdenPersonalizada.Coincide(orden, usuarioIdPublico, reloj.GetUtcNow().UtcDateTime))
        {
            return Resultado<CheckoutDetalle>.Conflicto("La propuesta personalizada ya no está vigente o sus condiciones cambiaron.");
        }

        var reservaCupon = await cupones.ObtenerReservaAsync(cuenta.Value, orden.Id, cancellationToken);
        var condiciones = solicitud.Condiciones;
        if (!solicitud.AceptaCondiciones || condiciones is null || !string.Equals(condiciones.CodigoPlan, orden.CodigoPlan, StringComparison.Ordinal)
            || !string.Equals(condiciones.Ciclo.ToString(), orden.Ciclo, StringComparison.Ordinal) || condiciones.Importe != orden.Importe
            || condiciones.MaxEmpresas != orden.MaxEmpresas || condiciones.MaxUsuarios != orden.MaxUsuarios
            || condiciones.MaxComprobantesMes != orden.MaxComprobantesMes || condiciones.PermiteApi != orden.PermiteApi
            || !ValidadorCondicionesCupon.Coincide(orden, reservaCupon, condiciones.Cupon))
        {
            return Resultado<CheckoutDetalle>.Conflicto("Revisa y confirma las condiciones actuales de la orden antes de continuar.");
        }

        var existente = await intentos.ObtenerAsync(orden.Id, cancellationToken);
        if (existente is not null)
        {
            if (existente.Medio != MedioIntentoPago.Orden || existente.AceptadoPor is null || existente.AceptadoEl is null)
            {
                return Resultado<CheckoutDetalle>.Conflicto("Este intento requiere conciliación antes de continuar.");
            }

            return Resultado<CheckoutDetalle>.Ok(Mapear(existente));
        }

        var minutos = opciones.MinutosVigencia;
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var vence = VencimientoOrden(orden, reservaCupon, minutos);
        if (minutos <= 0 || vence is null || vence <= ahora || orden.Importe <= 0)
        {
            return Resultado<CheckoutDetalle>.Conflicto("La solicitud venció o no está configurada su vigencia. Consulta el plan nuevamente.");
        }

        if (reservaCupon is not null && (reservaCupon.Estado != EstadoRedencionCupon.Reservada || !reservaCupon.Cupon.Activo))
        {
            return Resultado<CheckoutDetalle>.Conflicto("La reserva del cupón ya no está disponible.");
        }

        if (!Enum.TryParse<CicloFacturacion>(orden.Ciclo, out var ciclo) || !Enum.IsDefined(ciclo))
        {
            return Resultado<CheckoutDetalle>.Conflicto("El ciclo de la orden no es válido.");
        }

        if (orden.PeriodoOrigenId is not null)
        {
            if (orden.CambioAceptadoPor != usuarioIdPublico || orden.CambioAceptadoEl is null)
            {
                return Resultado<CheckoutDetalle>.Conflicto("Acepta primero las condiciones completas del cambio de plan.");
            }

            var detalle = new OrdenContratacionDetalle(orden.IdPublico, orden.CodigoPlan, orden.NombrePlan, ciclo, orden.Importe, orden.CreadoEl, orden.MaxEmpresas, orden.MaxUsuarios, orden.MaxComprobantesMes, orden.PermiteApi, orden.CambioAlFinalizar, orden.InicioPropuesto, orden.FinPropuesto, orden.CreditoPropuesto, orden.CostoPropuesto, orden.CotizacionVenceEl, orden.PrecioPeriodoPropuesto, orden.DescuentoPromocional);
            var vigente = await ordenes.AceptarCambioAsync(empresaId, usuarioIdPublico, ordenId, new SolicitudAceptacionCambio(true, detalle), cancellationToken);
            if (!vigente.Exito)
            {
                return Resultado<CheckoutDetalle>.Conflicto(vigente.Mensaje);
            }
        }
        else if (orden.PropuestaPersonalizadaId is null)
        {
            var cotizacion = await cotizaciones.ConsultarAsync(empresaId, usuarioIdPublico, new SolicitudCotizacionPlan(orden.CodigoPlan, ciclo), cancellationToken);
            if (!cotizacion.Exito || cotizacion.Valor.ImporteReferencial != orden.Importe + (reservaCupon?.Descuento ?? 0))
            {
                return Resultado<CheckoutDetalle>.Conflicto("El plan o su precio cambió. Consulta nuevamente antes de continuar.");
            }
        }

        if (!pasarela.Disponible())
        {
            return Resultado<CheckoutDetalle>.Conflicto("El pago de prueba todavía no está configurado.");
        }

        var usuario = await usuarios.ObtenerPorIdPublicoAsync(usuarioIdPublico, cancellationToken);
        if (usuario is null || !usuario.Activo || string.IsNullOrWhiteSpace(usuario.Correo))
        {
            return Resultado<CheckoutDetalle>.Prohibido("No encontramos un titular activo para preparar el pago.");
        }

        var intento = new IntentoPago { OrdenContratacionId = orden.Id, Estado = EstadoIntentoPago.Preparando, ExpiraEl = vence.Value, AceptadoPor = usuarioIdPublico, AceptadoEl = ahora };
        var reserva = await intentos.ReservarAsync(cuenta.Value, intento, cancellationToken);
        if (reserva == ResultadoReservaPago.ExisteOtraOrdenPendiente)
        {
            return Resultado<CheckoutDetalle>.Conflicto("Hay otro pago pendiente o el plan de la cuenta cambió. Consulta tus órdenes antes de continuar.");
        }

        if (reserva == ResultadoReservaPago.ExisteMismaOrden)
        {
            var reservado = await intentos.ObtenerAsync(orden.Id, cancellationToken);
            return reservado is null || reservado.Medio != MedioIntentoPago.Orden
                ? Resultado<CheckoutDetalle>.Conflicto("La orden ya tiene un intento de otro medio de pago.")
                : Resultado<CheckoutDetalle>.Ok(Mapear(reservado));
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

        return Resultado<CheckoutDetalle>.Ok(Mapear(intento));
    }

    /// <inheritdoc />
    public async Task<Resultado<CheckoutDetalle>> ObtenerAsync(int empresaId, Guid usuarioIdPublico, Guid ordenId, CancellationToken cancellationToken = default)
    {
        var cuenta = await CuentaPropiaAsync(empresaId, usuarioIdPublico, cancellationToken);
        if (cuenta is null)
        {
            return Resultado<CheckoutDetalle>.Prohibido("Solo el propietario de la cuenta puede consultar el pago.");
        }

        var orden = await intentos.ObtenerOrdenAsync(cuenta.Value, ordenId, cancellationToken);
        var intento = orden is null ? null : await intentos.ObtenerAsync(orden.Id, cancellationToken);

        if (intento is null)
        {
            return Resultado<CheckoutDetalle>.NoEncontrado("No encontramos un intento de pago para esta orden.");
        }

        if (intento.Medio != MedioIntentoPago.Orden || intento.AceptadoPor is null || intento.AceptadoEl is null)
        {
            return Resultado<CheckoutDetalle>.Conflicto("Este intento requiere conciliación antes de continuar.");
        }

        return Resultado<CheckoutDetalle>.Ok(Mapear(intento));
    }

    /// <inheritdoc />
    public async Task<Resultado<VerificacionPagoDetalle>> VerificarPagoAsync(int empresaId, Guid usuarioIdPublico, Guid ordenId, CancellationToken cancellationToken = default)
    {
        var cuenta = await CuentaPropiaAsync(empresaId, usuarioIdPublico, cancellationToken);
        if (cuenta is null)
        {
            return Resultado<VerificacionPagoDetalle>.Prohibido("Solo el propietario de la cuenta puede verificar el pago.");
        }

        var orden = await intentos.ObtenerOrdenAsync(cuenta.Value, ordenId, cancellationToken);
        var intento = orden is null ? null : await intentos.ObtenerAsync(orden.Id, cancellationToken);
        return await VerificarIntentoAsync(cuenta.Value, orden, intento, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Resultado<VerificacionPagoDetalle>> VerificarReferenciaProveedorAsync(string referencia, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(referencia) || !referencia.StartsWith("ord_test_", StringComparison.Ordinal) || referencia.Length > 100 || referencia.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_'))
        {
            return Resultado<VerificacionPagoDetalle>.Invalido("referencia", "La referencia de prueba no es válida.");
        }

        var intento = await intentos.ObtenerPorReferenciaAsync(referencia, cancellationToken);
        if (intento?.Orden is null)
        {
            return Resultado<VerificacionPagoDetalle>.NoEncontrado("No encontramos un intento para esta referencia.");
        }

        return await VerificarIntentoAsync(intento.Orden.CuentaId, intento.Orden, intento, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Resultado<bool>> ProcesarOrdenConsultadaAsync(OrdenPasarela ordenProveedor, CancellationToken cancellationToken = default)
    {
        if (ordenProveedor is null || string.IsNullOrWhiteSpace(ordenProveedor.Id) || !ordenProveedor.Id.StartsWith("ord_test_", StringComparison.Ordinal)
            || ordenProveedor.Id.Length > 100 || ordenProveedor.Id.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_')
            || !Guid.TryParseExact(ordenProveedor.Numero, "N", out var ordenId) || ordenProveedor.Moneda != "PEN"
            || ordenProveedor.Estado is not ("pending" or "paid"))
        {
            return Resultado<bool>.Conflicto("La orden consultada requiere conciliación.");
        }

        var intento = await intentos.ObtenerPorOrdenPublicaAsync(ordenId, cancellationToken);
        if (intento?.Orden is null || intento.Medio != MedioIntentoPago.Orden || ordenProveedor.Numero != intento.Orden.IdPublico.ToString("N") || ordenProveedor.Centimos != checked((long)(intento.Orden.Importe * 100)))
        {
            return Resultado<bool>.Conflicto("La orden consultada no coincide con un intento local.");
        }

        if (intento.Estado is EstadoIntentoPago.ResultadoDesconocido or EstadoIntentoPago.Preparando && intento.ReferenciaProveedor is null)
        {
            if (!await intentos.VincularReferenciaConciliadaAsync(intento.Id, ordenProveedor.Id, cancellationToken))
            {
                return Resultado<bool>.Conflicto("El intento cambió o la referencia ya está vinculada.");
            }
        }
        else if (intento.Estado != EstadoIntentoPago.Preparado || intento.ReferenciaProveedor != ordenProveedor.Id)
        {
            return Resultado<bool>.Conflicto("El intento aún se está preparando o no coincide con la referencia.");
        }

        if (ordenProveedor.Estado == "pending")
        {
            return Resultado<bool>.Ok(false);
        }

        var pago = await VerificarReferenciaProveedorAsync(ordenProveedor.Id, cancellationToken);
        return pago.Exito ? Resultado<bool>.Ok(true) : Resultado<bool>.Conflicto("El pago aún requiere conciliación.");
    }

    private async Task<Resultado<VerificacionPagoDetalle>> VerificarIntentoAsync(int cuentaId, OrdenContratacion orden, IntentoPago intento, CancellationToken cancellationToken)
    {
        if (intento is null || intento.Medio != MedioIntentoPago.Orden || intento.Estado != EstadoIntentoPago.Preparado || string.IsNullOrWhiteSpace(intento.ReferenciaProveedor))
        {
            return Resultado<VerificacionPagoDetalle>.Conflicto("El checkout aún no está preparado o requiere conciliación.");
        }

        var previo = await pagos.ObtenerAsync(intento.Id, cancellationToken);
        if (previo is not null)
        {
            return Resultado<VerificacionPagoDetalle>.Ok(await AplicarYMapearAsync(cuentaId, previo, cancellationToken));
        }

        if (!pasarela.Disponible())
        {
            return Resultado<VerificacionPagoDetalle>.Conflicto("La verificación de pago de prueba todavía no está configurada.");
        }

        OrdenPasarela respuesta;
        try
        {
            respuesta = await pasarela.ConsultarAsync(intento.ReferenciaProveedor, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or InvalidOperationException or ArgumentException)
        {
            return Resultado<VerificacionPagoDetalle>.Conflicto("No se pudo consultar el pago con el proveedor. Inténtalo más tarde.");
        }

        var centimos = checked((long)(orden.Importe * 100));
        if (respuesta is null || respuesta.Id != intento.ReferenciaProveedor || respuesta.Numero != orden.IdPublico.ToString("N") || respuesta.Centimos != centimos || respuesta.Moneda != "PEN")
        {
            return Resultado<VerificacionPagoDetalle>.Conflicto("Los datos informados por el proveedor no coinciden con la orden. Solicita asistencia.");
        }

        if (respuesta.Estado != "paid")
        {
            return Resultado<VerificacionPagoDetalle>.Conflicto("El proveedor todavía no confirma el pago.");
        }

        var pago = new PagoVerificado { IntentoPagoId = intento.Id, ReferenciaProveedor = respuesta.Id, Importe = orden.Importe, Moneda = respuesta.Moneda, VerificadoEl = reloj.GetUtcNow().UtcDateTime };
        var registrado = await pagos.RegistrarAsync(pago, cancellationToken);

        return Resultado<VerificacionPagoDetalle>.Ok(await AplicarYMapearAsync(cuentaId, registrado, cancellationToken));
    }

    /// <inheritdoc />
#pragma warning disable S3776
    public async Task<Resultado<VerificacionPagoDetalle>> ConciliarAsync(int empresaId, Guid usuarioIdPublico, Guid ordenId, SolicitudConciliacionPago solicitud, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        var referencia = solicitud?.ReferenciaProveedor?.Trim();
        if (string.IsNullOrWhiteSpace(referencia) || referencia.Length > 100 || !referencia.StartsWith("ord_test_", StringComparison.Ordinal) || referencia.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_'))
        {
            return Resultado<VerificacionPagoDetalle>.Invalido("referenciaProveedor", "Ingresa una referencia de orden de prueba válida.");
        }

        var cuenta = await CuentaPropiaAsync(empresaId, usuarioIdPublico, cancellationToken);
        if (cuenta is null)
        {
            return Resultado<VerificacionPagoDetalle>.Prohibido("Solo el propietario de la cuenta puede conciliar el pago.");
        }

        var orden = await intentos.ObtenerOrdenAsync(cuenta.Value, ordenId, cancellationToken);
        var intento = orden is null ? null : await intentos.ObtenerAsync(orden.Id, cancellationToken);
        if (intento is null)
        {
            return Resultado<VerificacionPagoDetalle>.NoEncontrado("No encontramos un intento de pago para esta orden.");
        }

        if (intento.Medio != MedioIntentoPago.Orden)
        {
            return Resultado<VerificacionPagoDetalle>.Conflicto("El intento corresponde a otro medio de pago.");
        }

        if (intento.Estado == EstadoIntentoPago.Preparado && intento.ReferenciaProveedor == referencia)
        {
            return await VerificarPagoAsync(empresaId, usuarioIdPublico, ordenId, cancellationToken);
        }

        if (intento.Estado != EstadoIntentoPago.ResultadoDesconocido || intento.ReferenciaProveedor is not null || !pasarela.Disponible())
        {
            return Resultado<VerificacionPagoDetalle>.Conflicto("El intento no está disponible para conciliación o la pasarela no está configurada.");
        }

        OrdenPasarela respuesta;
        try
        {
            respuesta = await pasarela.ConsultarAsync(referencia, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or InvalidOperationException or ArgumentException)
        {
            return Resultado<VerificacionPagoDetalle>.Conflicto("No se pudo consultar la referencia con el proveedor. Inténtalo más tarde.");
        }

        if (respuesta is null || respuesta.Id != referencia || respuesta.Numero != orden.IdPublico.ToString("N") || respuesta.Centimos != checked((long)(orden.Importe * 100)) || respuesta.Moneda != "PEN" || respuesta.Estado != "paid")
        {
            return Resultado<VerificacionPagoDetalle>.Conflicto("El proveedor no confirma un pago coincidente con esta orden.");
        }

        if (!await intentos.VincularReferenciaConciliadaAsync(intento.Id, referencia, cancellationToken))
        {
            return Resultado<VerificacionPagoDetalle>.Conflicto("La referencia ya está vinculada o el intento cambió. Consulta el estado antes de continuar.");
        }

        return await VerificarPagoAsync(empresaId, usuarioIdPublico, ordenId, cancellationToken);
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