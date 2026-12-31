using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Valida cambios del catálogo comercial y conserva condiciones anteriores en órdenes y períodos.</summary>
public sealed class PlanesComercialesService(IRepositorioPlanesComerciales planes, IRepositorioUsuarios usuarios, TimeProvider reloj) : IPlanesComercialesService
{
    /// <inheritdoc />
    public async Task<ApiResponse<bool>> ActualizarBeneficiosAsync(Guid operadorId, string codigo, CambiosBeneficiosPlan cambios, CancellationToken cancellationToken = default)
    {
        var clave = codigo?.Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(clave) || clave.Length > 20 || clave.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-')
            || cambios?.Beneficios is null || cambios.Beneficios.Count > 20
            || cambios.Beneficios.Any(x => string.IsNullOrWhiteSpace(x) || x.Trim().Length > 160 || x.Any(char.IsControl)))
        {
            return ApiResponse<bool>.Invalid("beneficios", AppResponseMessages.BusinessErrors.Validation106, AppResponseCodes.Messages.BusinessErrors.Validation106);
        }

        var textos = cambios.Beneficios.Select(x => x.Trim()).ToArray();
        if (textos.Distinct(StringComparer.OrdinalIgnoreCase).Count() != textos.Length)
        {
            return ApiResponse<bool>.Invalid("beneficios", AppResponseMessages.BusinessErrors.Validation107, AppResponseCodes.Messages.BusinessErrors.Validation107);
        }

        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true })
        {
            return ApiResponse<bool>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden021, AppResponseCodes.Messages.BusinessErrors.Forbidden021);
        }

        var auditoria = new Auditoria { UsuarioId = operador.Id, Accion = "plataforma.planes.beneficios", Entidad = nameof(Plan), EntidadId = clave, Fecha = reloj.GetUtcNow().UtcDateTime };
        var actualizado = await planes.ActualizarBeneficiosAsync(clave, new CambiosBeneficiosPlan(cambios.VersionEsperada, textos), auditoria, cancellationToken);
        return actualizado ? ApiResponse<bool>.Ok(true, AppResponseMessages.EndpointOperations.PlataformaPlanesActualizarBeneficios, AppResponseCodes.Messages.EndpointOperations.PlataformaPlanesActualizarBeneficios) : ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict126, AppResponseCodes.Messages.BusinessErrors.Conflict126);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<PlanComercialDetalle>>> ListarAsync(CancellationToken cancellationToken = default)
    {
        var lista = await planes.ListarAsync(cancellationToken);
        return ApiResponse<IReadOnlyList<PlanComercialDetalle>>.Ok([.. lista.Select(x => new PlanComercialDetalle(x.Codigo, x.Nombre, x.Descripcion, x.PrecioMensual, x.PrecioAnual, x.MaxEmpresas, x.MaxUsuarios, x.MaxComprobantesMes, x.PermiteApi, x.Activo, x.ModificadoEl, [.. x.Beneficios.OrderBy(b => b.Orden).Select(b => b.Texto)]))], AppResponseMessages.EndpointOperations.PlataformaPlanesListar, AppResponseCodes.Messages.EndpointOperations.PlataformaPlanesListar);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> ActualizarAsync(Guid operadorId, string codigo, CambiosPlanComercial cambios, CancellationToken cancellationToken = default)
    {
        var clave = codigo?.Trim().ToUpperInvariant();
        var nombre = cambios?.Nombre?.Trim();
        var descripcion = cambios?.Descripcion?.Trim();
        if (string.IsNullOrEmpty(clave) || clave.Length > 20 || clave.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-')
            || string.IsNullOrWhiteSpace(nombre) || nombre.Length > 60 || nombre.Any(char.IsControl)
            || string.IsNullOrWhiteSpace(descripcion) || descripcion.Length > 180 || descripcion.Any(char.IsControl)
            || cambios.PrecioMensual < 0 || cambios.PrecioAnual < 0 || cambios.PrecioMensual > 99999999 || cambios.PrecioAnual > 99999999
            || decimal.Round(cambios.PrecioMensual, 2) != cambios.PrecioMensual || decimal.Round(cambios.PrecioAnual, 2) != cambios.PrecioAnual
            || cambios.MaxEmpresas is <= 0 || cambios.MaxUsuarios is <= 0 || cambios.MaxComprobantesMes is <= 0
            || (cambios.PrecioMensual == 0 || cambios.PrecioAnual == 0) && (cambios.PrecioMensual != cambios.PrecioAnual || cambios.PermiteApi))
        {
            return ApiResponse<bool>.Invalid("plan", AppResponseMessages.BusinessErrors.Validation108, AppResponseCodes.Messages.BusinessErrors.Validation108);
        }

        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true })
        {
            return ApiResponse<bool>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden021, AppResponseCodes.Messages.BusinessErrors.Forbidden021);
        }

        var actualizados = cambios with { Nombre = nombre, Descripcion = descripcion };
        var auditoria = new Auditoria { UsuarioId = operador.Id, Accion = "plataforma.planes.actualizar", Entidad = nameof(Plan), EntidadId = clave, Fecha = reloj.GetUtcNow().UtcDateTime };
        var actualizado = await planes.ActualizarAsync(clave, actualizados, auditoria, cancellationToken);
        return actualizado ? ApiResponse<bool>.Ok(true, AppResponseMessages.EndpointOperations.PlataformaPlanesActualizar, AppResponseCodes.Messages.EndpointOperations.PlataformaPlanesActualizar) : ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict126, AppResponseCodes.Messages.BusinessErrors.Conflict126);
    }
}