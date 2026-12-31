using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Calcula de forma informativa la cobertura promocional de una renovación del mismo plan.</summary>
public sealed class CotizacionRenovacionPromocionalService(ICotizacionCambioService cambios, IRepositorioSeguridad seguridad, IRepositorioSuscripciones suscripciones, IRepositorioCupones cupones) : ICotizacionRenovacionPromocionalService
{
    /// <summary>Consulta una renovación sin reservar, cobrar ni modificar la suscripción.</summary>
    public async Task<ApiResponse<CotizacionRenovacionPromocional>> ConsultarAsync(int empresaId, Guid usuarioId, SolicitudCotizacionCambio solicitud, CancellationToken cancellationToken = default)
    {
        if (solicitud is null || !solicitud.AlFinalizar)
        {
            return ApiResponse<CotizacionRenovacionPromocional>.Invalid("solicitud", AppResponseMessages.BusinessErrors.Validation089, AppResponseCodes.Messages.BusinessErrors.Validation089);
        }

        var baseCambio = await cambios.ConsultarAsync(empresaId, usuarioId, solicitud, cancellationToken);
        if (!baseCambio.Status)
        {
            return ApiResponse<CotizacionRenovacionPromocional>.Conflict(baseCambio.Message ?? AppResponseMessages.Availability.RenewalConsultationFailed, baseCambio.MessageCode ?? (baseCambio.Message is null ? AppResponseCodes.Messages.Availability.RenewalConsultationFailed : null));
        }

        var cuentaId = await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken);
        var actual = cuentaId is null ? null : await suscripciones.VigenteAsync(cuentaId.Value, cancellationToken);
        var periodo = actual?.PeriodoContratado;
        if (periodo is null || !string.Equals(periodo.CodigoPlan, baseCambio.Value.CodigoPlan, StringComparison.Ordinal) || periodo.Ciclo != solicitud.Ciclo)
        {
            return ApiResponse<CotizacionRenovacionPromocional>.Conflict(AppResponseMessages.BusinessErrors.Conflict096, AppResponseCodes.Messages.BusinessErrors.Conflict096);
        }

        var promocion = await cupones.ObtenerPromocionPeriodoAsync(cuentaId.Value, periodo.Id, cancellationToken);
        if (promocion is null)
        {
            return ApiResponse<CotizacionRenovacionPromocional>.NotFound(AppResponseMessages.BusinessErrors.NotFound030, AppResponseCodes.Messages.BusinessErrors.NotFound030);
        }

        var cotizacion = baseCambio.Value;
        var (descuento, finCobertura) = CalculoDescuentoCupon.CalcularPeriodo(promocion.Porcentaje, promocion.DuracionDias, promocion.DuracionMeses, cotizacion.PrecioPeriodo, promocion.InicioUtc, cotizacion.InicioPropuesto, cotizacion.FinPropuesto);
        return ApiResponse<CotizacionRenovacionPromocional>.Ok(new CotizacionRenovacionPromocional(cotizacion.CodigoPlan, solicitud.Ciclo, cotizacion.InicioPropuesto, cotizacion.FinPropuesto, promocion.Codigo, promocion.Porcentaje, cotizacion.PrecioPeriodo, descuento, cotizacion.PrecioPeriodo - descuento, finCobertura));
    }
}