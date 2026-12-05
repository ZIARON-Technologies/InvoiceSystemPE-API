using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using System.Diagnostics.CodeAnalysis;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Gestiona cargos de prueba con reserva previa y verificación directa al proveedor.</summary>
[SuppressMessage("SonarAnalyzer.CSharp", "S107", Justification = "Constructor receives cohesive authentication dependencies through dependency injection.")]
public sealed class CargosTokenizadosService(IRepositorioEmpresas empresas, IRepositorioSeguridad seguridad, IRepositorioUsuarios usuarios, IRepositorioIntentosPago intentos, IRepositorioPagosVerificados pagos, IRepositorioAplicacionPagos aplicacion, IRepositorioCupones cupones, ICotizacionPlanesService cotizaciones, IOrdenesContratacionService ordenes, IPasarelaCargos pasarela, OpcionesCheckout opciones, TimeProvider reloj) : ICargosTokenizadosService
{
    /// <inheritdoc />
#pragma warning disable S3776
    public async Task<Resultado<CargoTokenizadoDetalle>> CrearAsync(int empresaId, Guid usuarioIdPublico, Guid ordenId, SolicitudCargoTokenizado solicitud, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        var token = solicitud?.Token?.Trim();
        if (ordenId == Guid.Empty || string.IsNullOrWhiteSpace(token) || token.Length > 100 || !(token.StartsWith("tkn_test_", StringComparison.Ordinal) || token.StartsWith("ype_test_", StringComparison.Ordinal)) || token.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_'))
        {
            return Resultado<CargoTokenizadoDetalle>.Invalido("token", "El token de pago de prueba no es válido.");
        }

        var dispositivo = string.IsNullOrWhiteSpace(solicitud.DispositivoId) ? null : solicitud.DispositivoId.Trim();
        if (dispositivo is not null && (dispositivo.Length > 100 || dispositivo.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-')))
        {
            return Resultado<CargoTokenizadoDetalle>.Invalido("dispositivoId", "El identificador del dispositivo no es válido.");
        }

        var cuenta = await CuentaPropiaAsync(empresaId, usuarioIdPublico, cancellationToken);
        if (cuenta is null)
        {
            return Resultado<CargoTokenizadoDetalle>.Prohibido("Solo el propietario puede gestionar el pago.");
        }

        var orden = await intentos.ObtenerOrdenAsync(cuenta.Value, ordenId, cancellationToken);
        if (orden is null)
        {
            return Resultado<CargoTokenizadoDetalle>.NoEncontrado("No encontramos la orden de contratación.");
        }

        if (orden.PropuestaPersonalizadaId is not null && !ValidadorOrdenPersonalizada.Coincide(orden, usuarioIdPublico, reloj.GetUtcNow().UtcDateTime))
        {
            return Resultado<CargoTokenizadoDetalle>.Conflicto("La propuesta personalizada ya no está vigente o sus condiciones cambiaron.");
        }

        var reservaCupon = await cupones.ObtenerReservaAsync(cuenta.Value, orden.Id, cancellationToken);
        var condiciones = solicitud.Condiciones;
        if (!solicitud.AceptaCondiciones || condiciones is null || !string.Equals(condiciones.CodigoPlan, orden.CodigoPlan, StringComparison.Ordinal)
            || !string.Equals(condiciones.Ciclo.ToString(), orden.Ciclo, StringComparison.Ordinal) || condiciones.Importe != orden.Importe
            || condiciones.MaxEmpresas != orden.MaxEmpresas || condiciones.MaxUsuarios != orden.MaxUsuarios
            || condiciones.MaxComprobantesMes != orden.MaxComprobantesMes || condiciones.PermiteApi != orden.PermiteApi
            || !ValidadorCondicionesCupon.Coincide(orden, reservaCupon, condiciones.Cupon))
        {
            return Resultado<CargoTokenizadoDetalle>.Conflicto("Revisa y confirma las condiciones de la orden.");
        }

        var existente = await intentos.ObtenerAsync(orden.Id, cancellationToken);
        if (existente is not null)
        {
            if (existente.Medio != MedioIntentoPago.CargoTokenizado)
            {
                return Resultado<CargoTokenizadoDetalle>.Conflicto("La orden está asociada a otro medio de pago.");
            }

            return await ConsultarIntentoAsync(cuenta.Value, orden, existente, cancellationToken);
        }

        var ahora = reloj.GetUtcNow().UtcDateTime;
        var vence = VencimientoOrden(orden, reservaCupon, opciones.MinutosVigencia);
        if (opciones.MinutosVigencia <= 0 || vence is null || vence <= ahora || orden.Importe <= 0)
        {
            return Resultado<CargoTokenizadoDetalle>.Conflicto("La orden venció. Consulta el plan nuevamente.");
        }

        if (reservaCupon is not null && (reservaCupon.Estado != EstadoRedencionCupon.Reservada || !reservaCupon.Cupon.Activo))
        {
            return Resultado<CargoTokenizadoDetalle>.Conflicto("La reserva del cupón ya no está disponible.");
        }

        if (orden.PeriodoOrigenId is not null)
        {
            if (orden.CambioAceptadoPor != usuarioIdPublico || orden.CambioAceptadoEl is null)
            {
                return Resultado<CargoTokenizadoDetalle>.Conflicto("Acepta primero las condiciones completas del cambio de plan.");
            }

            var detalle = new OrdenContratacionDetalle(orden.IdPublico, orden.CodigoPlan, orden.NombrePlan, condiciones.Ciclo, orden.Importe, orden.CreadoEl, orden.MaxEmpresas, orden.MaxUsuarios, orden.MaxComprobantesMes, orden.PermiteApi, orden.CambioAlFinalizar, orden.InicioPropuesto, orden.FinPropuesto, orden.CreditoPropuesto, orden.CostoPropuesto, orden.CotizacionVenceEl, orden.PrecioPeriodoPropuesto, orden.DescuentoPromocional);
            var vigente = await ordenes.AceptarCambioAsync(empresaId, usuarioIdPublico, ordenId, new SolicitudAceptacionCambio(true, detalle), cancellationToken);
            if (!vigente.Exito)
            {
                return Resultado<CargoTokenizadoDetalle>.Conflicto(vigente.Mensaje);
            }
        }
        else if (orden.PropuestaPersonalizadaId is null)
        {
            var cotizacion = await cotizaciones.ConsultarAsync(empresaId, usuarioIdPublico, new SolicitudCotizacionPlan(orden.CodigoPlan, condiciones.Ciclo), cancellationToken);
            if (!cotizacion.Exito || cotizacion.Valor.ImporteReferencial != orden.Importe + (reservaCupon?.Descuento ?? 0))
            {
                return Resultado<CargoTokenizadoDetalle>.Conflicto("El plan cambió. Consulta nuevamente antes de continuar.");
            }
        }

        if (!pasarela.Disponible())
        {
            return Resultado<CargoTokenizadoDetalle>.Conflicto("Los cargos de prueba no están disponibles.");
        }

        var usuario = await usuarios.ObtenerPorIdPublicoAsync(usuarioIdPublico, cancellationToken);
        if (usuario is not { Activo: true } || string.IsNullOrWhiteSpace(usuario.Correo))
        {
            return Resultado<CargoTokenizadoDetalle>.Prohibido("No encontramos un titular activo para el pago.");
        }

        var intento = new IntentoPago { OrdenContratacionId = orden.Id, Medio = MedioIntentoPago.CargoTokenizado, Estado = EstadoIntentoPago.Preparando, ExpiraEl = vence.Value, AceptadoPor = usuarioIdPublico, AceptadoEl = ahora };
        var reserva = await intentos.ReservarAsync(cuenta.Value, intento, cancellationToken);
        if (reserva == ResultadoReservaPago.ExisteOtraOrdenPendiente)
        {
            return Resultado<CargoTokenizadoDetalle>.Conflicto("Hay otro pago pendiente o el plan cambió. Consulta tus órdenes.");
        }

        if (reserva == ResultadoReservaPago.ExisteMismaOrden)
        {
            return await ConsultarIntentoAsync(cuenta.Value, orden, await intentos.ObtenerAsync(orden.Id, cancellationToken), cancellationToken);
        }

        string referencia = null;
        try
        {
            var cargo = await pasarela.CrearAsync(new SolicitudCargoPasarela(orden.IdPublico, orden.Importe, usuario.Correo, token, dispositivo), cancellationToken);
            if (Coincide(cargo, orden))
            {
                referencia = cargo.Id;
            }
        }
        catch (DesafioAutenticacionException) when (dispositivo is not null && pasarela.AutenticacionDisponible())
        {
            // Desafío confirmado por el contrato configurado: el cargo no se creó. Se guarda solo la huella del token y del
            // dispositivo para exigir los mismos datos en la única continuación permitida.
            if (await intentos.MarcarRequiereAutenticacionAsync(intento.Id, HuellaAutenticacion(intento.IdPublico, token, dispositivo), CancellationToken.None))
            {
                return await ConsultarIntentoAsync(cuenta.Value, orden, await intentos.ObtenerAsync(orden.Id, CancellationToken.None), CancellationToken.None);
            }
        }
        catch (Exception ex) when (ex is DesafioAutenticacionException or HttpRequestException or OperationCanceledException or InvalidOperationException or ArgumentException or OverflowException)
        {
            // El proveedor pudo recibir el cargo; no se reenvía el token ni se registra en logs.
            referencia = null;
        }

        intento = await intentos.FinalizarPreparacionAsync(intento.Id, referencia, CancellationToken.None);
        return await ConsultarIntentoAsync(cuenta.Value, orden, intento, CancellationToken.None);
    }

    /// <inheritdoc />
#pragma warning disable S3776 // Las comprobaciones se leen en orden: cada una evita un posible doble cobro.
    public async Task<Resultado<CargoTokenizadoDetalle>> ContinuarAutenticacionAsync(int empresaId, Guid usuarioIdPublico, Guid ordenId, SolicitudAutenticacionCargo solicitud, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        var token = solicitud?.Token?.Trim();
        var dispositivo = solicitud?.DispositivoId?.Trim();
        var autenticacion = solicitud is null ? null : new DatosAutenticacion3DS(solicitud.Eci?.Trim(), solicitud.Xid?.Trim(), solicitud.Cavv?.Trim(), solicitud.VersionProtocolo?.Trim(), solicitud.IdTransaccionServidorDirectorio?.Trim());
        if (ordenId == Guid.Empty || string.IsNullOrWhiteSpace(token) || token.Length > 100 || token.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_')
            || string.IsNullOrWhiteSpace(dispositivo) || dispositivo.Length > 100 || dispositivo.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-') || autenticacion?.FormatoValido() != true)
        {
            return Resultado<CargoTokenizadoDetalle>.Invalido("autenticacion", "Los datos de la autenticación no son válidos.");
        }

        if (!pasarela.AutenticacionDisponible())
        {
            return Resultado<CargoTokenizadoDetalle>.Conflicto("La autenticación 3DS todavía no está habilitada.");
        }

        var cuenta = await CuentaPropiaAsync(empresaId, usuarioIdPublico, cancellationToken);
        if (cuenta is null)
        {
            return Resultado<CargoTokenizadoDetalle>.Prohibido("Solo el propietario puede continuar el pago.");
        }

        var orden = await intentos.ObtenerOrdenAsync(cuenta.Value, ordenId, cancellationToken);
        var intento = orden is null ? null : await intentos.ObtenerAsync(orden.Id, cancellationToken);
        if (intento is null || intento.Medio != MedioIntentoPago.CargoTokenizado || intento.AceptadoPor != usuarioIdPublico)
        {
            return Resultado<CargoTokenizadoDetalle>.NoEncontrado("No encontramos un cargo pendiente de autenticación para esta orden.");
        }

        if (intento.Estado != EstadoIntentoPago.RequiereAutenticacion)
        {
            // Ya se continuó (o nunca hubo desafío): se informa el estado sin volver a cobrar.
            return await ConsultarIntentoAsync(cuenta.Value, orden, intento, cancellationToken);
        }

        if (intento.ExpiraEl <= reloj.GetUtcNow().UtcDateTime)
        {
            return Resultado<CargoTokenizadoDetalle>.Conflicto("La orden venció. Consulta el plan nuevamente.");
        }

        var usuario = await usuarios.ObtenerPorIdPublicoAsync(usuarioIdPublico, cancellationToken);
        if (usuario is not { Activo: true } || string.IsNullOrWhiteSpace(usuario.Correo))
        {
            return Resultado<CargoTokenizadoDetalle>.Prohibido("No encontramos un titular activo para el pago.");
        }

        // La huella exige el mismo token y dispositivo; la toma es atómica, así que solo una solicitud continúa.
        if (!await intentos.TomarContinuacionAutenticacionAsync(cuenta.Value, empresaId, usuarioIdPublico, intento.Id, HuellaAutenticacion(intento.IdPublico, token, dispositivo), cancellationToken))
        {
            return Resultado<CargoTokenizadoDetalle>.Conflicto("La autorización o el intento ya no están vigentes, o los datos no coinciden. Consulta el estado antes de continuar.");
        }

        string referencia = null;
        try
        {
            var cargo = await pasarela.ContinuarAsync(new SolicitudCargoPasarela(orden.IdPublico, orden.Importe, usuario.Correo, token, dispositivo), autenticacion, cancellationToken);
            if (Coincide(cargo, orden))
            {
                referencia = cargo.Id;
            }
        }
        catch (Exception ex) when (ex is DesafioAutenticacionException or HttpRequestException or OperationCanceledException or InvalidOperationException or ArgumentException or OverflowException)
        {
            // Respuesta perdida, rechazo o nuevo desafío: el intento queda incierto y no se repite.
            referencia = null;
        }

        intento = await intentos.FinalizarPreparacionAsync(intento.Id, referencia, CancellationToken.None);
        return await ConsultarIntentoAsync(cuenta.Value, orden, intento, CancellationToken.None);
    }

    /// <inheritdoc />
    public async Task<Resultado<CargoTokenizadoDetalle>> ConsultarAsync(int empresaId, Guid usuarioIdPublico, Guid ordenId, CancellationToken cancellationToken = default)
    {
        var cuenta = await CuentaPropiaAsync(empresaId, usuarioIdPublico, cancellationToken);
        if (cuenta is null)
        {
            return Resultado<CargoTokenizadoDetalle>.Prohibido("Solo el propietario puede consultar el pago.");
        }

        var orden = await intentos.ObtenerOrdenAsync(cuenta.Value, ordenId, cancellationToken);
        var intento = orden is null ? null : await intentos.ObtenerAsync(orden.Id, cancellationToken);
        return intento is null ? Resultado<CargoTokenizadoDetalle>.NoEncontrado("No encontramos un cargo para esta orden.") : await ConsultarIntentoAsync(cuenta.Value, orden, intento, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Resultado<bool>> ProcesarCargoConsultadoAsync(CargoPasarela cargo, CancellationToken cancellationToken = default)
    {
        if (cargo is null || string.IsNullOrWhiteSpace(cargo.Id) || !cargo.Id.StartsWith("chr_test_", StringComparison.Ordinal) || cargo.Id.Length > 100
            || cargo.Id.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_') || cargo.OrdenId == Guid.Empty || !cargo.Capturado || !cargo.Pagado
            || cargo.EnDisputa || cargo.CentimosDevueltos != 0 || cargo.CentimosActuales != cargo.Centimos)
        {
            return Resultado<bool>.Conflicto("El cargo requiere revisión antes de aplicarse.");
        }

        var intento = await intentos.ObtenerPorOrdenPublicaAsync(cargo.OrdenId, cancellationToken);
        if (intento?.Orden is null || intento.Medio is not (MedioIntentoPago.CargoTokenizado or MedioIntentoPago.CargoRecurrente) || !Coincide(cargo, intento.Orden))
        {
            return Resultado<bool>.Conflicto("El cargo no coincide con un intento local.");
        }

        if (intento.Estado is EstadoIntentoPago.Preparando or EstadoIntentoPago.ResultadoDesconocido && intento.ReferenciaProveedor is null)
        {
            if (!await intentos.VincularReferenciaConciliadaAsync(intento.Id, cargo.Id, cancellationToken))
            {
                return Resultado<bool>.Conflicto("El intento cambió o el cargo ya está vinculado.");
            }
        }
        else if (intento.Estado != EstadoIntentoPago.Preparado || intento.ReferenciaProveedor != cargo.Id)
        {
            return Resultado<bool>.Conflicto("La referencia no coincide con el intento.");
        }

        var resultado = await ConsultarIntentoAsync(intento.Orden.CuentaId, intento.Orden, intento, cancellationToken);
        return resultado.Exito && resultado.Valor.Pago is not null ? Resultado<bool>.Ok(true) : Resultado<bool>.Conflicto("El cargo aún no pudo verificarse o requiere conciliación.");
    }

    /// <inheritdoc />
    public async Task<Resultado<bool>> ProcesarIncidenciaAsync(CargoPasarela cargo, CancellationToken cancellationToken = default)
    {
        if (cargo is null || string.IsNullOrWhiteSpace(cargo.Id) || !cargo.Id.StartsWith("chr_test_", StringComparison.Ordinal) || cargo.Id.Length > 100 || cargo.Id.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_'))
        {
            return Resultado<bool>.Conflicto("El cargo consultado no es válido.");
        }

        var registrado = await aplicacion.RegistrarIncidenciaAsync(cargo, reloj.GetUtcNow().UtcDateTime, cancellationToken);
        return registrado ? Resultado<bool>.Ok(true) : Resultado<bool>.Conflicto("La incidencia no coincide con un pago verificado y requiere revisión.");
    }

    private async Task<Resultado<CargoTokenizadoDetalle>> ConsultarIntentoAsync(int cuentaId, OrdenContratacion orden, IntentoPago intento, CancellationToken cancellationToken)
    {
        if (intento is null || intento.Medio is not (MedioIntentoPago.CargoTokenizado or MedioIntentoPago.CargoRecurrente) || intento.AceptadoPor is null || intento.AceptadoEl is null)
        {
            return Resultado<CargoTokenizadoDetalle>.Conflicto("La orden está asociada a otro medio de pago o requiere conciliación.");
        }

        var pago = await pagos.ObtenerAsync(intento.Id, cancellationToken);
        if (pago is null && intento.Estado == EstadoIntentoPago.Preparado && intento.ReferenciaProveedor is not null && pasarela.Disponible())
        {
            CargoPasarela cargo;
            try
            {
                cargo = await pasarela.ConsultarAsync(intento.ReferenciaProveedor, cancellationToken);
            }
            catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or InvalidOperationException or ArgumentException)
            {
                return Resultado<CargoTokenizadoDetalle>.Ok(new CargoTokenizadoDetalle(intento.IdPublico, intento.Estado, null));
            }

            if (Coincide(cargo, orden) && cargo.Id == intento.ReferenciaProveedor && cargo.Capturado && cargo.Pagado && !cargo.EnDisputa && cargo.CentimosDevueltos == 0 && cargo.CentimosActuales == cargo.Centimos)
            {
                pago = await pagos.RegistrarAsync(new PagoVerificado { IntentoPagoId = intento.Id, ReferenciaProveedor = cargo.Id, Importe = orden.Importe, Moneda = cargo.Moneda, VerificadoEl = reloj.GetUtcNow().UtcDateTime }, cancellationToken);
            }
        }

        VerificacionPagoDetalle detalle = null;
        if (pago is not null)
        {
            var periodo = await aplicacion.AplicarDesdePruebaAsync(cuentaId, pago.Id, reloj.GetUtcNow().UtcDateTime, cancellationToken)
                ?? await aplicacion.AplicarCambioAsync(cuentaId, pago.Id, reloj.GetUtcNow().UtcDateTime, cancellationToken);
            detalle = new VerificacionPagoDetalle(pago.IdPublico, pago.Importe, pago.Moneda, pago.VerificadoEl, periodo is null, periodo?.Inicio, periodo?.Fin, pago.RevisionRequerida, pago.CentimosDevueltos / 100m, pago.DisputaDetectada, pago.ReversionDetectada);
        }

        return Resultado<CargoTokenizadoDetalle>.Ok(new CargoTokenizadoDetalle(intento.IdPublico, intento.Estado, detalle));
    }

    private async Task<int?> CuentaPropiaAsync(int empresaId, Guid usuarioIdPublico, CancellationToken cancellationToken)
    {
        return await empresas.EsPropietarioAsync(empresaId, usuarioIdPublico, cancellationToken) ? await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken) : null;
    }

    /// <summary>
    /// Huella SHA-256 (hex) del token temporal y del dispositivo; permite exigir los mismos datos sin guardar el token.
    /// </summary>
    /// <param name="intento">Identificador público del intento (la huella no se repite entre intentos).</param>
    /// <param name="token">Token temporal.</param>
    /// <param name="dispositivo">Identificador del dispositivo.</param>
    /// <returns>64 caracteres hexadecimales.</returns>
    private static string HuellaAutenticacion(Guid intento, string token, string dispositivo)
    {
        return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(intento.ToString("N") + "\n" + token + "\n" + dispositivo)));
    }

    private static bool Coincide(CargoPasarela cargo, OrdenContratacion orden)
    {
        return cargo is not null && cargo.Id?.StartsWith("chr_test_", StringComparison.Ordinal) == true && cargo.Id.Length <= 100
            && cargo.Id.All(c => char.IsAsciiLetterOrDigit(c) || c == '_') && cargo.OrdenId == orden.IdPublico && cargo.Centimos == checked((long)(orden.Importe * 100)) && cargo.Moneda == "PEN";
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