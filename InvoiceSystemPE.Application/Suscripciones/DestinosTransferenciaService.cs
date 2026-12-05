using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Administra destinos bancarios sin eliminar registros históricos.</summary>
public sealed class DestinosTransferenciaService(IRepositorioDestinosTransferencia destinos, IRepositorioEntidadesFinancieras entidades, IRepositorioUsuarios usuarios, IRepositorioPermisosPlataforma permisos, IRegistroAuditoria auditoria, TimeProvider reloj)
{
    /// <summary>Lista destinos para un operador activo con MFA.</summary>
    public async Task<Resultado<IReadOnlyList<DestinoTransferenciaDetalle>>> ListarAsync(Guid operadorId, CancellationToken cancellationToken = default)
    {
        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true } || !(await permisos.ListarVigentesAsync(operadorId, reloj.GetUtcNow().UtcDateTime, cancellationToken)).Contains(PermisosPlataforma.PagosConfigurar, StringComparer.Ordinal))
        {
            return Resultado<IReadOnlyList<DestinoTransferenciaDetalle>>.Prohibido("El operador no está disponible.");
        }

        var lista = await destinos.ListarAsync(true, cancellationToken);
        await auditoria.RegistrarAsync(new Auditoria { UsuarioId = operador.Id, Accion = "plataforma.transferencias.destino.listar", Entidad = nameof(DestinoTransferencia), Fecha = reloj.GetUtcNow().UtcDateTime }, cancellationToken);
        return Resultado<IReadOnlyList<DestinoTransferenciaDetalle>>.Ok([.. lista.Select(x => Mapear(x))]);
    }

    /// <summary>Registra un destino y audita al operador sin guardar el número de cuenta en la auditoría.</summary>
    public async Task<Resultado<DestinoTransferenciaDetalle>> CrearAsync(Guid operadorId, SolicitudDestinoTransferencia solicitud, CancellationToken cancellationToken = default)
    {
        var codigoEntidad = solicitud?.CodigoEntidad?.Trim().ToUpperInvariant();
        var entidad = string.IsNullOrWhiteSpace(codigoEntidad) ? null : await entidades.ObtenerActivaAsync(codigoEntidad, cancellationToken);
        var datos = new CuentaDestinoTransferencia { Entidad = entidad?.Nombre, Titular = solicitud?.Titular, Moneda = solicitud?.Moneda, NumeroCuenta = solicitud?.NumeroCuenta, Cci = solicitud?.Cci };
        if (!InformacionTransferenciaService.Valida(datos))
        {
            return Resultado<DestinoTransferenciaDetalle>.Invalido("destino", "Revisa la entidad, titular, moneda y números de cuenta.");
        }

        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true })
        {
            return Resultado<DestinoTransferenciaDetalle>.Prohibido("El operador no está disponible.");
        }

        var destino = new DestinoTransferencia { EntidadFinancieraId = entidad.Id, Entidad = datos.Entidad.Trim(), Titular = datos.Titular.Trim(), Moneda = datos.Moneda.Trim().ToUpperInvariant(), NumeroCuenta = datos.NumeroCuenta.Trim(), Cci = string.IsNullOrWhiteSpace(datos.Cci) ? null : datos.Cci.Trim() };
        var registroAuditoria = new Auditoria { UsuarioId = operador.Id, Accion = "plataforma.transferencias.destino.crear", Entidad = nameof(DestinoTransferencia), EntidadId = destino.IdPublico.ToString(), Fecha = reloj.GetUtcNow().UtcDateTime };
        if (!await destinos.CrearAsync(destino, registroAuditoria, cancellationToken))
        {
            return Resultado<DestinoTransferenciaDetalle>.Prohibido("El operador ya no tiene permiso para administrar destinos.");
        }

        return Resultado<DestinoTransferenciaDetalle>.Ok(Mapear(destino, entidad.Codigo));
    }

    /// <summary>Desactiva un destino sin borrar el registro ni sus auditorías.</summary>
    public async Task<Resultado<bool>> DesactivarAsync(Guid operadorId, Guid destinoId, CancellationToken cancellationToken = default)
    {
        if (destinoId == Guid.Empty)
        {
            return Resultado<bool>.Invalido("destino", "Selecciona un destino válido.");
        }

        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true })
        {
            return Resultado<bool>.Prohibido("El operador no está disponible.");
        }

        var registroAuditoria = new Auditoria { UsuarioId = operador.Id, Accion = "plataforma.transferencias.destino.desactivar", Entidad = nameof(DestinoTransferencia), EntidadId = destinoId.ToString(), Fecha = reloj.GetUtcNow().UtcDateTime };
        return await destinos.DesactivarAsync(destinoId, registroAuditoria, cancellationToken)
            ? Resultado<bool>.Ok(true)
            : Resultado<bool>.Conflicto("El destino no existe o ya está desactivado.");
    }

    private static DestinoTransferenciaDetalle Mapear(DestinoTransferencia destino, string codigoEntidad = null)
    {
        return new DestinoTransferenciaDetalle(destino.IdPublico, destino.EntidadFinanciera?.Codigo ?? codigoEntidad, destino.Entidad, destino.Titular, destino.Moneda, destino.NumeroCuenta, destino.Cci, destino.Activo);
    }
}