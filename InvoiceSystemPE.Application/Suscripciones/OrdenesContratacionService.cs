using InvoiceSystemPE.Common;
using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using System.Diagnostics.CodeAnalysis;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Registra una solicitud con precio validado e idempotencia por cuenta.</summary>
[SuppressMessage("SonarAnalyzer.CSharp", "S107", Justification = "Constructor receives cohesive authentication dependencies through dependency injection.")]
public sealed class OrdenesContratacionService(IRepositorioEmpresas empresas, IRepositorioSeguridad seguridad, IRepositorioSuscripciones suscripciones, IRepositorioOrdenesContratacion ordenes, IRepositorioAplicacionPagos aplicacion, IRepositorioCupones cupones, ICotizacionPlanesService cotizaciones, ICotizacionCambioService cambios, OpcionesCheckout opciones, TimeProvider reloj, IRegistroAuditoria auditoria = null) : IOrdenesContratacionService
{
    /// <summary>Mensaje cuando la empresa no tiene una cuenta disponible.</summary>
    private const string MensajeCuentaNoEncontrada = AppResponseMessages.SharedErrors.AccountNotFound;

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> AplicarCuponSinCobroAsync(int empresaId, Guid usuarioIdPublico, Guid ordenId, bool aceptaCondiciones, CondicionesCheckout condiciones, CancellationToken cancellationToken = default)
    {
        if (ordenId == Guid.Empty || !await empresas.EsPropietarioAsync(empresaId, usuarioIdPublico, cancellationToken))
        {
            return ApiResponse<bool>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden028, AppResponseCodes.Messages.BusinessErrors.Forbidden028);
        }

        var cuentaId = await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken);
        if (cuentaId is null)
        {
            return ApiResponse<bool>.NotFound(MensajeCuentaNoEncontrada, AppResponseCodes.Messages.SharedErrors.AccountNotFound);
        }

        var orden = await ordenes.ObtenerParaActualizarAsync(cuentaId.Value, ordenId, cancellationToken);
        var reserva = orden is null ? null : await cupones.ObtenerReservaAsync(cuentaId.Value, orden.Id, cancellationToken);
        if (!aceptaCondiciones || orden is null || reserva is null || condiciones is null || orden.Importe != 0
            || condiciones.CodigoPlan != orden.CodigoPlan || condiciones.Ciclo.ToString() != orden.Ciclo || condiciones.Importe != orden.Importe
            || condiciones.MaxEmpresas != orden.MaxEmpresas || condiciones.MaxUsuarios != orden.MaxUsuarios
            || condiciones.MaxComprobantesMes != orden.MaxComprobantesMes || condiciones.PermiteApi != orden.PermiteApi
            || !ValidadorCondicionesCupon.Coincide(orden, reserva, condiciones.Cupon))
        {
            return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict106, AppResponseCodes.Messages.BusinessErrors.Conflict106);
        }

        var periodo = await aplicacion.AplicarCuponSinCobroAsync(cuentaId.Value, ordenId, usuarioIdPublico, reloj.GetUtcNow().UtcDateTime, cancellationToken);
        return periodo is null ? ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict107, AppResponseCodes.Messages.BusinessErrors.Conflict107) : ApiResponse<bool>.Ok(true, AppResponseMessages.EndpointOperations.SuscripcionAplicarCuponSinCobro, AppResponseCodes.Messages.EndpointOperations.SuscripcionAplicarCuponSinCobro);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> LiberarCuponAsync(int empresaId, Guid usuarioIdPublico, Guid ordenId, CancellationToken cancellationToken = default)
    {
        if (ordenId == Guid.Empty || !await empresas.EsPropietarioAsync(empresaId, usuarioIdPublico, cancellationToken))
        {
            return ApiResponse<bool>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden029, AppResponseCodes.Messages.BusinessErrors.Forbidden029);
        }

        var cuentaId = await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken);
        if (cuentaId is null)
        {
            return ApiResponse<bool>.NotFound(MensajeCuentaNoEncontrada, AppResponseCodes.Messages.SharedErrors.AccountNotFound);
        }

        var liberada = await cupones.LiberarReservaAsync(cuentaId.Value, usuarioIdPublico, ordenId, reloj.GetUtcNow().UtcDateTime, cancellationToken);
        return liberada ? ApiResponse<bool>.Ok(true, AppResponseMessages.EndpointOperations.SuscripcionLiberarCupon, AppResponseCodes.Messages.EndpointOperations.SuscripcionLiberarCupon) : ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict108, AppResponseCodes.Messages.BusinessErrors.Conflict108);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<OrdenCuponDetalle>> CrearConCuponAsync(int empresaId, Guid usuarioIdPublico, SolicitudOrdenCupon solicitud, CancellationToken cancellationToken = default)
    {
        var codigo = solicitud?.CodigoCupon?.Trim().ToUpperInvariant();
        var plan = solicitud?.CodigoPlan?.Trim().ToUpperInvariant();
        if (solicitud is null || solicitud.ClaveIdempotencia == Guid.Empty || !Enum.IsDefined(solicitud.Ciclo)
            || string.IsNullOrEmpty(codigo) || codigo.Length > 40 || codigo.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-')
            || string.IsNullOrEmpty(plan) || plan.Length > 20 || plan.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-')
            || solicitud.PrecioEsperado <= 0 || decimal.Round(solicitud.PrecioEsperado, 2) != solicitud.PrecioEsperado
            || solicitud.DescuentoEsperado < 0 || solicitud.DescuentoEsperado > solicitud.PrecioEsperado || decimal.Round(solicitud.DescuentoEsperado, 2) != solicitud.DescuentoEsperado)
        {
            return ApiResponse<OrdenCuponDetalle>.Invalid("solicitud", AppResponseMessages.BusinessErrors.Validation097, AppResponseCodes.Messages.BusinessErrors.Validation097);
        }

        if (!await empresas.EsPropietarioAsync(empresaId, usuarioIdPublico, cancellationToken))
        {
            return ApiResponse<OrdenCuponDetalle>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden030, AppResponseCodes.Messages.BusinessErrors.Forbidden030);
        }

        var cuentaId = await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken);
        if (cuentaId is null)
        {
            return ApiResponse<OrdenCuponDetalle>.NotFound(MensajeCuentaNoEncontrada, AppResponseCodes.Messages.SharedErrors.AccountNotFound);
        }

        if (opciones.MinutosVigencia is <= 0 or > 525600)
        {
            return ApiResponse<OrdenCuponDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict109, AppResponseCodes.Messages.BusinessErrors.Conflict109);
        }

        var ahora = reloj.GetUtcNow().UtcDateTime;
        var datos = new SolicitudReservaCupon(cuentaId.Value, usuarioIdPublico, plan, solicitud.Ciclo, codigo, solicitud.PrecioEsperado, solicitud.DescuentoEsperado, solicitud.ClaveIdempotencia, ahora.AddMinutes(opciones.MinutosVigencia));
        var redencion = await cupones.ReservarOrdenAsync(datos, cancellationToken);
        if (redencion is null)
        {
            return ApiResponse<OrdenCuponDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict110, AppResponseCodes.Messages.BusinessErrors.Conflict110);
        }

        return ApiResponse<OrdenCuponDetalle>.Ok(new OrdenCuponDetalle(Mapear(redencion.Orden), redencion.Cupon.Codigo, redencion.Orden.Importe + redencion.Descuento, redencion.Descuento, redencion.ReservaVenceEl, redencion.Porcentaje, redencion.Cupon.DuracionDias, redencion.Cupon.DuracionMeses), AppResponseMessages.EndpointOperations.SuscripcionCrearOrdenConCupon, AppResponseCodes.Messages.EndpointOperations.SuscripcionCrearOrdenConCupon);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> AplicarCambioSinCobroAsync(int empresaId, Guid usuarioIdPublico, Guid ordenId, CancellationToken cancellationToken = default)
    {
        if (ordenId == Guid.Empty || !await empresas.EsPropietarioAsync(empresaId, usuarioIdPublico, cancellationToken))
        {
            return ApiResponse<bool>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden031, AppResponseCodes.Messages.BusinessErrors.Forbidden031);
        }

        var cuentaId = await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken);
        if (cuentaId is null)
        {
            return ApiResponse<bool>.NotFound(MensajeCuentaNoEncontrada, AppResponseCodes.Messages.SharedErrors.AccountNotFound);
        }

        var periodo = await aplicacion.AplicarCambioSinCobroAsync(cuentaId.Value, ordenId, usuarioIdPublico, reloj.GetUtcNow().UtcDateTime, cancellationToken);
        return periodo is null ? ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict111, AppResponseCodes.Messages.BusinessErrors.Conflict111) : ApiResponse<bool>.Ok(true, AppResponseMessages.EndpointOperations.SuscripcionAplicarCambioSinCobro, AppResponseCodes.Messages.EndpointOperations.SuscripcionAplicarCambioSinCobro);
    }

    /// <inheritdoc />
#pragma warning disable S3776
    public async Task<ApiResponse<bool>> AceptarCambioAsync(int empresaId, Guid usuarioIdPublico, Guid ordenId, SolicitudAceptacionCambio solicitud, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (ordenId == Guid.Empty || solicitud is not { Acepta: true, Condiciones: not null })
        {
            return ApiResponse<bool>.Invalid("condiciones", AppResponseMessages.BusinessErrors.Validation098, AppResponseCodes.Messages.BusinessErrors.Validation098);
        }

        if (!await empresas.EsPropietarioAsync(empresaId, usuarioIdPublico, cancellationToken))
        {
            return ApiResponse<bool>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden032, AppResponseCodes.Messages.BusinessErrors.Forbidden032);
        }

        var cuentaId = await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken);
        if (cuentaId is null)
        {
            return ApiResponse<bool>.NotFound(MensajeCuentaNoEncontrada, AppResponseCodes.Messages.SharedErrors.AccountNotFound);
        }

        return await empresas.EjecutarConBloqueoCuentaAsync(cuentaId.Value, async () =>
        {
            if (!await empresas.EsPropietarioAsync(empresaId, usuarioIdPublico, cancellationToken))
            {
                return ApiResponse<bool>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden033, AppResponseCodes.Messages.BusinessErrors.Forbidden033);
            }

            var orden = await ordenes.ObtenerParaActualizarAsync(cuentaId.Value, ordenId, cancellationToken);
            if (orden is null || orden.PeriodoOrigenId is null)
            {
                return ApiResponse<bool>.NotFound(AppResponseMessages.BusinessErrors.NotFound032, AppResponseCodes.Messages.BusinessErrors.NotFound032);
            }

            if (solicitud.Condiciones != Mapear(orden))
            {
                return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict112, AppResponseCodes.Messages.BusinessErrors.Conflict112);
            }

            var ahora = reloj.GetUtcNow().UtcDateTime;
            var actual = await suscripciones.VigenteAsync(cuentaId.Value, cancellationToken);
            var periodo = actual?.PeriodoContratado;
            if (orden.CambioAlFinalizar == false && periodo is not null && await suscripciones.CreditoObservadoAsync(cuentaId.Value, periodo.Id, cancellationToken))
            {
                return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict089, AppResponseCodes.Messages.BusinessErrors.Conflict089);
            }

            if (orden.PropuestaPersonalizadaId is not null)
            {
                if (actual?.Estado != EstadoSuscripcion.Activa || periodo is null || periodo.Id != orden.PeriodoOrigenId || periodo.BloqueadoPorPago || periodo.Fin <= ahora
                    || actual.FechaInicio != periodo.Inicio || actual.FechaFin != periodo.Fin || !ValidadorOrdenPersonalizada.CoincideConPeriodo(orden, periodo)
                    || !ValidadorOrdenPersonalizada.Coincide(orden, usuarioIdPublico, ahora))
                {
                    return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict113, AppResponseCodes.Messages.BusinessErrors.Conflict113);
                }

                return ApiResponse<bool>.Ok(true, AppResponseMessages.EndpointOperations.SuscripcionAceptarOrdenCambio, AppResponseCodes.Messages.EndpointOperations.SuscripcionAceptarOrdenCambio);
            }

            var plan = (await suscripciones.ListarPlanesAsync(cancellationToken)).FirstOrDefault(x => x.Id == orden.PlanId);
            var precio = orden.Ciclo == CicloFacturacion.Mensual.ToString() ? plan?.PrecioMensual : plan?.PrecioAnual;
            if (orden.CotizacionVenceEl is null || orden.CotizacionVenceEl <= ahora || actual?.Estado != EstadoSuscripcion.Activa
                || periodo is null || periodo.Id != orden.PeriodoOrigenId || periodo.BloqueadoPorPago || periodo.Fin <= ahora
                || actual.FechaInicio != periodo.Inicio || actual.FechaFin != periodo.Fin || precio != orden.PrecioPeriodoPropuesto
                || plan?.Codigo != orden.CodigoPlan || plan.Nombre != orden.NombrePlan || plan.MaxEmpresas != orden.MaxEmpresas
                || plan.MaxUsuarios != orden.MaxUsuarios || plan.MaxComprobantesMes != orden.MaxComprobantesMes || plan.PermiteApi != orden.PermiteApi)
            {
                return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict114, AppResponseCodes.Messages.BusinessErrors.Conflict114);
            }

            if (orden.CambioAlFinalizar == true && orden.InicioPropuesto is { } inicio && orden.FinPropuesto is { } fin)
            {
                var descuento = await DescuentoRenovacionAsync(cuentaId.Value, periodo, orden.CodigoPlan, orden.Ciclo, precio.Value, inicio, fin, cancellationToken);
                if ((orden.DescuentoPromocional ?? 0) != descuento || orden.CreditoPropuesto != 0 || orden.CostoPropuesto != precio || orden.Importe != precio - descuento)
                {
                    return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict115, AppResponseCodes.Messages.BusinessErrors.Conflict115);
                }
            }

            if (orden.CambioAlFinalizar == false)
            {
                if (orden.InicioPropuesto is null || orden.InicioPropuesto < periodo.Inicio || orden.InicioPropuesto >= periodo.Fin || periodo.Fin <= periodo.Inicio)
                {
                    return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict116, AppResponseCodes.Messages.BusinessErrors.Conflict116);
                }

                var proporcion = (decimal)(periodo.Fin - orden.InicioPropuesto.Value).Ticks / (periodo.Fin - periodo.Inicio).Ticks;
                var credito = decimal.Round((periodo.ValorParaCredito ?? periodo.Importe) * proporcion, 2, MidpointRounding.AwayFromZero);
                var costo = decimal.Round(orden.PrecioPeriodoPropuesto.Value * proporcion, 2, MidpointRounding.AwayFromZero);
                if (credito > costo || orden.CreditoPropuesto != credito || orden.CostoPropuesto != costo || orden.Importe != costo - credito)
                {
                    return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict117, AppResponseCodes.Messages.BusinessErrors.Conflict117);
                }
            }

            if (orden.CambioAceptadoEl is null)
            {
                orden.CambioAceptadoEl = ahora;
                orden.CambioAceptadoPor = usuarioIdPublico;
                await ordenes.GuardarCambiosAsync(cancellationToken);
                if (auditoria is not null)
                {
                    // Dentro de la misma operación bloqueada: la aceptación y su registro van juntos.
                    await auditoria.RegistrarAsync(new Auditoria { CuentaId = cuentaId, EmpresaId = empresaId, Accion = AccionesAuditoria.CambioPlanAceptado, Entidad = nameof(OrdenContratacion), EntidadId = orden.IdPublico.ToString(), Detalle = System.Text.Json.JsonSerializer.Serialize(new { orden.CodigoPlan, orden.Ciclo, orden.Importe, orden.CambioAlFinalizar }) }, cancellationToken);
                }
            }

            return ApiResponse<bool>.Ok(true, AppResponseMessages.EndpointOperations.SuscripcionAceptarOrdenCambio, AppResponseCodes.Messages.EndpointOperations.SuscripcionAceptarOrdenCambio);
        }, cancellationToken);
    }

    /// <inheritdoc />
#pragma warning disable S3776
    public async Task<ApiResponse<OrdenContratacionDetalle>> CrearCambioAsync(int empresaId, Guid usuarioIdPublico, SolicitudOrdenCambio solicitud, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (solicitud is null || solicitud.ClaveIdempotencia == Guid.Empty || string.IsNullOrWhiteSpace(solicitud.CodigoPlan) || !Enum.IsDefined(solicitud.Ciclo) || solicitud.ImporteEsperado < 0)
        {
            return ApiResponse<OrdenContratacionDetalle>.Invalid("solicitud", AppResponseMessages.BusinessErrors.Validation099, AppResponseCodes.Messages.BusinessErrors.Validation099);
        }

        if (!await empresas.EsPropietarioAsync(empresaId, usuarioIdPublico, cancellationToken))
        {
            return ApiResponse<OrdenContratacionDetalle>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden034, AppResponseCodes.Messages.BusinessErrors.Forbidden034);
        }

        var cuentaId = await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken);
        if (cuentaId is null)
        {
            return ApiResponse<OrdenContratacionDetalle>.NotFound(MensajeCuentaNoEncontrada, AppResponseCodes.Messages.SharedErrors.AccountNotFound);
        }

        return await empresas.EjecutarConBloqueoCuentaAsync(cuentaId.Value, async () =>
        {
            if (!await empresas.EsPropietarioAsync(empresaId, usuarioIdPublico, cancellationToken))
            {
                return ApiResponse<OrdenContratacionDetalle>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden035, AppResponseCodes.Messages.BusinessErrors.Forbidden035);
            }

            var existente = await ordenes.BuscarPorClaveAsync(cuentaId.Value, solicitud.ClaveIdempotencia, cancellationToken);
            if (existente is not null)
            {
                return ResponderCambio(existente, solicitud).WithSuccessMessage(AppResponseMessages.EndpointOperations.SuscripcionCrearOrdenCambio, AppResponseCodes.Messages.EndpointOperations.SuscripcionCrearOrdenCambio);
            }

            var cotizacion = await cambios.ConsultarAsync(empresaId, usuarioIdPublico, new SolicitudCotizacionCambio(solicitud.CodigoPlan, solicitud.Ciclo, solicitud.AlFinalizar), cancellationToken);
            if (!cotizacion.Status || cotizacion.Value.ImporteReferencial != solicitud.ImporteEsperado)
            {
                return ApiResponse<OrdenContratacionDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict118, AppResponseCodes.Messages.BusinessErrors.Conflict118);
            }

            if (opciones.MinutosVigencia is <= 0 or > 525600)
            {
                return ApiResponse<OrdenContratacionDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict119, AppResponseCodes.Messages.BusinessErrors.Conflict119);
            }

            var periodo = (await suscripciones.VigenteAsync(cuentaId.Value, cancellationToken))?.PeriodoContratado;
            var planes = await suscripciones.ListarPlanesAsync(cancellationToken);
            var plan = planes.FirstOrDefault(x => x.Codigo == cotizacion.Value.CodigoPlan);
            if (periodo is null || plan is null || (solicitud.Ciclo == CicloFacturacion.Mensual ? plan.PrecioMensual : plan.PrecioAnual) != cotizacion.Value.PrecioPeriodo)
            {
                return ApiResponse<OrdenContratacionDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict120, AppResponseCodes.Messages.BusinessErrors.Conflict120);
            }

            if (solicitud.AlFinalizar && await DescuentoRenovacionAsync(cuentaId.Value, periodo, plan.Codigo, solicitud.Ciclo.ToString(), cotizacion.Value.PrecioPeriodo, cotizacion.Value.InicioPropuesto, cotizacion.Value.FinPropuesto, cancellationToken) != cotizacion.Value.DescuentoPromocional)
            {
                return ApiResponse<OrdenContratacionDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict121, AppResponseCodes.Messages.BusinessErrors.Conflict121);
            }

            var orden = new OrdenContratacion
            {
                CuentaId = cuentaId.Value,
                PlanId = plan.Id,
                CodigoPlan = plan.Codigo,
                NombrePlan = plan.Nombre,
                Ciclo = solicitud.Ciclo.ToString(),
                Importe = cotizacion.Value.ImporteReferencial,
                MaxEmpresas = plan.MaxEmpresas,
                MaxUsuarios = plan.MaxUsuarios,
                MaxComprobantesMes = plan.MaxComprobantesMes,
                PermiteApi = plan.PermiteApi,
                ClaveIdempotencia = solicitud.ClaveIdempotencia,
                PeriodoOrigenId = periodo.Id,
                CambioAlFinalizar = solicitud.AlFinalizar,
                InicioPropuesto = cotizacion.Value.InicioPropuesto,
                FinPropuesto = cotizacion.Value.FinPropuesto,
                CreditoPropuesto = cotizacion.Value.CreditoNoConsumido,
                CostoPropuesto = cotizacion.Value.CostoProporcional,
                DescuentoPromocional = cotizacion.Value.DescuentoPromocional,
                CotizacionVenceEl = new[] { cotizacion.Value.ConsultadoEl.AddMinutes(opciones.MinutosVigencia), periodo.Fin }.Min(),
                PrecioPeriodoPropuesto = cotizacion.Value.PrecioPeriodo
            };
            return ResponderCambio(await ordenes.CrearAsync(orden, cancellationToken), solicitud).WithSuccessMessage(AppResponseMessages.EndpointOperations.SuscripcionCrearOrdenCambio, AppResponseCodes.Messages.EndpointOperations.SuscripcionCrearOrdenCambio);
        }, cancellationToken);
    }

#pragma warning disable S107
    private async Task<decimal> DescuentoRenovacionAsync(int cuentaId, PeriodoContratado periodo, string codigoPlan, string ciclo, decimal precio, DateTime inicio, DateTime fin, CancellationToken cancellationToken)
#pragma warning restore S107
    {
        if (periodo.CodigoPlan != codigoPlan || periodo.Ciclo.ToString() != ciclo)
        {
            return 0;
        }

        var promocion = await cupones.ObtenerPromocionPeriodoAsync(cuentaId, periodo.Id, cancellationToken);
        return promocion is null ? 0 : CalculoDescuentoCupon.CalcularPeriodo(promocion.Porcentaje, promocion.DuracionDias, promocion.DuracionMeses, precio, promocion.InicioUtc, inicio, fin).Descuento;
    }

    private static ApiResponse<OrdenContratacionDetalle> ResponderCambio(OrdenContratacion orden, SolicitudOrdenCambio solicitud)
    {
        if (orden.PeriodoOrigenId is null || orden.CambioAlFinalizar != solicitud.AlFinalizar || !string.Equals(orden.CodigoPlan, solicitud.CodigoPlan.Trim(), StringComparison.OrdinalIgnoreCase)
            || orden.Ciclo != solicitud.Ciclo.ToString() || orden.Importe != solicitud.ImporteEsperado)
        {
            return ApiResponse<OrdenContratacionDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict122, AppResponseCodes.Messages.BusinessErrors.Conflict122);
        }

        return ApiResponse<OrdenContratacionDetalle>.Ok(Mapear(orden));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<Pagina<OrdenContratacionResumen>>> ListarAsync(int empresaId, Guid usuarioIdPublico, int numeroPagina, int tamano, CancellationToken cancellationToken = default)
    {
        if (numeroPagina < 1 || tamano is < 1 or > 100 || (long)(numeroPagina - 1) * tamano > int.MaxValue)
        {
            return ApiResponse<Pagina<OrdenContratacionResumen>>.Invalid("paginacion", AppResponseMessages.BusinessErrors.Validation100, AppResponseCodes.Messages.BusinessErrors.Validation100);
        }

        if (!await empresas.EsPropietarioAsync(empresaId, usuarioIdPublico, cancellationToken))
        {
            return ApiResponse<Pagina<OrdenContratacionResumen>>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden036, AppResponseCodes.Messages.BusinessErrors.Forbidden036);
        }

        var cuentaId = await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken);
        if (cuentaId is null)
        {
            return ApiResponse<Pagina<OrdenContratacionResumen>>.NotFound(MensajeCuentaNoEncontrada, AppResponseCodes.Messages.SharedErrors.AccountNotFound);
        }

        var (registros, total) = await ordenes.ListarAsync(cuentaId.Value, numeroPagina, tamano, cancellationToken);
        var items = registros.Select(x => new OrdenContratacionResumen(Mapear(x.Orden), x.Intento?.Estado, x.Intento?.Medio, x.Intento?.ExpiraEl, x.Pago is not null, x.Pago is not null && x.Periodo is null, x.Periodo?.Inicio, x.Periodo?.Fin, ValidadorCondicionesCupon.Mapear(x.Orden, x.Redencion), x.Redencion?.Estado, x.Voucher is null ? null : new VoucherDetalle(x.Voucher.IdPublico, x.Voucher.PendienteRevision, x.Voucher.CreadoEl, x.Voucher.Aprobado, x.Voucher.ResueltoEl, x.Voucher.MotivoResolucion, x.Voucher.DestinoTransferencia?.IdPublico, x.Voucher.DestinoTransferencia?.Activo), x.Pago is null || (!x.Pago.RevisionRequerida && x.Pago.CentimosDevueltos == 0 && !x.Pago.DisputaDetectada && !x.Pago.ReversionDetectada) ? null : new IncidenciaPagoCliente(x.Pago.RevisionRequerida, x.Pago.CentimosDevueltos / 100m, x.Pago.DisputaDetectada, x.Pago.ReversionDetectada))).ToList();

        return ApiResponse<Pagina<OrdenContratacionResumen>>.Ok(new Pagina<OrdenContratacionResumen>(items, total, numeroPagina, tamano), AppResponseMessages.EndpointOperations.SuscripcionListarOrdenes, AppResponseCodes.Messages.EndpointOperations.SuscripcionListarOrdenes);
    }

    /// <inheritdoc />
#pragma warning disable S3776
    public async Task<ApiResponse<OrdenContratacionDetalle>> CrearAsync(int empresaId, Guid usuarioIdPublico, SolicitudOrdenContratacion solicitud, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (solicitud is null || solicitud.ClaveIdempotencia == Guid.Empty || string.IsNullOrWhiteSpace(solicitud.CodigoPlan) || !Enum.IsDefined(solicitud.Ciclo) || solicitud.ImporteEsperado <= 0)
        {
            return ApiResponse<OrdenContratacionDetalle>.Invalid("solicitud", AppResponseMessages.BusinessErrors.Validation101, AppResponseCodes.Messages.BusinessErrors.Validation101);
        }

        if (!await empresas.EsPropietarioAsync(empresaId, usuarioIdPublico, cancellationToken))
        {
            return ApiResponse<OrdenContratacionDetalle>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden037, AppResponseCodes.Messages.BusinessErrors.Forbidden037);
        }

        var cuentaId = await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken);
        if (cuentaId is null)
        {
            return ApiResponse<OrdenContratacionDetalle>.NotFound(MensajeCuentaNoEncontrada, AppResponseCodes.Messages.SharedErrors.AccountNotFound);
        }

        return await empresas.EjecutarConBloqueoCuentaAsync(cuentaId.Value, async () =>
        {
            if (!await empresas.EsPropietarioAsync(empresaId, usuarioIdPublico, cancellationToken))
            {
                return ApiResponse<OrdenContratacionDetalle>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden038, AppResponseCodes.Messages.BusinessErrors.Forbidden038);
            }

            var existente = await ordenes.BuscarPorClaveAsync(cuentaId.Value, solicitud.ClaveIdempotencia, cancellationToken);
            if (existente is not null)
            {
                if (await cupones.OrdenTieneCuponAsync(existente.Id, cancellationToken))
                {
                    return ApiResponse<OrdenContratacionDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict123, AppResponseCodes.Messages.BusinessErrors.Conflict123);
                }

                return ResponderOrden(existente, solicitud).WithSuccessMessage(AppResponseMessages.EndpointOperations.SuscripcionCrearOrden, AppResponseCodes.Messages.EndpointOperations.SuscripcionCrearOrden);
            }

            var cotizacion = await cotizaciones.ConsultarAsync(empresaId, usuarioIdPublico, new SolicitudCotizacionPlan(solicitud.CodigoPlan, solicitud.Ciclo), cancellationToken);
            if (!cotizacion.Status)
            {
                return ApiResponse<OrdenContratacionDetalle>.Conflict(cotizacion.Message ?? AppResponseMessages.Availability.PlanUnavailable, cotizacion.MessageCode ?? (cotizacion.Message is null ? AppResponseCodes.Messages.Availability.PlanUnavailable : null));
            }

            if (cotizacion.Value.ImporteReferencial != solicitud.ImporteEsperado)
            {
                return ApiResponse<OrdenContratacionDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict124, AppResponseCodes.Messages.BusinessErrors.Conflict124);
            }

            var planes = await suscripciones.ListarPlanesAsync(cancellationToken);
            var plan = planes.FirstOrDefault(p => p.Codigo == cotizacion.Value.CodigoPlan);
            var precioActual = solicitud.Ciclo == CicloFacturacion.Mensual ? plan?.PrecioMensual : plan?.PrecioAnual;
            if (plan is null || precioActual != solicitud.ImporteEsperado)
            {
                return ApiResponse<OrdenContratacionDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict036, AppResponseCodes.Messages.BusinessErrors.Conflict036);
            }

            var orden = new OrdenContratacion
            {
                CuentaId = cuentaId.Value,
                PlanId = plan.Id,
                CodigoPlan = plan.Codigo,
                NombrePlan = plan.Nombre,
                Ciclo = solicitud.Ciclo.ToString(),
                Importe = precioActual.Value,
                MaxEmpresas = plan.MaxEmpresas,
                MaxUsuarios = plan.MaxUsuarios,
                MaxComprobantesMes = plan.MaxComprobantesMes,
                PermiteApi = plan.PermiteApi,
                ClaveIdempotencia = solicitud.ClaveIdempotencia
            };
            var guardada = await ordenes.CrearAsync(orden, cancellationToken);

            if (await cupones.OrdenTieneCuponAsync(guardada.Id, cancellationToken))
            {
                return ApiResponse<OrdenContratacionDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict123, AppResponseCodes.Messages.BusinessErrors.Conflict123);
            }

            return ResponderOrden(guardada, solicitud).WithSuccessMessage(AppResponseMessages.EndpointOperations.SuscripcionCrearOrden, AppResponseCodes.Messages.EndpointOperations.SuscripcionCrearOrden);
        }, cancellationToken);
    }

    private static ApiResponse<OrdenContratacionDetalle> ResponderOrden(OrdenContratacion orden, SolicitudOrdenContratacion solicitud)
    {
        if (orden.PeriodoOrigenId is not null || !string.Equals(orden.CodigoPlan, solicitud.CodigoPlan.Trim(), StringComparison.OrdinalIgnoreCase)
            || !string.Equals(orden.Ciclo, solicitud.Ciclo.ToString(), StringComparison.Ordinal)
            || orden.Importe != solicitud.ImporteEsperado)
        {
            return ApiResponse<OrdenContratacionDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict122, AppResponseCodes.Messages.BusinessErrors.Conflict122);
        }

        return ApiResponse<OrdenContratacionDetalle>.Ok(Mapear(orden));
    }

    private static OrdenContratacionDetalle Mapear(OrdenContratacion orden)
    {
        return new OrdenContratacionDetalle(orden.IdPublico, orden.CodigoPlan, orden.NombrePlan, Enum.Parse<CicloFacturacion>(orden.Ciclo), orden.Importe, orden.CreadoEl, orden.MaxEmpresas, orden.MaxUsuarios, orden.MaxComprobantesMes, orden.PermiteApi, orden.CambioAlFinalizar, orden.InicioPropuesto, orden.FinPropuesto, orden.CreditoPropuesto, orden.CostoPropuesto, orden.CotizacionVenceEl, orden.PrecioPeriodoPropuesto, orden.DescuentoPromocional, orden.PropuestaPersonalizadaId is not null);
    }
}