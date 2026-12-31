using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Simula el precio de una mejora personalizada inmediata sin crear una orden.</summary>
public sealed class CotizacionPropuestaInmediataService(IRepositorioEmpresas empresas, IRepositorioSeguridad seguridad, IRepositorioSuscripciones suscripciones, IRepositorioSolicitudesPlanPersonalizado solicitudes, TimeProvider reloj) : ICotizacionPropuestaInmediataService
{
    /// <summary>Calcula el crédito proporcional y el costo de la propuesta aceptada.</summary>
    public async Task<ApiResponse<CotizacionPropuestaInmediata>> ConsultarAsync(int empresaId, Guid usuarioId, Guid solicitudId, CancellationToken cancellationToken = default)
    {
        if (solicitudId == Guid.Empty)
        {
            return ApiResponse<CotizacionPropuestaInmediata>.Invalid("solicitud", AppResponseMessages.BusinessErrors.Validation088, AppResponseCodes.Messages.BusinessErrors.Validation088);
        }

        if (!await empresas.EsPropietarioAsync(empresaId, usuarioId, cancellationToken))
        {
            return ApiResponse<CotizacionPropuestaInmediata>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden024, AppResponseCodes.Messages.BusinessErrors.Forbidden024);
        }

        var cuenta = await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken);
        var propuesta = cuenta is null ? null : await solicitudes.ObtenerPropuestaAsync(cuenta.Value, solicitudId, cancellationToken);
        var actual = cuenta is null ? null : await suscripciones.VigenteAsync(cuenta.Value, cancellationToken);
        var periodo = actual?.PeriodoContratado;
        var ahora = reloj.GetUtcNow().UtcDateTime;
        if (propuesta is null || propuesta.AceptadoPor != usuarioId || propuesta.AceptadoEl is null || propuesta.AceptadoEl > ahora || propuesta.VenceEl <= ahora || propuesta.ReemplazadaEl is not null || propuesta.Solicitud.RetiradaEl is not null
            || actual?.Estado != EstadoSuscripcion.Activa || periodo is null || periodo.BloqueadoPorPago || periodo.Inicio > ahora || periodo.Fin <= ahora || periodo.Fin <= periodo.Inicio
            || actual.FechaInicio != periodo.Inicio || actual.FechaFin != periodo.Fin)
        {
            return ApiResponse<CotizacionPropuestaInmediata>.Conflict(AppResponseMessages.BusinessErrors.Conflict094, AppResponseCodes.Messages.BusinessErrors.Conflict094);
        }

        if (await suscripciones.CreditoObservadoAsync(cuenta.Value, periodo.Id, cancellationToken))
        {
            return ApiResponse<CotizacionPropuestaInmediata>.Conflict(AppResponseMessages.BusinessErrors.Conflict089, AppResponseCodes.Messages.BusinessErrors.Conflict089);
        }

        var calculo = CalculoMejoraPersonalizada.Calcular(periodo, propuesta, ahora);
        if (calculo is null)
        {
            return ApiResponse<CotizacionPropuestaInmediata>.Conflict(AppResponseMessages.BusinessErrors.Conflict095, AppResponseCodes.Messages.BusinessErrors.Conflict095);
        }

        var (credito, costo) = calculo.Value;
        return ApiResponse<CotizacionPropuestaInmediata>.Ok(new CotizacionPropuestaInmediata(propuesta.IdPublico, ahora, periodo.Fin, propuesta.Precio, credito, costo, costo - credito), AppResponseMessages.EndpointOperations.SolicitudesPlanPersonalizadoCotizarInmediata, AppResponseCodes.Messages.EndpointOperations.SolicitudesPlanPersonalizadoCotizarInmediata);
    }

}