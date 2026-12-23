using InvoiceSystemPE.Common;
using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Simula cambios sin crear órdenes, pagos ni suscripciones.</summary>
public sealed class CotizacionCambioService(IRepositorioEmpresas empresas, IRepositorioSeguridad seguridad, IRepositorioSuscripciones suscripciones, TimeProvider reloj, IRepositorioCupones cupones) : ICotizacionCambioService
{
    /// <inheritdoc />
#pragma warning disable S3776
    public async Task<ApiResponse<CotizacionCambio>> ConsultarAsync(int empresaId, Guid usuarioIdPublico, SolicitudCotizacionCambio solicitud, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (solicitud is null || string.IsNullOrWhiteSpace(solicitud.CodigoPlan) || !Enum.IsDefined(solicitud.Ciclo))
        {
            return ApiResponse<CotizacionCambio>.Invalid("plan", AppResponseMessages.BusinessErrors.Validation083, AppResponseCodes.Messages.BusinessErrors.Validation083);
        }

        if (!await empresas.EsPropietarioAsync(empresaId, usuarioIdPublico, cancellationToken))
        {
            return ApiResponse<CotizacionCambio>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden022, AppResponseCodes.Messages.BusinessErrors.Forbidden022);
        }

        var cuentaId = await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken);
        var actual = cuentaId is null ? null : await suscripciones.VigenteAsync(cuentaId.Value, cancellationToken);
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var periodo = actual?.PeriodoContratado;
        if (actual is null || actual.Estado != EstadoSuscripcion.Activa || periodo is null || periodo.BloqueadoPorPago || actual.FechaInicio != periodo.Inicio || actual.FechaFin != periodo.Fin || periodo.Inicio > ahora || periodo.Fin <= ahora || periodo.Fin <= periodo.Inicio || (periodo.ValorParaCredito ?? periodo.Importe) < 0 || (periodo.PrecioReferenciaCiclo ?? periodo.Importe) < 0 || periodo.Moneda != "PEN")
        {
            return ApiResponse<CotizacionCambio>.Conflict(AppResponseMessages.BusinessErrors.Conflict088, AppResponseCodes.Messages.BusinessErrors.Conflict088);
        }

        var planes = await suscripciones.ListarPlanesAsync(cancellationToken);
        var plan = planes.FirstOrDefault(x => string.Equals(x.Codigo, solicitud.CodigoPlan.Trim(), StringComparison.OrdinalIgnoreCase));
        if (plan is null)
        {
            return ApiResponse<CotizacionCambio>.NotFound(AppResponseMessages.BusinessErrors.NotFound027, AppResponseCodes.Messages.BusinessErrors.NotFound027);
        }

        var precio = solicitud.Ciclo == CicloFacturacion.Mensual ? plan.PrecioMensual : plan.PrecioAnual;
        if (precio <= 0)
        {
            return ApiResponse<CotizacionCambio>.Invalid("plan", AppResponseMessages.BusinessErrors.Validation084, AppResponseCodes.Messages.BusinessErrors.Validation084);
        }

        if (solicitud.AlFinalizar)
        {
            var fin = solicitud.Ciclo == CicloFacturacion.Mensual ? periodo.Fin.AddMonths(1) : periodo.Fin.AddYears(1);
            decimal descuento = 0;
            if (periodo.CodigoPlan == plan.Codigo && periodo.Ciclo == solicitud.Ciclo)
            {
                var promocion = await cupones.ObtenerPromocionPeriodoAsync(cuentaId.Value, periodo.Id, cancellationToken);
                if (promocion is not null)
                {
                    (descuento, _) = InvoiceSystemPE.Domain.Entities.CalculoDescuentoCupon.CalcularPeriodo(promocion.Porcentaje, promocion.DuracionDias, promocion.DuracionMeses, precio, promocion.InicioUtc, periodo.Fin, fin);
                }
            }

            return ApiResponse<CotizacionCambio>.Ok(new CotizacionCambio(plan.Codigo, plan.Nombre, solicitud.Ciclo, true, ahora, periodo.Fin, fin, precio, 0, precio, precio - descuento, descuento), AppResponseMessages.EndpointOperations.SuscripcionCotizarCambio, AppResponseCodes.Messages.EndpointOperations.SuscripcionCotizarCambio);
        }

        if (await suscripciones.CreditoObservadoAsync(cuentaId.Value, periodo.Id, cancellationToken))
        {
            return ApiResponse<CotizacionCambio>.Conflict(AppResponseMessages.BusinessErrors.Conflict089, AppResponseCodes.Messages.BusinessErrors.Conflict089);
        }

        if (solicitud.Ciclo != periodo.Ciclo || precio <= (periodo.PrecioReferenciaCiclo ?? periodo.Importe) || string.Equals(plan.Codigo, periodo.CodigoPlan, StringComparison.OrdinalIgnoreCase))
        {
            return ApiResponse<CotizacionCambio>.Conflict(AppResponseMessages.BusinessErrors.Conflict090, AppResponseCodes.Messages.BusinessErrors.Conflict090);
        }

        if (!ConservaLimite(periodo.MaxEmpresas, plan.MaxEmpresas) || !ConservaLimite(periodo.MaxUsuarios, plan.MaxUsuarios)
            || !ConservaLimite(periodo.MaxComprobantesMes, plan.MaxComprobantesMes) || periodo.PermiteApi && !plan.PermiteApi)
        {
            return ApiResponse<CotizacionCambio>.Conflict(AppResponseMessages.BusinessErrors.Conflict091, AppResponseCodes.Messages.BusinessErrors.Conflict091);
        }

        // Se usa el tiempo real restante y se redondea cada componente a céntimos antes de calcular el saldo.
        var proporcion = (decimal)(periodo.Fin - ahora).Ticks / (periodo.Fin - periodo.Inicio).Ticks;
        var credito = decimal.Round((periodo.ValorParaCredito ?? periodo.Importe) * proporcion, 2, MidpointRounding.AwayFromZero);
        var costo = decimal.Round(precio * proporcion, 2, MidpointRounding.AwayFromZero);
        if (credito > costo)
        {
            return ApiResponse<CotizacionCambio>.Conflict(AppResponseMessages.BusinessErrors.Conflict092, AppResponseCodes.Messages.BusinessErrors.Conflict092);
        }

        var importe = costo - credito;

        return ApiResponse<CotizacionCambio>.Ok(new CotizacionCambio(plan.Codigo, plan.Nombre, solicitud.Ciclo, false, ahora, ahora, periodo.Fin, precio, credito, costo, importe), AppResponseMessages.EndpointOperations.SuscripcionCotizarCambio, AppResponseCodes.Messages.EndpointOperations.SuscripcionCotizarCambio);
    }

    /// <summary>El destino conserva un límite si es ilimitado o iguala o supera al anterior.</summary>
    private static bool ConservaLimite(int? anterior, int? destino)
    {
        return destino is null || anterior is not null && destino >= anterior;
    }
}