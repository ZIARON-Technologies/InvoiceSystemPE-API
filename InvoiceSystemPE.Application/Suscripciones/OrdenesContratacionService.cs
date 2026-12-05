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
    private const string MensajeCuentaNoEncontrada = "No encontramos la cuenta de la empresa activa.";

    /// <inheritdoc />
    public async Task<Resultado<bool>> AplicarCuponSinCobroAsync(int empresaId, Guid usuarioIdPublico, Guid ordenId, bool aceptaCondiciones, CondicionesCheckout condiciones, CancellationToken cancellationToken = default)
    {
        if (ordenId == Guid.Empty || !await empresas.EsPropietarioAsync(empresaId, usuarioIdPublico, cancellationToken))
        {
            return Resultado<bool>.Prohibido("Solo el propietario puede confirmar esta orden.");
        }

        var cuentaId = await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken);
        if (cuentaId is null)
        {
            return Resultado<bool>.NoEncontrado(MensajeCuentaNoEncontrada);
        }

        var orden = await ordenes.ObtenerParaActualizarAsync(cuentaId.Value, ordenId, cancellationToken);
        var reserva = orden is null ? null : await cupones.ObtenerReservaAsync(cuentaId.Value, orden.Id, cancellationToken);
        if (!aceptaCondiciones || orden is null || reserva is null || condiciones is null || orden.Importe != 0
            || condiciones.CodigoPlan != orden.CodigoPlan || condiciones.Ciclo.ToString() != orden.Ciclo || condiciones.Importe != orden.Importe
            || condiciones.MaxEmpresas != orden.MaxEmpresas || condiciones.MaxUsuarios != orden.MaxUsuarios
            || condiciones.MaxComprobantesMes != orden.MaxComprobantesMes || condiciones.PermiteApi != orden.PermiteApi
            || !ValidadorCondicionesCupon.Coincide(orden, reserva, condiciones.Cupon))
        {
            return Resultado<bool>.Conflicto("Revisa y confirma las condiciones completas de la orden.");
        }

        var periodo = await aplicacion.AplicarCuponSinCobroAsync(cuentaId.Value, ordenId, usuarioIdPublico, reloj.GetUtcNow().UtcDateTime, cancellationToken);
        return periodo is null ? Resultado<bool>.Conflicto("La reserva venció, cambió o requiere revisión.") : Resultado<bool>.Ok(true);
    }

    /// <inheritdoc />
    public async Task<Resultado<bool>> LiberarCuponAsync(int empresaId, Guid usuarioIdPublico, Guid ordenId, CancellationToken cancellationToken = default)
    {
        if (ordenId == Guid.Empty || !await empresas.EsPropietarioAsync(empresaId, usuarioIdPublico, cancellationToken))
        {
            return Resultado<bool>.Prohibido("Solo el propietario puede liberar la reserva.");
        }

        var cuentaId = await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken);
        if (cuentaId is null)
        {
            return Resultado<bool>.NoEncontrado(MensajeCuentaNoEncontrada);
        }

        var liberada = await cupones.LiberarReservaAsync(cuentaId.Value, usuarioIdPublico, ordenId, reloj.GetUtcNow().UtcDateTime, cancellationToken);
        return liberada ? Resultado<bool>.Ok(true) : Resultado<bool>.Conflicto("La reserva no se puede liberar o requiere conciliación del pago.");
    }

    /// <inheritdoc />
    public async Task<Resultado<OrdenCuponDetalle>> CrearConCuponAsync(int empresaId, Guid usuarioIdPublico, SolicitudOrdenCupon solicitud, CancellationToken cancellationToken = default)
    {
        var codigo = solicitud?.CodigoCupon?.Trim().ToUpperInvariant();
        var plan = solicitud?.CodigoPlan?.Trim().ToUpperInvariant();
        if (solicitud is null || solicitud.ClaveIdempotencia == Guid.Empty || !Enum.IsDefined(solicitud.Ciclo)
            || string.IsNullOrEmpty(codigo) || codigo.Length > 40 || codigo.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-')
            || string.IsNullOrEmpty(plan) || plan.Length > 20 || plan.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-')
            || solicitud.PrecioEsperado <= 0 || decimal.Round(solicitud.PrecioEsperado, 2) != solicitud.PrecioEsperado
            || solicitud.DescuentoEsperado < 0 || solicitud.DescuentoEsperado > solicitud.PrecioEsperado || decimal.Round(solicitud.DescuentoEsperado, 2) != solicitud.DescuentoEsperado)
        {
            return Resultado<OrdenCuponDetalle>.Invalido("solicitud", "Revisa el plan, cupón, importes y clave de solicitud.");
        }

        if (!await empresas.EsPropietarioAsync(empresaId, usuarioIdPublico, cancellationToken))
        {
            return Resultado<OrdenCuponDetalle>.Prohibido("Solo el propietario puede reservar un cupón.");
        }

        var cuentaId = await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken);
        if (cuentaId is null)
        {
            return Resultado<OrdenCuponDetalle>.NoEncontrado(MensajeCuentaNoEncontrada);
        }

        if (opciones.MinutosVigencia is <= 0 or > 525600)
        {
            return Resultado<OrdenCuponDetalle>.Conflicto("La vigencia de la reserva no está configurada correctamente.");
        }

        var ahora = reloj.GetUtcNow().UtcDateTime;
        var datos = new SolicitudReservaCupon(cuentaId.Value, usuarioIdPublico, plan, solicitud.Ciclo, codigo, solicitud.PrecioEsperado, solicitud.DescuentoEsperado, solicitud.ClaveIdempotencia, ahora.AddMinutes(opciones.MinutosVigencia));
        var redencion = await cupones.ReservarOrdenAsync(datos, cancellationToken);
        if (redencion is null)
        {
            return Resultado<OrdenCuponDetalle>.Conflicto("El cupón, el plan o la cotización ya no están disponibles; actualiza la consulta.");
        }

        return Resultado<OrdenCuponDetalle>.Ok(new OrdenCuponDetalle(Mapear(redencion.Orden), redencion.Cupon.Codigo, redencion.Orden.Importe + redencion.Descuento, redencion.Descuento, redencion.ReservaVenceEl, redencion.Porcentaje, redencion.Cupon.DuracionDias, redencion.Cupon.DuracionMeses));
    }

    /// <inheritdoc />
    public async Task<Resultado<bool>> AplicarCambioSinCobroAsync(int empresaId, Guid usuarioIdPublico, Guid ordenId, CancellationToken cancellationToken = default)
    {
        if (ordenId == Guid.Empty || !await empresas.EsPropietarioAsync(empresaId, usuarioIdPublico, cancellationToken))
        {
            return Resultado<bool>.Prohibido("Solo el propietario puede aplicar este cambio.");
        }

        var cuentaId = await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken);
        if (cuentaId is null)
        {
            return Resultado<bool>.NoEncontrado(MensajeCuentaNoEncontrada);
        }

        var periodo = await aplicacion.AplicarCambioSinCobroAsync(cuentaId.Value, ordenId, usuarioIdPublico, reloj.GetUtcNow().UtcDateTime, cancellationToken);
        return periodo is null ? Resultado<bool>.Conflicto("El cambio no está aceptado, venció o requiere revisión.") : Resultado<bool>.Ok(true);
    }

    /// <inheritdoc />
#pragma warning disable S3776
    public async Task<Resultado<bool>> AceptarCambioAsync(int empresaId, Guid usuarioIdPublico, Guid ordenId, SolicitudAceptacionCambio solicitud, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (ordenId == Guid.Empty || solicitud is not { Acepta: true, Condiciones: not null })
        {
            return Resultado<bool>.Invalido("condiciones", "Revisa y acepta las condiciones completas del cambio.");
        }

        if (!await empresas.EsPropietarioAsync(empresaId, usuarioIdPublico, cancellationToken))
        {
            return Resultado<bool>.Prohibido("Solo el propietario puede aceptar un cambio de plan.");
        }

        var cuentaId = await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken);
        if (cuentaId is null)
        {
            return Resultado<bool>.NoEncontrado(MensajeCuentaNoEncontrada);
        }

        return await empresas.EjecutarConBloqueoCuentaAsync(cuentaId.Value, async () =>
        {
            if (!await empresas.EsPropietarioAsync(empresaId, usuarioIdPublico, cancellationToken))
            {
                return Resultado<bool>.Prohibido("Solo el propietario activo puede aceptar un cambio de plan.");
            }

            var orden = await ordenes.ObtenerParaActualizarAsync(cuentaId.Value, ordenId, cancellationToken);
            if (orden is null || orden.PeriodoOrigenId is null)
            {
                return Resultado<bool>.NoEncontrado("No encontramos la orden de cambio.");
            }

            if (solicitud.Condiciones != Mapear(orden))
            {
                return Resultado<bool>.Conflicto("Las condiciones no coinciden con la orden. Revísalas nuevamente.");
            }

            var ahora = reloj.GetUtcNow().UtcDateTime;
            var actual = await suscripciones.VigenteAsync(cuentaId.Value, cancellationToken);
            var periodo = actual?.PeriodoContratado;
            if (orden.CambioAlFinalizar == false && periodo is not null && await suscripciones.CreditoObservadoAsync(cuentaId.Value, periodo.Id, cancellationToken))
            {
                return Resultado<bool>.Conflicto("El crédito tiene una devolución registrada y requiere revisión antes de una mejora inmediata.");
            }

            if (orden.PropuestaPersonalizadaId is not null)
            {
                if (actual?.Estado != EstadoSuscripcion.Activa || periodo is null || periodo.Id != orden.PeriodoOrigenId || periodo.BloqueadoPorPago || periodo.Fin <= ahora
                    || actual.FechaInicio != periodo.Inicio || actual.FechaFin != periodo.Fin || !ValidadorOrdenPersonalizada.CoincideConPeriodo(orden, periodo)
                    || !ValidadorOrdenPersonalizada.Coincide(orden, usuarioIdPublico, ahora))
                {
                    return Resultado<bool>.Conflicto("La propuesta o el período cambió. Revisa el cambio de plan.");
                }

                return Resultado<bool>.Ok(true);
            }

            var plan = (await suscripciones.ListarPlanesAsync(cancellationToken)).FirstOrDefault(x => x.Id == orden.PlanId);
            var precio = orden.Ciclo == CicloFacturacion.Mensual.ToString() ? plan?.PrecioMensual : plan?.PrecioAnual;
            if (orden.CotizacionVenceEl is null || orden.CotizacionVenceEl <= ahora || actual?.Estado != EstadoSuscripcion.Activa
                || periodo is null || periodo.Id != orden.PeriodoOrigenId || periodo.BloqueadoPorPago || periodo.Fin <= ahora
                || actual.FechaInicio != periodo.Inicio || actual.FechaFin != periodo.Fin || precio != orden.PrecioPeriodoPropuesto
                || plan?.Codigo != orden.CodigoPlan || plan.Nombre != orden.NombrePlan || plan.MaxEmpresas != orden.MaxEmpresas
                || plan.MaxUsuarios != orden.MaxUsuarios || plan.MaxComprobantesMes != orden.MaxComprobantesMes || plan.PermiteApi != orden.PermiteApi)
            {
                return Resultado<bool>.Conflicto("La cotización venció o sus condiciones cambiaron. Solicita una nueva.");
            }

            if (orden.CambioAlFinalizar == true && orden.InicioPropuesto is { } inicio && orden.FinPropuesto is { } fin)
            {
                var descuento = await DescuentoRenovacionAsync(cuentaId.Value, periodo, orden.CodigoPlan, orden.Ciclo, precio.Value, inicio, fin, cancellationToken);
                if ((orden.DescuentoPromocional ?? 0) != descuento || orden.CreditoPropuesto != 0 || orden.CostoPropuesto != precio || orden.Importe != precio - descuento)
                {
                    return Resultado<bool>.Conflicto("La promoción o el importe cambiaron. Solicita una nueva cotización.");
                }
            }

            if (orden.CambioAlFinalizar == false)
            {
                if (orden.InicioPropuesto is null || orden.InicioPropuesto < periodo.Inicio || orden.InicioPropuesto >= periodo.Fin || periodo.Fin <= periodo.Inicio)
                {
                    return Resultado<bool>.Conflicto("El período de origen cambió. Solicita una nueva cotización.");
                }

                var proporcion = (decimal)(periodo.Fin - orden.InicioPropuesto.Value).Ticks / (periodo.Fin - periodo.Inicio).Ticks;
                var credito = decimal.Round((periodo.ValorParaCredito ?? periodo.Importe) * proporcion, 2, MidpointRounding.AwayFromZero);
                var costo = decimal.Round(orden.PrecioPeriodoPropuesto.Value * proporcion, 2, MidpointRounding.AwayFromZero);
                if (credito > costo || orden.CreditoPropuesto != credito || orden.CostoPropuesto != costo || orden.Importe != costo - credito)
                {
                    return Resultado<bool>.Conflicto("El crédito o el costo cambió. Solicita una nueva cotización.");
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

            return Resultado<bool>.Ok(true);
        }, cancellationToken);
    }

    /// <inheritdoc />
#pragma warning disable S3776
    public async Task<Resultado<OrdenContratacionDetalle>> CrearCambioAsync(int empresaId, Guid usuarioIdPublico, SolicitudOrdenCambio solicitud, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (solicitud is null || solicitud.ClaveIdempotencia == Guid.Empty || string.IsNullOrWhiteSpace(solicitud.CodigoPlan) || !Enum.IsDefined(solicitud.Ciclo) || solicitud.ImporteEsperado < 0)
        {
            return Resultado<OrdenContratacionDetalle>.Invalido("solicitud", "Selecciona el plan, confirma el importe y proporciona una clave de solicitud.");
        }

        if (!await empresas.EsPropietarioAsync(empresaId, usuarioIdPublico, cancellationToken))
        {
            return Resultado<OrdenContratacionDetalle>.Prohibido("Solo el propietario puede solicitar un cambio de plan.");
        }

        var cuentaId = await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken);
        if (cuentaId is null)
        {
            return Resultado<OrdenContratacionDetalle>.NoEncontrado(MensajeCuentaNoEncontrada);
        }

        return await empresas.EjecutarConBloqueoCuentaAsync(cuentaId.Value, async () =>
        {
            if (!await empresas.EsPropietarioAsync(empresaId, usuarioIdPublico, cancellationToken))
            {
                return Resultado<OrdenContratacionDetalle>.Prohibido("Solo el propietario activo puede solicitar un cambio de plan.");
            }

            var existente = await ordenes.BuscarPorClaveAsync(cuentaId.Value, solicitud.ClaveIdempotencia, cancellationToken);
            if (existente is not null)
            {
                return ResponderCambio(existente, solicitud);
            }

            var cotizacion = await cambios.ConsultarAsync(empresaId, usuarioIdPublico, new SolicitudCotizacionCambio(solicitud.CodigoPlan, solicitud.Ciclo, solicitud.AlFinalizar), cancellationToken);
            if (!cotizacion.Exito || cotizacion.Valor.ImporteReferencial != solicitud.ImporteEsperado)
            {
                return Resultado<OrdenContratacionDetalle>.Conflicto("La cotización cambió o ya no está disponible. Consulta nuevamente antes de continuar.");
            }

            if (opciones.MinutosVigencia is <= 0 or > 525600)
            {
                return Resultado<OrdenContratacionDetalle>.Conflicto("La vigencia de la cotización no está configurada correctamente.");
            }

            var periodo = (await suscripciones.VigenteAsync(cuentaId.Value, cancellationToken))?.PeriodoContratado;
            var planes = await suscripciones.ListarPlanesAsync(cancellationToken);
            var plan = planes.FirstOrDefault(x => x.Codigo == cotizacion.Valor.CodigoPlan);
            if (periodo is null || plan is null || (solicitud.Ciclo == CicloFacturacion.Mensual ? plan.PrecioMensual : plan.PrecioAnual) != cotizacion.Valor.PrecioPeriodo)
            {
                return Resultado<OrdenContratacionDetalle>.Conflicto("El período o el plan cambió. Consulta nuevamente.");
            }

            if (solicitud.AlFinalizar && await DescuentoRenovacionAsync(cuentaId.Value, periodo, plan.Codigo, solicitud.Ciclo.ToString(), cotizacion.Valor.PrecioPeriodo, cotizacion.Valor.InicioPropuesto, cotizacion.Valor.FinPropuesto, cancellationToken) != cotizacion.Valor.DescuentoPromocional)
            {
                return Resultado<OrdenContratacionDetalle>.Conflicto("La promoción cambió. Consulta nuevamente antes de continuar.");
            }

            var orden = new OrdenContratacion
            {
                CuentaId = cuentaId.Value,
                PlanId = plan.Id,
                CodigoPlan = plan.Codigo,
                NombrePlan = plan.Nombre,
                Ciclo = solicitud.Ciclo.ToString(),
                Importe = cotizacion.Valor.ImporteReferencial,
                MaxEmpresas = plan.MaxEmpresas,
                MaxUsuarios = plan.MaxUsuarios,
                MaxComprobantesMes = plan.MaxComprobantesMes,
                PermiteApi = plan.PermiteApi,
                ClaveIdempotencia = solicitud.ClaveIdempotencia,
                PeriodoOrigenId = periodo.Id,
                CambioAlFinalizar = solicitud.AlFinalizar,
                InicioPropuesto = cotizacion.Valor.InicioPropuesto,
                FinPropuesto = cotizacion.Valor.FinPropuesto,
                CreditoPropuesto = cotizacion.Valor.CreditoNoConsumido,
                CostoPropuesto = cotizacion.Valor.CostoProporcional,
                DescuentoPromocional = cotizacion.Valor.DescuentoPromocional,
                CotizacionVenceEl = new[] { cotizacion.Valor.ConsultadoEl.AddMinutes(opciones.MinutosVigencia), periodo.Fin }.Min(),
                PrecioPeriodoPropuesto = cotizacion.Valor.PrecioPeriodo
            };
            return ResponderCambio(await ordenes.CrearAsync(orden, cancellationToken), solicitud);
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

    private static Resultado<OrdenContratacionDetalle> ResponderCambio(OrdenContratacion orden, SolicitudOrdenCambio solicitud)
    {
        if (orden.PeriodoOrigenId is null || orden.CambioAlFinalizar != solicitud.AlFinalizar || !string.Equals(orden.CodigoPlan, solicitud.CodigoPlan.Trim(), StringComparison.OrdinalIgnoreCase)
            || orden.Ciclo != solicitud.Ciclo.ToString() || orden.Importe != solicitud.ImporteEsperado)
        {
            return Resultado<OrdenContratacionDetalle>.Conflicto("Esta clave ya corresponde a otra solicitud. Genera una nueva clave para continuar.");
        }

        return Resultado<OrdenContratacionDetalle>.Ok(Mapear(orden));
    }

    /// <inheritdoc />
    public async Task<Resultado<Pagina<OrdenContratacionResumen>>> ListarAsync(int empresaId, Guid usuarioIdPublico, int numeroPagina, int tamano, CancellationToken cancellationToken = default)
    {
        if (numeroPagina < 1 || tamano is < 1 or > 100 || (long)(numeroPagina - 1) * tamano > int.MaxValue)
        {
            return Resultado<Pagina<OrdenContratacionResumen>>.Invalido("paginacion", "Indica una página válida y un tamaño entre 1 y 100.");
        }

        if (!await empresas.EsPropietarioAsync(empresaId, usuarioIdPublico, cancellationToken))
        {
            return Resultado<Pagina<OrdenContratacionResumen>>.Prohibido("Solo el propietario puede consultar las órdenes de la cuenta.");
        }

        var cuentaId = await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken);
        if (cuentaId is null)
        {
            return Resultado<Pagina<OrdenContratacionResumen>>.NoEncontrado(MensajeCuentaNoEncontrada);
        }

        var (registros, total) = await ordenes.ListarAsync(cuentaId.Value, numeroPagina, tamano, cancellationToken);
        var items = registros.Select(x => new OrdenContratacionResumen(Mapear(x.Orden), x.Intento?.Estado, x.Intento?.Medio, x.Intento?.ExpiraEl, x.Pago is not null, x.Pago is not null && x.Periodo is null, x.Periodo?.Inicio, x.Periodo?.Fin, ValidadorCondicionesCupon.Mapear(x.Orden, x.Redencion), x.Redencion?.Estado, x.Voucher is null ? null : new VoucherDetalle(x.Voucher.IdPublico, x.Voucher.PendienteRevision, x.Voucher.CreadoEl, x.Voucher.Aprobado, x.Voucher.ResueltoEl, x.Voucher.MotivoResolucion, x.Voucher.DestinoTransferencia?.IdPublico, x.Voucher.DestinoTransferencia?.Activo), x.Pago is null || (!x.Pago.RevisionRequerida && x.Pago.CentimosDevueltos == 0 && !x.Pago.DisputaDetectada && !x.Pago.ReversionDetectada) ? null : new IncidenciaPagoCliente(x.Pago.RevisionRequerida, x.Pago.CentimosDevueltos / 100m, x.Pago.DisputaDetectada, x.Pago.ReversionDetectada))).ToList();

        return Resultado<Pagina<OrdenContratacionResumen>>.Ok(new Pagina<OrdenContratacionResumen>(items, total, numeroPagina, tamano));
    }

    /// <inheritdoc />
#pragma warning disable S3776
    public async Task<Resultado<OrdenContratacionDetalle>> CrearAsync(int empresaId, Guid usuarioIdPublico, SolicitudOrdenContratacion solicitud, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (solicitud is null || solicitud.ClaveIdempotencia == Guid.Empty || string.IsNullOrWhiteSpace(solicitud.CodigoPlan) || !Enum.IsDefined(solicitud.Ciclo) || solicitud.ImporteEsperado <= 0)
        {
            return Resultado<OrdenContratacionDetalle>.Invalido("solicitud", "Selecciona un plan y ciclo válidos, confirma el precio y proporciona una clave de solicitud.");
        }

        if (!await empresas.EsPropietarioAsync(empresaId, usuarioIdPublico, cancellationToken))
        {
            return Resultado<OrdenContratacionDetalle>.Prohibido("Solo el propietario de la cuenta puede solicitar un plan.");
        }

        var cuentaId = await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken);
        if (cuentaId is null)
        {
            return Resultado<OrdenContratacionDetalle>.NoEncontrado(MensajeCuentaNoEncontrada);
        }

        return await empresas.EjecutarConBloqueoCuentaAsync(cuentaId.Value, async () =>
        {
            if (!await empresas.EsPropietarioAsync(empresaId, usuarioIdPublico, cancellationToken))
            {
                return Resultado<OrdenContratacionDetalle>.Prohibido("Solo el propietario activo puede solicitar un plan.");
            }

            var existente = await ordenes.BuscarPorClaveAsync(cuentaId.Value, solicitud.ClaveIdempotencia, cancellationToken);
            if (existente is not null)
            {
                if (await cupones.OrdenTieneCuponAsync(existente.Id, cancellationToken))
                {
                    return Resultado<OrdenContratacionDetalle>.Conflicto("Esta clave ya corresponde a una orden con cupón.");
                }

                return ResponderOrden(existente, solicitud);
            }

            var cotizacion = await cotizaciones.ConsultarAsync(empresaId, usuarioIdPublico, new SolicitudCotizacionPlan(solicitud.CodigoPlan, solicitud.Ciclo), cancellationToken);
            if (!cotizacion.Exito)
            {
                return Resultado<OrdenContratacionDetalle>.Conflicto(cotizacion.Mensaje ?? "No se puede contratar el plan solicitado.");
            }

            if (cotizacion.Valor.ImporteReferencial != solicitud.ImporteEsperado)
            {
                return Resultado<OrdenContratacionDetalle>.Conflicto("El precio cambió. Consulta nuevamente el plan antes de continuar.");
            }

            var planes = await suscripciones.ListarPlanesAsync(cancellationToken);
            var plan = planes.FirstOrDefault(p => p.Codigo == cotizacion.Valor.CodigoPlan);
            var precioActual = solicitud.Ciclo == CicloFacturacion.Mensual ? plan?.PrecioMensual : plan?.PrecioAnual;
            if (plan is null || precioActual != solicitud.ImporteEsperado)
            {
                return Resultado<OrdenContratacionDetalle>.Conflicto("El plan cambió. Consulta nuevamente antes de continuar.");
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
                return Resultado<OrdenContratacionDetalle>.Conflicto("Esta clave ya corresponde a una orden con cupón.");
            }

            return ResponderOrden(guardada, solicitud);
        }, cancellationToken);
    }

    private static Resultado<OrdenContratacionDetalle> ResponderOrden(OrdenContratacion orden, SolicitudOrdenContratacion solicitud)
    {
        if (orden.PeriodoOrigenId is not null || !string.Equals(orden.CodigoPlan, solicitud.CodigoPlan.Trim(), StringComparison.OrdinalIgnoreCase)
            || !string.Equals(orden.Ciclo, solicitud.Ciclo.ToString(), StringComparison.Ordinal)
            || orden.Importe != solicitud.ImporteEsperado)
        {
            return Resultado<OrdenContratacionDetalle>.Conflicto("Esta clave ya corresponde a otra solicitud. Genera una nueva clave para continuar.");
        }

        return Resultado<OrdenContratacionDetalle>.Ok(Mapear(orden));
    }

    private static OrdenContratacionDetalle Mapear(OrdenContratacion orden)
    {
        return new OrdenContratacionDetalle(orden.IdPublico, orden.CodigoPlan, orden.NombrePlan, Enum.Parse<CicloFacturacion>(orden.Ciclo), orden.Importe, orden.CreadoEl, orden.MaxEmpresas, orden.MaxUsuarios, orden.MaxComprobantesMes, orden.PermiteApi, orden.CambioAlFinalizar, orden.InicioPropuesto, orden.FinPropuesto, orden.CreditoPropuesto, orden.CostoPropuesto, orden.CotizacionVenceEl, orden.PrecioPeriodoPropuesto, orden.DescuentoPromocional);
    }
}