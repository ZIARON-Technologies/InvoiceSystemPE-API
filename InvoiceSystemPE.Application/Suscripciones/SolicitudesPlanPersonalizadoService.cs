using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Registra y consulta las necesidades comerciales del titular de una cuenta.</summary>
public sealed class SolicitudesPlanPersonalizadoService(IRepositorioEmpresas empresas, IRepositorioSeguridad seguridad, IRepositorioSolicitudesPlanPersonalizado solicitudes, TimeProvider reloj) : ISolicitudesPlanPersonalizadoService
{
    /// <summary>Registra una solicitud idempotente sin contratar ni cobrar.</summary>
    public async Task<ApiResponse<SolicitudPlanPersonalizadoDetalle>> RegistrarAsync(int empresaId, Guid usuarioId, SolicitudPlanPersonalizadoEntrada entrada, CancellationToken cancellationToken = default)
    {
        if (entrada is null || entrada.ClaveIdempotencia == Guid.Empty || entrada.Empresas <= 0 || entrada.Usuarios <= 0 || entrada.ComprobantesMensuales <= 0 || entrada.Detalle?.Length > 1000 || entrada.Detalle?.Any(char.IsControl) == true)
        {
            return ApiResponse<SolicitudPlanPersonalizadoDetalle>.Invalid("solicitud", AppResponseMessages.BusinessErrors.Validation125, AppResponseCodes.Messages.BusinessErrors.Validation125);
        }

        var cuenta = await CuentaPropiaAsync(empresaId, usuarioId, cancellationToken);
        if (cuenta is null)
        {
            return ApiResponse<SolicitudPlanPersonalizadoDetalle>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden047, AppResponseCodes.Messages.BusinessErrors.Forbidden047);
        }

        var nueva = new SolicitudPlanPersonalizado { CuentaId = cuenta.Value, SolicitadoPor = usuarioId, ClaveIdempotencia = entrada.ClaveIdempotencia, Empresas = entrada.Empresas, Usuarios = entrada.Usuarios, ComprobantesMensuales = entrada.ComprobantesMensuales, RequiereApi = entrada.RequiereApi, Detalle = entrada.Detalle?.Trim(), SolicitadoEl = reloj.GetUtcNow().UtcDateTime };
        var guardada = await solicitudes.RegistrarAsync(nueva, cancellationToken);
        if (guardada is null || guardada.SolicitadoPor != usuarioId || guardada.Empresas != nueva.Empresas || guardada.Usuarios != nueva.Usuarios || guardada.ComprobantesMensuales != nueva.ComprobantesMensuales || guardada.RequiereApi != nueva.RequiereApi || guardada.Detalle != nueva.Detalle)
        {
            return ApiResponse<SolicitudPlanPersonalizadoDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict160, AppResponseCodes.Messages.BusinessErrors.Conflict160);
        }

        return ApiResponse<SolicitudPlanPersonalizadoDetalle>.Ok(Mapear(guardada), AppResponseMessages.EndpointOperations.SolicitudesPlanPersonalizadoRegistrar, AppResponseCodes.Messages.EndpointOperations.SolicitudesPlanPersonalizadoRegistrar);
    }

    /// <summary>Retira una solicitud sin propuesta aceptada.</summary>
    public async Task<ApiResponse<bool>> RetirarAsync(int empresaId, Guid usuarioId, Guid solicitudId, CancellationToken cancellationToken = default)
    {
        if (solicitudId == Guid.Empty)
        {
            return ApiResponse<bool>.Invalid("solicitud", AppResponseMessages.BusinessErrors.Validation088, AppResponseCodes.Messages.BusinessErrors.Validation088);
        }

        var cuenta = await CuentaPropiaAsync(empresaId, usuarioId, cancellationToken);
        if (cuenta is null)
        {
            return ApiResponse<bool>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden048, AppResponseCodes.Messages.BusinessErrors.Forbidden048);
        }

        var retirada = await solicitudes.RetirarAsync(cuenta.Value, solicitudId, usuarioId, reloj.GetUtcNow().UtcDateTime, cancellationToken);
        return retirada ? ApiResponse<bool>.Ok(true, AppResponseMessages.EndpointOperations.SolicitudesPlanPersonalizadoRetirar, AppResponseCodes.Messages.EndpointOperations.SolicitudesPlanPersonalizadoRetirar) : ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict161, AppResponseCodes.Messages.BusinessErrors.Conflict161);
    }

    /// <summary>Consulta solicitudes de la cuenta por cursor.</summary>
    public async Task<ApiResponse<IReadOnlyList<SolicitudPlanPersonalizadoDetalle>>> ListarAsync(int empresaId, Guid usuarioId, long antesDe, int limite, CancellationToken cancellationToken = default)
    {
        if (antesDe < 0 || limite is < 1 or > 100)
        {
            return ApiResponse<IReadOnlyList<SolicitudPlanPersonalizadoDetalle>>.Invalid("paginacion", AppResponseMessages.BusinessErrors.Validation124, AppResponseCodes.Messages.BusinessErrors.Validation124);
        }

        var cuenta = await CuentaPropiaAsync(empresaId, usuarioId, cancellationToken);
        if (cuenta is null)
        {
            return ApiResponse<IReadOnlyList<SolicitudPlanPersonalizadoDetalle>>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden049, AppResponseCodes.Messages.BusinessErrors.Forbidden049);
        }

        var lista = await solicitudes.ListarAsync(cuenta.Value, antesDe, limite, cancellationToken);
        return ApiResponse<IReadOnlyList<SolicitudPlanPersonalizadoDetalle>>.Ok([.. lista.Select(Mapear)], AppResponseMessages.EndpointOperations.SolicitudesPlanPersonalizadoListar, AppResponseCodes.Messages.EndpointOperations.SolicitudesPlanPersonalizadoListar);
    }

    private async Task<int?> CuentaPropiaAsync(int empresaId, Guid usuarioId, CancellationToken cancellationToken)
    {
        return await empresas.EsPropietarioAsync(empresaId, usuarioId, cancellationToken) ? await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken) : null;
    }

    private static SolicitudPlanPersonalizadoDetalle Mapear(SolicitudPlanPersonalizado x)
    {
        return new SolicitudPlanPersonalizadoDetalle(x.IdPublico, x.Id, x.Empresas, x.Usuarios, x.ComprobantesMensuales, x.RequiereApi, x.Detalle, x.SolicitadoEl, x.RetiradaEl, x.CerradaEl, x.MotivoCierre);
    }
}