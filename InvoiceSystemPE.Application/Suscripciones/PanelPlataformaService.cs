using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Consulta auditada de indicadores administrativos.</summary>
public sealed class PanelPlataformaService(IRepositorioPanelPlataforma panel, IRepositorioUsuarios usuarios, IRegistroAuditoria auditoria, TimeProvider reloj, IRepositorioAplicacionPagos pagos) : IPanelPlataformaService
{
    /// <summary>Mensaje de autorización para la operación.</summary>
    private const string MensajeOperadorNoDisponible = "El operador no está disponible.";

    /// <inheritdoc />
    public async Task<Resultado<Pagina<PagoCuentaPlataformaDetalle>>> ListarPagosCuentaAsync(Guid operadorId, Guid cuentaId, int numeroPagina, int tamano, CancellationToken cancellationToken = default)
    {
        if (cuentaId == Guid.Empty || numeroPagina < 1 || tamano is < 1 or > 100 || (long)(numeroPagina - 1) * tamano > int.MaxValue)
        {
            return Resultado<Pagina<PagoCuentaPlataformaDetalle>>.Invalido("consulta", "Revisa la cuenta y la paginación de la consulta.");
        }

        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true })
        {
            return Resultado<Pagina<PagoCuentaPlataformaDetalle>>.Prohibido(MensajeOperadorNoDisponible);
        }

        var (existe, items, total) = await panel.ListarPagosCuentaAsync(cuentaId, numeroPagina, tamano, cancellationToken);
        await auditoria.RegistrarAsync(new Auditoria { UsuarioId = operador.Id, Accion = "plataforma.cuentas.pagos.listar", Entidad = nameof(Cuenta), EntidadId = cuentaId.ToString(), Fecha = reloj.GetUtcNow().UtcDateTime }, cancellationToken);
        if (!existe)
        {
            return Resultado<Pagina<PagoCuentaPlataformaDetalle>>.NoEncontrado("No encontramos la cuenta.");
        }

        return Resultado<Pagina<PagoCuentaPlataformaDetalle>>.Ok(new Pagina<PagoCuentaPlataformaDetalle>(items, total, numeroPagina, tamano));
    }

    /// <inheritdoc />
    public async Task<Resultado<Pagina<PeriodoCuentaPlataformaDetalle>>> ListarPeriodosCuentaAsync(Guid operadorId, Guid cuentaId, int numeroPagina, int tamano, CancellationToken cancellationToken = default)
    {
        if (cuentaId == Guid.Empty || numeroPagina < 1 || tamano is < 1 or > 100 || (long)(numeroPagina - 1) * tamano > int.MaxValue)
        {
            return Resultado<Pagina<PeriodoCuentaPlataformaDetalle>>.Invalido("consulta", "Revisa la cuenta y la paginación de la consulta.");
        }

        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true })
        {
            return Resultado<Pagina<PeriodoCuentaPlataformaDetalle>>.Prohibido(MensajeOperadorNoDisponible);
        }

        var (existe, items, total) = await panel.ListarPeriodosCuentaAsync(cuentaId, numeroPagina, tamano, cancellationToken);
        await auditoria.RegistrarAsync(new Auditoria { UsuarioId = operador.Id, Accion = "plataforma.cuentas.periodos.listar", Entidad = nameof(Cuenta), EntidadId = cuentaId.ToString(), Fecha = reloj.GetUtcNow().UtcDateTime }, cancellationToken);
        if (!existe)
        {
            return Resultado<Pagina<PeriodoCuentaPlataformaDetalle>>.NoEncontrado("No encontramos la cuenta.");
        }

        return Resultado<Pagina<PeriodoCuentaPlataformaDetalle>>.Ok(new Pagina<PeriodoCuentaPlataformaDetalle>(items, total, numeroPagina, tamano));
    }

    /// <inheritdoc />
    public async Task<Resultado<Pagina<TarjetaPendienteDetalle>>> ListarTarjetasPendientesAsync(Guid operadorId, int numeroPagina, int tamano, CancellationToken cancellationToken = default)
    {
        if (numeroPagina < 1 || tamano is < 1 or > 100 || (long)(numeroPagina - 1) * tamano > int.MaxValue)
        {
            return Resultado<Pagina<TarjetaPendienteDetalle>>.Invalido("paginacion", "Revisa la paginación de la consulta.");
        }

        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true })
        {
            return Resultado<Pagina<TarjetaPendienteDetalle>>.Prohibido(MensajeOperadorNoDisponible);
        }

        var (items, total) = await panel.ListarTarjetasPendientesAsync(numeroPagina, tamano, cancellationToken);
        await auditoria.RegistrarAsync(new Auditoria { UsuarioId = operador.Id, Accion = "plataforma.tarjetas.pendientes.listar", Entidad = nameof(TarjetaPago), Fecha = reloj.GetUtcNow().UtcDateTime }, cancellationToken);
        return Resultado<Pagina<TarjetaPendienteDetalle>>.Ok(new Pagina<TarjetaPendienteDetalle>(items, total, numeroPagina, tamano));
    }

    /// <inheritdoc />
    public async Task<Resultado<Pagina<IntentoPendienteDetalle>>> ListarIntentosPendientesAsync(Guid operadorId, int numeroPagina, int tamano, CancellationToken cancellationToken = default)
    {
        if (numeroPagina < 1 || tamano is < 1 or > 100 || (long)(numeroPagina - 1) * tamano > int.MaxValue)
        {
            return Resultado<Pagina<IntentoPendienteDetalle>>.Invalido("paginacion", "Revisa la paginación de la consulta.");
        }

        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true })
        {
            return Resultado<Pagina<IntentoPendienteDetalle>>.Prohibido(MensajeOperadorNoDisponible);
        }

        var (items, total) = await panel.ListarIntentosPendientesAsync(numeroPagina, tamano, cancellationToken);
        await auditoria.RegistrarAsync(new Auditoria { UsuarioId = operador.Id, Accion = "plataforma.pagos.intentos.listar", Entidad = nameof(IntentoPago), Fecha = reloj.GetUtcNow().UtcDateTime }, cancellationToken);
        return Resultado<Pagina<IntentoPendienteDetalle>>.Ok(new Pagina<IntentoPendienteDetalle>(items, total, numeroPagina, tamano));
    }

    /// <inheritdoc />
    public async Task<Resultado<bool>> RevisarIncidenciaAsync(Guid operadorId, Guid pagoId, SolicitudRevisionIncidencia solicitud, CancellationToken cancellationToken = default)
    {
        var motivo = solicitud?.Motivo?.Trim();
        if (pagoId == Guid.Empty || string.IsNullOrWhiteSpace(motivo) || motivo.Length > 500)
        {
            return Resultado<bool>.Invalido("motivo", "Indica el pago y el motivo de la revisión, hasta 500 caracteres.");
        }

        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true })
        {
            return Resultado<bool>.Prohibido(MensajeOperadorNoDisponible);
        }

        var revisado = await pagos.RegistrarRevisionAsync(pagoId, operador.Id, motivo, reloj.GetUtcNow().UtcDateTime, cancellationToken);
        return revisado ? Resultado<bool>.Ok(true) : Resultado<bool>.Conflicto("La incidencia no existe o ya fue revisada.");
    }

    /// <inheritdoc />
    public async Task<Resultado<Pagina<IncidenciaPagoDetalle>>> ListarIncidenciasAsync(Guid operadorId, int numeroPagina, int tamano, CancellationToken cancellationToken = default)
    {
        if (numeroPagina < 1 || tamano is < 1 or > 100 || (long)(numeroPagina - 1) * tamano > int.MaxValue)
        {
            return Resultado<Pagina<IncidenciaPagoDetalle>>.Invalido("paginacion", "Revisa la paginación de la consulta.");
        }

        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true })
        {
            return Resultado<Pagina<IncidenciaPagoDetalle>>.Prohibido(MensajeOperadorNoDisponible);
        }

        var (items, total) = await panel.ListarIncidenciasAsync(numeroPagina, tamano, cancellationToken);
        await auditoria.RegistrarAsync(new Auditoria { UsuarioId = operador.Id, Accion = "plataforma.pagos.incidencias.listar", Entidad = nameof(PagoVerificado), Fecha = reloj.GetUtcNow().UtcDateTime }, cancellationToken);

        return Resultado<Pagina<IncidenciaPagoDetalle>>.Ok(new Pagina<IncidenciaPagoDetalle>(items, total, numeroPagina, tamano));
    }

    /// <inheritdoc />
    public async Task<Resultado<Pagina<CuentaPlataformaDetalle>>> ListarCuentasAsync(Guid operadorId, string texto, EstadoCuentaPlataforma? estado, int? vencenEnDias, int numeroPagina, int tamano, CancellationToken cancellationToken = default)
    {
        texto = texto?.Trim();
        if (texto?.Length > 100 || estado is not null && !Enum.IsDefined(estado.Value) || vencenEnDias is < 1 or > 365 || numeroPagina < 1 || tamano is < 1 or > 100 || (long)(numeroPagina - 1) * tamano > int.MaxValue)
        {
            return Resultado<Pagina<CuentaPlataformaDetalle>>.Invalido("filtros", "Revisa el texto, estado, plazo y paginación de la consulta.");
        }

        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true })
        {
            return Resultado<Pagina<CuentaPlataformaDetalle>>.Prohibido(MensajeOperadorNoDisponible);
        }

        var ahora = reloj.GetUtcNow().UtcDateTime;
        var (items, total) = await panel.ListarCuentasAsync(texto, estado, vencenEnDias, numeroPagina, tamano, ahora, cancellationToken);
        await auditoria.RegistrarAsync(new Auditoria { UsuarioId = operador.Id, Accion = "plataforma.cuentas.listar", Entidad = nameof(Cuenta), Fecha = ahora }, cancellationToken);

        return Resultado<Pagina<CuentaPlataformaDetalle>>.Ok(new Pagina<CuentaPlataformaDetalle>(items, total, numeroPagina, tamano));
    }

    /// <inheritdoc />
    public async Task<Resultado<ResumenPlataforma>> ObtenerAsync(Guid operadorId, CancellationToken cancellationToken = default)
    {
        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true })
        {
            return Resultado<ResumenPlataforma>.Prohibido(MensajeOperadorNoDisponible);
        }

        var ahora = reloj.GetUtcNow().UtcDateTime;
        var resumen = await panel.ObtenerAsync(ahora, cancellationToken);
        await auditoria.RegistrarAsync(new Auditoria { UsuarioId = operador.Id, Accion = "plataforma.panel.consultar", Entidad = nameof(Cuenta), Fecha = ahora }, cancellationToken);

        return Resultado<ResumenPlataforma>.Ok(resumen);
    }
}