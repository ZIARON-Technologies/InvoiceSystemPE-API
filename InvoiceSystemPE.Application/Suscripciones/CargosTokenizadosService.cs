using InvoiceSystemPE.Common;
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
    public async Task<ApiResponse<CargoTokenizadoDetalle>> CrearAsync(int empresaId, Guid usuarioIdPublico, Guid ordenId, SolicitudCargoTokenizado solicitud, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        var token = solicitud?.Token?.Trim();
        if (ordenId == Guid.Empty || string.IsNullOrWhiteSpace(token) || token.Length > 100 || !(token.StartsWith("tkn_test_", StringComparison.Ordinal) || token.StartsWith("ype_test_", StringComparison.Ordinal)) || token.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_'))
        {
            return ApiResponse<CargoTokenizadoDetalle>.Invalid("token", AppResponseMessages.BusinessErrors.Validation073, AppResponseCodes.Messages.BusinessErrors.Validation073);
        }

        var dispositivo = string.IsNullOrWhiteSpace(solicitud.DispositivoId) ? null : solicitud.DispositivoId.Trim();
        if (dispositivo is not null && (dispositivo.Length > 100 || dispositivo.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-')))
        {
            return ApiResponse<CargoTokenizadoDetalle>.Invalid("dispositivoId", AppResponseMessages.BusinessErrors.Validation074, AppResponseCodes.Messages.BusinessErrors.Validation074);
        }

        var cuenta = await CuentaPropiaAsync(empresaId, usuarioIdPublico, cancellationToken);
        if (cuenta is null)
        {
            return ApiResponse<CargoTokenizadoDetalle>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden012, AppResponseCodes.Messages.BusinessErrors.Forbidden012);
        }

        var orden = await intentos.ObtenerOrdenAsync(cuenta.Value, ordenId, cancellationToken);
        if (orden is null)
        {
            return ApiResponse<CargoTokenizadoDetalle>.NotFound(AppResponseMessages.BusinessErrors.NotFound018, AppResponseCodes.Messages.BusinessErrors.NotFound018);
        }

        if (orden.PropuestaPersonalizadaId is not null && !ValidadorOrdenPersonalizada.Coincide(orden, usuarioIdPublico, reloj.GetUtcNow().UtcDateTime))
        {
            return ApiResponse<CargoTokenizadoDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict030, AppResponseCodes.Messages.BusinessErrors.Conflict030);
        }

        var reservaCupon = await cupones.ObtenerReservaAsync(cuenta.Value, orden.Id, cancellationToken);
        var condiciones = solicitud.Condiciones;
        if (!solicitud.AceptaCondiciones || condiciones is null || !string.Equals(condiciones.CodigoPlan, orden.CodigoPlan, StringComparison.Ordinal)
            || !string.Equals(condiciones.Ciclo.ToString(), orden.Ciclo, StringComparison.Ordinal) || condiciones.Importe != orden.Importe
            || condiciones.MaxEmpresas != orden.MaxEmpresas || condiciones.MaxUsuarios != orden.MaxUsuarios
            || condiciones.MaxComprobantesMes != orden.MaxComprobantesMes || condiciones.PermiteApi != orden.PermiteApi
            || !ValidadorCondicionesCupon.Coincide(orden, reservaCupon, condiciones.Cupon))
        {
            return ApiResponse<CargoTokenizadoDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict031, AppResponseCodes.Messages.BusinessErrors.Conflict031);
        }

        var existente = await intentos.ObtenerAsync(orden.Id, cancellationToken);
        if (existente is not null)
        {
            if (existente.Medio != MedioIntentoPago.CargoTokenizado)
            {
                return ApiResponse<CargoTokenizadoDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict032, AppResponseCodes.Messages.BusinessErrors.Conflict032);
            }

            return (await ConsultarIntentoAsync(cuenta.Value, orden, existente, cancellationToken)).WithSuccessMessage(AppResponseMessages.EndpointOperations.SuscripcionCrearCargo, AppResponseCodes.Messages.EndpointOperations.SuscripcionCrearCargo);
        }

        var ahora = reloj.GetUtcNow().UtcDateTime;
        var vence = VencimientoOrden(orden, reservaCupon, opciones.MinutosVigencia);
        if (opciones.MinutosVigencia <= 0 || vence is null || vence <= ahora || orden.Importe <= 0)
        {
            return ApiResponse<CargoTokenizadoDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict033, AppResponseCodes.Messages.BusinessErrors.Conflict033);
        }

        if (reservaCupon is not null && (reservaCupon.Estado != EstadoRedencionCupon.Reservada || !reservaCupon.Cupon.Activo))
        {
            return ApiResponse<CargoTokenizadoDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict034, AppResponseCodes.Messages.BusinessErrors.Conflict034);
        }

        if (orden.PeriodoOrigenId is not null)
        {
            if (orden.CambioAceptadoPor != usuarioIdPublico || orden.CambioAceptadoEl is null)
            {
                return ApiResponse<CargoTokenizadoDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict035, AppResponseCodes.Messages.BusinessErrors.Conflict035);
            }

            var detalle = new OrdenContratacionDetalle(orden.IdPublico, orden.CodigoPlan, orden.NombrePlan, condiciones.Ciclo, orden.Importe, orden.CreadoEl, orden.MaxEmpresas, orden.MaxUsuarios, orden.MaxComprobantesMes, orden.PermiteApi, orden.CambioAlFinalizar, orden.InicioPropuesto, orden.FinPropuesto, orden.CreditoPropuesto, orden.CostoPropuesto, orden.CotizacionVenceEl, orden.PrecioPeriodoPropuesto, orden.DescuentoPromocional, orden.PropuestaPersonalizadaId is not null);
            var vigente = await ordenes.AceptarCambioAsync(empresaId, usuarioIdPublico, ordenId, new SolicitudAceptacionCambio(true, detalle), cancellationToken);
            if (!vigente.Status)
            {
                return ApiResponse<CargoTokenizadoDetalle>.Conflict(vigente.Message, vigente.MessageCode);
            }
        }
        else if (orden.PropuestaPersonalizadaId is null)
        {
            var cotizacion = await cotizaciones.ConsultarAsync(empresaId, usuarioIdPublico, new SolicitudCotizacionPlan(orden.CodigoPlan, condiciones.Ciclo), cancellationToken);
            if (!cotizacion.Status || cotizacion.Value.ImporteReferencial != orden.Importe + (reservaCupon?.Descuento ?? 0))
            {
                return ApiResponse<CargoTokenizadoDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict036, AppResponseCodes.Messages.BusinessErrors.Conflict036);
            }
        }

        if (!pasarela.Disponible())
        {
            return ApiResponse<CargoTokenizadoDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict037, AppResponseCodes.Messages.BusinessErrors.Conflict037);
        }

        var usuario = await usuarios.ObtenerPorIdPublicoAsync(usuarioIdPublico, cancellationToken);
        if (usuario is not { Activo: true } || string.IsNullOrWhiteSpace(usuario.Correo))
        {
            return ApiResponse<CargoTokenizadoDetalle>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden013, AppResponseCodes.Messages.BusinessErrors.Forbidden013);
        }

        var intento = new IntentoPago { OrdenContratacionId = orden.Id, Medio = MedioIntentoPago.CargoTokenizado, Estado = EstadoIntentoPago.Preparando, ExpiraEl = vence.Value, AceptadoPor = usuarioIdPublico, AceptadoEl = ahora };
        var reserva = await intentos.ReservarAsync(cuenta.Value, intento, cancellationToken);
        if (reserva == ResultadoReservaPago.ExisteOtraOrdenPendiente)
        {
            return ApiResponse<CargoTokenizadoDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict038, AppResponseCodes.Messages.BusinessErrors.Conflict038);
        }

        if (reserva == ResultadoReservaPago.ExisteMismaOrden)
        {
            return (await ConsultarIntentoAsync(cuenta.Value, orden, await intentos.ObtenerAsync(orden.Id, cancellationToken), cancellationToken)).WithSuccessMessage(AppResponseMessages.EndpointOperations.SuscripcionCrearCargo, AppResponseCodes.Messages.EndpointOperations.SuscripcionCrearCargo);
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
                return (await ConsultarIntentoAsync(cuenta.Value, orden, await intentos.ObtenerAsync(orden.Id, CancellationToken.None), CancellationToken.None)).WithSuccessMessage(AppResponseMessages.EndpointOperations.SuscripcionCrearCargo, AppResponseCodes.Messages.EndpointOperations.SuscripcionCrearCargo);
            }
        }
        catch (Exception ex) when (ex is DesafioAutenticacionException or HttpRequestException or OperationCanceledException or InvalidOperationException or ArgumentException or OverflowException)
        {
            // El proveedor pudo recibir el cargo; no se reenvía el token ni se registra en logs.
            referencia = null;
        }

        intento = await intentos.FinalizarPreparacionAsync(intento.Id, referencia, CancellationToken.None);
        return (await ConsultarIntentoAsync(cuenta.Value, orden, intento, CancellationToken.None)).WithSuccessMessage(AppResponseMessages.EndpointOperations.SuscripcionCrearCargo, AppResponseCodes.Messages.EndpointOperations.SuscripcionCrearCargo);
    }

    /// <inheritdoc />
#pragma warning disable S3776 // Las comprobaciones se leen en orden: cada una evita un posible doble cobro.
    public async Task<ApiResponse<CargoTokenizadoDetalle>> ContinuarAutenticacionAsync(int empresaId, Guid usuarioIdPublico, Guid ordenId, SolicitudAutenticacionCargo solicitud, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        var token = solicitud?.Token?.Trim();
        var dispositivo = solicitud?.DispositivoId?.Trim();
        var autenticacion = solicitud is null ? null : new DatosAutenticacion3DS(solicitud.Eci?.Trim(), solicitud.Xid?.Trim(), solicitud.Cavv?.Trim(), solicitud.VersionProtocolo?.Trim(), solicitud.IdTransaccionServidorDirectorio?.Trim());
        if (ordenId == Guid.Empty || string.IsNullOrWhiteSpace(token) || token.Length > 100 || token.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_')
            || string.IsNullOrWhiteSpace(dispositivo) || dispositivo.Length > 100 || dispositivo.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-') || autenticacion?.FormatoValido() != true)
        {
            return ApiResponse<CargoTokenizadoDetalle>.Invalid("autenticacion", AppResponseMessages.BusinessErrors.Validation075, AppResponseCodes.Messages.BusinessErrors.Validation075);
        }

        if (!pasarela.AutenticacionDisponible())
        {
            return ApiResponse<CargoTokenizadoDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict039, AppResponseCodes.Messages.BusinessErrors.Conflict039);
        }

        var cuenta = await CuentaPropiaAsync(empresaId, usuarioIdPublico, cancellationToken);
        if (cuenta is null)
        {
            return ApiResponse<CargoTokenizadoDetalle>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden014, AppResponseCodes.Messages.BusinessErrors.Forbidden014);
        }

        var orden = await intentos.ObtenerOrdenAsync(cuenta.Value, ordenId, cancellationToken);
        var intento = orden is null ? null : await intentos.ObtenerAsync(orden.Id, cancellationToken);
        if (intento is null || intento.Medio != MedioIntentoPago.CargoTokenizado || intento.AceptadoPor != usuarioIdPublico)
        {
            return ApiResponse<CargoTokenizadoDetalle>.NotFound(AppResponseMessages.BusinessErrors.NotFound019, AppResponseCodes.Messages.BusinessErrors.NotFound019);
        }

        if (intento.Estado != EstadoIntentoPago.RequiereAutenticacion)
        {
            // Ya se continuó (o nunca hubo desafío): se informa el estado sin volver a cobrar.
            return (await ConsultarIntentoAsync(cuenta.Value, orden, intento, cancellationToken)).WithSuccessMessage(AppResponseMessages.EndpointOperations.SuscripcionContinuarCargo, AppResponseCodes.Messages.EndpointOperations.SuscripcionContinuarCargo);
        }

        if (intento.ExpiraEl <= reloj.GetUtcNow().UtcDateTime)
        {
            return ApiResponse<CargoTokenizadoDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict033, AppResponseCodes.Messages.BusinessErrors.Conflict033);
        }

        var usuario = await usuarios.ObtenerPorIdPublicoAsync(usuarioIdPublico, cancellationToken);
        if (usuario is not { Activo: true } || string.IsNullOrWhiteSpace(usuario.Correo))
        {
            return ApiResponse<CargoTokenizadoDetalle>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden013, AppResponseCodes.Messages.BusinessErrors.Forbidden013);
        }

        // La huella exige el mismo token y dispositivo; la toma es atómica, así que solo una solicitud continúa.
        if (!await intentos.TomarContinuacionAutenticacionAsync(cuenta.Value, empresaId, usuarioIdPublico, intento.Id, HuellaAutenticacion(intento.IdPublico, token, dispositivo), cancellationToken))
        {
            return ApiResponse<CargoTokenizadoDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict040, AppResponseCodes.Messages.BusinessErrors.Conflict040);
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
        return (await ConsultarIntentoAsync(cuenta.Value, orden, intento, CancellationToken.None)).WithSuccessMessage(AppResponseMessages.EndpointOperations.SuscripcionContinuarCargo, AppResponseCodes.Messages.EndpointOperations.SuscripcionContinuarCargo);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<CargoTokenizadoDetalle>> ConsultarAsync(int empresaId, Guid usuarioIdPublico, Guid ordenId, CancellationToken cancellationToken = default)
    {
        var cuenta = await CuentaPropiaAsync(empresaId, usuarioIdPublico, cancellationToken);
        if (cuenta is null)
        {
            return ApiResponse<CargoTokenizadoDetalle>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden015, AppResponseCodes.Messages.BusinessErrors.Forbidden015);
        }

        var orden = await intentos.ObtenerOrdenAsync(cuenta.Value, ordenId, cancellationToken);
        var intento = orden is null ? null : await intentos.ObtenerAsync(orden.Id, cancellationToken);
        return intento is null ? ApiResponse<CargoTokenizadoDetalle>.NotFound(AppResponseMessages.BusinessErrors.NotFound020, AppResponseCodes.Messages.BusinessErrors.NotFound020) : (await ConsultarIntentoAsync(cuenta.Value, orden, intento, cancellationToken)).WithSuccessMessage(AppResponseMessages.EndpointOperations.SuscripcionConsultarCargo, AppResponseCodes.Messages.EndpointOperations.SuscripcionConsultarCargo);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> ProcesarCargoConsultadoAsync(CargoPasarela cargo, CancellationToken cancellationToken = default)
    {
        if (cargo is null || string.IsNullOrWhiteSpace(cargo.Id) || !cargo.Id.StartsWith("chr_test_", StringComparison.Ordinal) || cargo.Id.Length > 100
            || cargo.Id.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_') || cargo.OrdenId == Guid.Empty || !cargo.Capturado || !cargo.Pagado
            || cargo.EnDisputa || cargo.CentimosDevueltos != 0 || cargo.CentimosActuales != cargo.Centimos)
        {
            return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict041, AppResponseCodes.Messages.BusinessErrors.Conflict041);
        }

        var intento = await intentos.ObtenerPorOrdenPublicaAsync(cargo.OrdenId, cancellationToken);
        if (intento?.Orden is null || intento.Medio is not (MedioIntentoPago.CargoTokenizado or MedioIntentoPago.CargoRecurrente) || !Coincide(cargo, intento.Orden))
        {
            return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict042, AppResponseCodes.Messages.BusinessErrors.Conflict042);
        }

        if (intento.Estado is EstadoIntentoPago.Preparando or EstadoIntentoPago.ResultadoDesconocido && intento.ReferenciaProveedor is null)
        {
            if (!await intentos.VincularReferenciaConciliadaAsync(intento.Id, cargo.Id, cancellationToken))
            {
                return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict043, AppResponseCodes.Messages.BusinessErrors.Conflict043);
            }
        }
        else if (intento.Estado != EstadoIntentoPago.Preparado || intento.ReferenciaProveedor != cargo.Id)
        {
            return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict044, AppResponseCodes.Messages.BusinessErrors.Conflict044);
        }

        var resultado = await ConsultarIntentoAsync(intento.Orden.CuentaId, intento.Orden, intento, cancellationToken);
        return resultado.Status && resultado.Value.Pago is not null ? ApiResponse<bool>.Ok(true) : ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict045, AppResponseCodes.Messages.BusinessErrors.Conflict045);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> ProcesarIncidenciaAsync(CargoPasarela cargo, CancellationToken cancellationToken = default)
    {
        if (cargo is null || string.IsNullOrWhiteSpace(cargo.Id) || !cargo.Id.StartsWith("chr_test_", StringComparison.Ordinal) || cargo.Id.Length > 100 || cargo.Id.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_'))
        {
            return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict046, AppResponseCodes.Messages.BusinessErrors.Conflict046);
        }

        var registrado = await aplicacion.RegistrarIncidenciaAsync(cargo, reloj.GetUtcNow().UtcDateTime, cancellationToken);
        return registrado ? ApiResponse<bool>.Ok(true) : ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict047, AppResponseCodes.Messages.BusinessErrors.Conflict047);
    }

    private async Task<ApiResponse<CargoTokenizadoDetalle>> ConsultarIntentoAsync(int cuentaId, OrdenContratacion orden, IntentoPago intento, CancellationToken cancellationToken)
    {
        if (intento is null || intento.Medio is not (MedioIntentoPago.CargoTokenizado or MedioIntentoPago.CargoRecurrente) || intento.AceptadoPor is null || intento.AceptadoEl is null)
        {
            return ApiResponse<CargoTokenizadoDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict048, AppResponseCodes.Messages.BusinessErrors.Conflict048);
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
                return ApiResponse<CargoTokenizadoDetalle>.Ok(new CargoTokenizadoDetalle(intento.IdPublico, intento.Estado, null));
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

        return ApiResponse<CargoTokenizadoDetalle>.Ok(new CargoTokenizadoDetalle(intento.IdPublico, intento.Estado, detalle));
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