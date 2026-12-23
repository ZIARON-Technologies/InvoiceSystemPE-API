using InvoiceSystemPE.Common;
using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Calcula un descuento proporcional referencial para el primer período de contratación.</summary>
public sealed class CotizacionCuponService(ICotizacionPlanesService cotizaciones, IRepositorioSeguridad seguridad, IRepositorioCupones cupones, TimeProvider reloj) : ICotizacionCuponService
{
    /// <inheritdoc />
    public async Task<ApiResponse<CotizacionCupon>> ConsultarAsync(int empresaId, Guid usuarioIdPublico, SolicitudCotizacionCupon solicitud, CancellationToken cancellationToken = default)
    {
        var codigo = solicitud?.CodigoCupon?.Trim().ToUpperInvariant();
        if (solicitud is null || string.IsNullOrWhiteSpace(codigo) || codigo.Length > 40 || codigo.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-'))
        {
            return ApiResponse<CotizacionCupon>.Invalid("cupon", AppResponseMessages.BusinessErrors.Validation085, AppResponseCodes.Messages.BusinessErrors.Validation085);
        }

        var basePlan = await cotizaciones.ConsultarAsync(empresaId, usuarioIdPublico, new SolicitudCotizacionPlan(solicitud.CodigoPlan, solicitud.Ciclo), cancellationToken);
        if (!basePlan.Status)
        {
            return basePlan.FailureType switch
            {
                ErrorType.Forbidden => ApiResponse<CotizacionCupon>.Forbidden(basePlan.Message, basePlan.MessageCode),
                ErrorType.NotFound => ApiResponse<CotizacionCupon>.NotFound(basePlan.Message, basePlan.MessageCode),
                ErrorType.Invalid => ApiResponse<CotizacionCupon>.Invalid(basePlan.FieldErrors, basePlan.MessageCode, basePlan.MessageCodes),
                _ => ApiResponse<CotizacionCupon>.Conflict(basePlan.Message ?? AppResponseMessages.Availability.PlanConsultationFailed, basePlan.MessageCode ?? (basePlan.Message is null ? AppResponseCodes.Messages.Availability.PlanConsultationFailed : null))
            };
        }

        var cuentaId = await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken);
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var cupon = cuentaId is null ? null : await cupones.ObtenerDisponibleAsync(codigo, cuentaId.Value, basePlan.Value.CodigoPlan, ahora, cancellationToken);
        if (cupon is null)
        {
            return ApiResponse<CotizacionCupon>.NotFound(AppResponseMessages.BusinessErrors.NotFound028, AppResponseCodes.Messages.BusinessErrors.NotFound028);
        }

        var (descuento, fin, finCobertura) = CalculoDescuentoCupon.Calcular(cupon, solicitud.Ciclo, basePlan.Value.ImporteReferencial, ahora);

        return ApiResponse<CotizacionCupon>.Ok(new CotizacionCupon(basePlan.Value.CodigoPlan, basePlan.Value.NombrePlan, solicitud.Ciclo, cupon.Codigo, cupon.Porcentaje, basePlan.Value.ImporteReferencial, descuento, basePlan.Value.ImporteReferencial - descuento, ahora, fin, finCobertura, true), AppResponseMessages.EndpointOperations.SuscripcionCotizarCupon, AppResponseCodes.Messages.EndpointOperations.SuscripcionCotizarCupon);
    }
}