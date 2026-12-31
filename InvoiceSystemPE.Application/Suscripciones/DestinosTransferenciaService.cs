using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Administra destinos bancarios sin eliminar registros históricos.</summary>
public sealed class DestinosTransferenciaService(IRepositorioDestinosTransferencia destinos, IRepositorioEntidadesFinancieras entidades, IRepositorioUsuarios usuarios, IRepositorioPermisosPlataforma permisos, IRegistroAuditoria auditoria, TimeProvider reloj) : IDestinosTransferenciaService
{
    /// <summary>Lista destinos para un operador activo con MFA.</summary>
    public async Task<ApiResponse<IReadOnlyList<DestinoTransferenciaDetalle>>> ListarAsync(Guid operadorId, CancellationToken cancellationToken = default)
    {
        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true } || !(await permisos.ListarVigentesAsync(operadorId, reloj.GetUtcNow().UtcDateTime, cancellationToken)).Contains(PermisosPlataforma.PagosConfigurar, StringComparer.Ordinal))
        {
            return ApiResponse<IReadOnlyList<DestinoTransferenciaDetalle>>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden021, AppResponseCodes.Messages.BusinessErrors.Forbidden021);
        }

        var lista = await destinos.ListarAsync(true, cancellationToken);
        await auditoria.RegistrarAsync(new Auditoria { UsuarioId = operador.Id, Accion = "plataforma.transferencias.destino.listar", Entidad = nameof(DestinoTransferencia), Fecha = reloj.GetUtcNow().UtcDateTime }, cancellationToken);
        return ApiResponse<IReadOnlyList<DestinoTransferenciaDetalle>>.Ok([.. lista.Select(x => Mapear(x))], AppResponseMessages.EndpointOperations.PlataformaDestinosTransferenciaListar, AppResponseCodes.Messages.EndpointOperations.PlataformaDestinosTransferenciaListar);
    }

    /// <summary>Registra un destino y audita al operador sin guardar el número de cuenta en la auditoría.</summary>
    public async Task<ApiResponse<DestinoTransferenciaDetalle>> CrearAsync(Guid operadorId, SolicitudDestinoTransferencia solicitud, CancellationToken cancellationToken = default)
    {
        var codigoEntidad = solicitud?.CodigoEntidad?.Trim().ToUpperInvariant();
        var entidad = string.IsNullOrWhiteSpace(codigoEntidad) ? null : await entidades.ObtenerActivaAsync(codigoEntidad, cancellationToken);
        var datos = new CuentaDestinoTransferencia { Entidad = entidad?.Nombre, Titular = solicitud?.Titular, Moneda = solicitud?.Moneda, NumeroCuenta = solicitud?.NumeroCuenta, Cci = solicitud?.Cci };
        if (!InformacionTransferenciaService.Valida(datos))
        {
            return ApiResponse<DestinoTransferenciaDetalle>.Invalid("destino", AppResponseMessages.BusinessErrors.Validation092, AppResponseCodes.Messages.BusinessErrors.Validation092);
        }

        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true })
        {
            return ApiResponse<DestinoTransferenciaDetalle>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden021, AppResponseCodes.Messages.BusinessErrors.Forbidden021);
        }

        var destino = new DestinoTransferencia { EntidadFinancieraId = entidad.Id, Entidad = datos.Entidad.Trim(), Titular = datos.Titular.Trim(), Moneda = datos.Moneda.Trim().ToUpperInvariant(), NumeroCuenta = datos.NumeroCuenta.Trim(), Cci = string.IsNullOrWhiteSpace(datos.Cci) ? null : datos.Cci.Trim() };
        var registroAuditoria = new Auditoria { UsuarioId = operador.Id, Accion = "plataforma.transferencias.destino.crear", Entidad = nameof(DestinoTransferencia), EntidadId = destino.IdPublico.ToString(), Fecha = reloj.GetUtcNow().UtcDateTime };
        if (!await destinos.CrearAsync(destino, registroAuditoria, cancellationToken))
        {
            return ApiResponse<DestinoTransferenciaDetalle>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden025, AppResponseCodes.Messages.BusinessErrors.Forbidden025);
        }

        return ApiResponse<DestinoTransferenciaDetalle>.Ok(Mapear(destino, entidad.Codigo), AppResponseMessages.EndpointOperations.PlataformaDestinosTransferenciaCrear, AppResponseCodes.Messages.EndpointOperations.PlataformaDestinosTransferenciaCrear);
    }

    /// <summary>Desactiva un destino sin borrar el registro ni sus auditorías.</summary>
    public async Task<ApiResponse<bool>> DesactivarAsync(Guid operadorId, Guid destinoId, CancellationToken cancellationToken = default)
    {
        if (destinoId == Guid.Empty)
        {
            return ApiResponse<bool>.Invalid("destino", AppResponseMessages.BusinessErrors.Validation093, AppResponseCodes.Messages.BusinessErrors.Validation093);
        }

        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true })
        {
            return ApiResponse<bool>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden021, AppResponseCodes.Messages.BusinessErrors.Forbidden021);
        }

        var registroAuditoria = new Auditoria { UsuarioId = operador.Id, Accion = "plataforma.transferencias.destino.desactivar", Entidad = nameof(DestinoTransferencia), EntidadId = destinoId.ToString(), Fecha = reloj.GetUtcNow().UtcDateTime };
        return await destinos.DesactivarAsync(destinoId, registroAuditoria, cancellationToken)
            ? ApiResponse<bool>.Ok(true, AppResponseMessages.EndpointOperations.PlataformaDestinosTransferenciaDesactivar, AppResponseCodes.Messages.EndpointOperations.PlataformaDestinosTransferenciaDesactivar)
            : ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict099, AppResponseCodes.Messages.BusinessErrors.Conflict099);
    }

    private static DestinoTransferenciaDetalle Mapear(DestinoTransferencia destino, string codigoEntidad = null)
    {
        return new DestinoTransferenciaDetalle(destino.IdPublico, destino.EntidadFinanciera?.Codigo ?? codigoEntidad, destino.Entidad, destino.Titular, destino.Moneda, destino.NumeroCuenta, destino.Cci, destino.Activo);
    }
}