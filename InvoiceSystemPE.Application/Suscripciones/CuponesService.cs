using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Valida reglas promocionales antes de guardarlas y auditarlas.</summary>
public sealed class CuponesService(IRepositorioCupones cupones, IRepositorioUsuarios usuarios, TimeProvider reloj) : ICuponesService
{
    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<CuponPromocionalDetalle>>> ListarAsync(CancellationToken cancellationToken = default)
    {
        return ApiResponse<IReadOnlyList<CuponPromocionalDetalle>>.Ok([.. (await cupones.ListarAsync(cancellationToken)).Select(Mapear)], AppResponseMessages.EndpointOperations.PlataformaCuponesListar, AppResponseCodes.Messages.EndpointOperations.PlataformaCuponesListar);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<CuponPromocionalDetalle>> CrearAsync(Guid operadorId, SolicitudCuponPromocional solicitud, CancellationToken cancellationToken = default)
    {
        var codigo = solicitud?.Codigo?.Trim().ToUpperInvariant();
        var plan = solicitud?.CodigoPlan?.Trim().ToUpperInvariant();
        if (solicitud is null || string.IsNullOrEmpty(codigo) || codigo.Length > 40 || codigo.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-')
            || solicitud.Porcentaje <= 0 || solicitud.Porcentaje > 100 || decimal.Round(solicitud.Porcentaje, 2) != solicitud.Porcentaje
            || solicitud.VigenteDesde.Kind != DateTimeKind.Utc || solicitud.VigenteHasta is { } hasta && (hasta.Kind != DateTimeKind.Utc || hasta <= solicitud.VigenteDesde)
            || solicitud.DuracionDias is <= 0 || solicitud.DuracionMeses is <= 0 || solicitud.DuracionDias is not null && solicitud.DuracionMeses is not null
            || solicitud.MaxUsos is <= 0 || solicitud.CuentaIdPublico == Guid.Empty
            || plan is { Length: > 20 } || plan is not null && (plan.Length == 0 || plan.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-')))
        {
            return ApiResponse<CuponPromocionalDetalle>.Invalid("cupon", AppResponseMessages.BusinessErrors.Validation090, AppResponseCodes.Messages.BusinessErrors.Validation090);
        }

        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true })
        {
            return ApiResponse<CuponPromocionalDetalle>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden021, AppResponseCodes.Messages.BusinessErrors.Forbidden021);
        }

        var cupon = new CuponPromocional { Codigo = codigo, Porcentaje = solicitud.Porcentaje, VigenteDesde = solicitud.VigenteDesde, VigenteHasta = solicitud.VigenteHasta, DuracionDias = solicitud.DuracionDias, DuracionMeses = solicitud.DuracionMeses, MaxUsos = solicitud.MaxUsos };
        var auditoria = new Auditoria { UsuarioId = operador.Id, Accion = "plataforma.cupones.crear", Entidad = nameof(CuponPromocional), EntidadId = cupon.IdPublico.ToString(), Fecha = reloj.GetUtcNow().UtcDateTime };
        if (!await cupones.CrearAsync(cupon, plan, solicitud.CuentaIdPublico, auditoria, cancellationToken))
        {
            return ApiResponse<CuponPromocionalDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict097, AppResponseCodes.Messages.BusinessErrors.Conflict097);
        }

        return ApiResponse<CuponPromocionalDetalle>.Ok(new CuponPromocionalDetalle(cupon.IdPublico, cupon.Codigo, cupon.Porcentaje, cupon.VigenteDesde, cupon.VigenteHasta, cupon.DuracionDias, cupon.DuracionMeses, cupon.MaxUsos, plan, solicitud.CuentaIdPublico, cupon.Activo, cupon.CreadoEl), AppResponseMessages.EndpointOperations.PlataformaCuponesCrear, AppResponseCodes.Messages.EndpointOperations.PlataformaCuponesCrear);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> DesactivarAsync(Guid operadorId, Guid idPublico, CancellationToken cancellationToken = default)
    {
        if (idPublico == Guid.Empty)
        {
            return ApiResponse<bool>.Invalid("cupon", AppResponseMessages.BusinessErrors.Validation091, AppResponseCodes.Messages.BusinessErrors.Validation091);
        }

        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true })
        {
            return ApiResponse<bool>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden021, AppResponseCodes.Messages.BusinessErrors.Forbidden021);
        }

        var auditoria = new Auditoria { UsuarioId = operador.Id, Accion = "plataforma.cupones.desactivar", Entidad = nameof(CuponPromocional), EntidadId = idPublico.ToString(), Fecha = reloj.GetUtcNow().UtcDateTime };
        return await cupones.DesactivarAsync(idPublico, auditoria, cancellationToken) ? ApiResponse<bool>.Ok(true, AppResponseMessages.EndpointOperations.PlataformaCuponesDesactivar, AppResponseCodes.Messages.EndpointOperations.PlataformaCuponesDesactivar) : ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict098, AppResponseCodes.Messages.BusinessErrors.Conflict098);
    }

    private static CuponPromocionalDetalle Mapear(CuponPromocional x)
    {
        return new CuponPromocionalDetalle(x.IdPublico, x.Codigo, x.Porcentaje, x.VigenteDesde, x.VigenteHasta, x.DuracionDias, x.DuracionMeses, x.MaxUsos, x.Plan?.Codigo, x.Cuenta?.IdPublico, x.Activo, x.CreadoEl);
    }
}