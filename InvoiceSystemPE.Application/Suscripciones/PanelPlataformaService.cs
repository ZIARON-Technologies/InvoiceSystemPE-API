using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Consulta auditada de indicadores administrativos.</summary>
public sealed class PanelPlataformaService(IRepositorioPanelPlataforma panel, IRepositorioUsuarios usuarios, IRegistroAuditoria auditoria, TimeProvider reloj, IRepositorioAplicacionPagos pagos) : IPanelPlataformaService
{
    /// <summary>Mensaje de autorización para la operación.</summary>
    private const string MensajeOperadorNoDisponible = AppResponseMessages.SharedErrors.OperatorUnavailable;

    /// <inheritdoc />
    public async Task<ApiResponse<Pagina<PagoCuentaPlataformaDetalle>>> ListarPagosCuentaAsync(Guid operadorId, Guid cuentaId, int numeroPagina, int tamano, CancellationToken cancellationToken = default)
    {
        if (cuentaId == Guid.Empty || numeroPagina < 1 || tamano is < 1 or > 100 || (long)(numeroPagina - 1) * tamano > int.MaxValue)
        {
            return ApiResponse<Pagina<PagoCuentaPlataformaDetalle>>.Invalid("consulta", AppResponseMessages.BusinessErrors.Validation102, AppResponseCodes.Messages.BusinessErrors.Validation102);
        }

        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true })
        {
            return ApiResponse<Pagina<PagoCuentaPlataformaDetalle>>.Forbidden(MensajeOperadorNoDisponible, AppResponseCodes.Messages.SharedErrors.OperatorUnavailable);
        }

        var (existe, items, total) = await panel.ListarPagosCuentaAsync(cuentaId, numeroPagina, tamano, cancellationToken);
        await auditoria.RegistrarAsync(new Auditoria { UsuarioId = operador.Id, Accion = "plataforma.cuentas.pagos.listar", Entidad = nameof(Cuenta), EntidadId = cuentaId.ToString(), Fecha = reloj.GetUtcNow().UtcDateTime }, cancellationToken);
        if (!existe)
        {
            return ApiResponse<Pagina<PagoCuentaPlataformaDetalle>>.NotFound(AppResponseMessages.BusinessErrors.NotFound033, AppResponseCodes.Messages.BusinessErrors.NotFound033);
        }

        return ApiResponse<Pagina<PagoCuentaPlataformaDetalle>>.Ok(new Pagina<PagoCuentaPlataformaDetalle>(items, total, numeroPagina, tamano), AppResponseMessages.EndpointOperations.PlataformaPanelListarPagosCuenta, AppResponseCodes.Messages.EndpointOperations.PlataformaPanelListarPagosCuenta);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<Pagina<PeriodoCuentaPlataformaDetalle>>> ListarPeriodosCuentaAsync(Guid operadorId, Guid cuentaId, int numeroPagina, int tamano, CancellationToken cancellationToken = default)
    {
        if (cuentaId == Guid.Empty || numeroPagina < 1 || tamano is < 1 or > 100 || (long)(numeroPagina - 1) * tamano > int.MaxValue)
        {
            return ApiResponse<Pagina<PeriodoCuentaPlataformaDetalle>>.Invalid("consulta", AppResponseMessages.BusinessErrors.Validation102, AppResponseCodes.Messages.BusinessErrors.Validation102);
        }

        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true })
        {
            return ApiResponse<Pagina<PeriodoCuentaPlataformaDetalle>>.Forbidden(MensajeOperadorNoDisponible, AppResponseCodes.Messages.SharedErrors.OperatorUnavailable);
        }

        var (existe, items, total) = await panel.ListarPeriodosCuentaAsync(cuentaId, numeroPagina, tamano, cancellationToken);
        await auditoria.RegistrarAsync(new Auditoria { UsuarioId = operador.Id, Accion = "plataforma.cuentas.periodos.listar", Entidad = nameof(Cuenta), EntidadId = cuentaId.ToString(), Fecha = reloj.GetUtcNow().UtcDateTime }, cancellationToken);
        if (!existe)
        {
            return ApiResponse<Pagina<PeriodoCuentaPlataformaDetalle>>.NotFound(AppResponseMessages.BusinessErrors.NotFound033, AppResponseCodes.Messages.BusinessErrors.NotFound033);
        }

        return ApiResponse<Pagina<PeriodoCuentaPlataformaDetalle>>.Ok(new Pagina<PeriodoCuentaPlataformaDetalle>(items, total, numeroPagina, tamano), AppResponseMessages.EndpointOperations.PlataformaPanelListarPeriodosCuenta, AppResponseCodes.Messages.EndpointOperations.PlataformaPanelListarPeriodosCuenta);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<Pagina<TarjetaPendienteDetalle>>> ListarTarjetasPendientesAsync(Guid operadorId, int numeroPagina, int tamano, CancellationToken cancellationToken = default)
    {
        if (numeroPagina < 1 || tamano is < 1 or > 100 || (long)(numeroPagina - 1) * tamano > int.MaxValue)
        {
            return ApiResponse<Pagina<TarjetaPendienteDetalle>>.Invalid("paginacion", AppResponseMessages.BusinessErrors.Validation103, AppResponseCodes.Messages.BusinessErrors.Validation103);
        }

        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true })
        {
            return ApiResponse<Pagina<TarjetaPendienteDetalle>>.Forbidden(MensajeOperadorNoDisponible, AppResponseCodes.Messages.SharedErrors.OperatorUnavailable);
        }

        var (items, total) = await panel.ListarTarjetasPendientesAsync(numeroPagina, tamano, cancellationToken);
        await auditoria.RegistrarAsync(new Auditoria { UsuarioId = operador.Id, Accion = "plataforma.tarjetas.pendientes.listar", Entidad = nameof(TarjetaPago), Fecha = reloj.GetUtcNow().UtcDateTime }, cancellationToken);
        return ApiResponse<Pagina<TarjetaPendienteDetalle>>.Ok(new Pagina<TarjetaPendienteDetalle>(items, total, numeroPagina, tamano), AppResponseMessages.EndpointOperations.PlataformaPanelListarTarjetasPendientes, AppResponseCodes.Messages.EndpointOperations.PlataformaPanelListarTarjetasPendientes);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<Pagina<IntentoPendienteDetalle>>> ListarIntentosPendientesAsync(Guid operadorId, int numeroPagina, int tamano, CancellationToken cancellationToken = default)
    {
        if (numeroPagina < 1 || tamano is < 1 or > 100 || (long)(numeroPagina - 1) * tamano > int.MaxValue)
        {
            return ApiResponse<Pagina<IntentoPendienteDetalle>>.Invalid("paginacion", AppResponseMessages.BusinessErrors.Validation103, AppResponseCodes.Messages.BusinessErrors.Validation103);
        }

        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true })
        {
            return ApiResponse<Pagina<IntentoPendienteDetalle>>.Forbidden(MensajeOperadorNoDisponible, AppResponseCodes.Messages.SharedErrors.OperatorUnavailable);
        }

        var (items, total) = await panel.ListarIntentosPendientesAsync(numeroPagina, tamano, cancellationToken);
        await auditoria.RegistrarAsync(new Auditoria { UsuarioId = operador.Id, Accion = "plataforma.pagos.intentos.listar", Entidad = nameof(IntentoPago), Fecha = reloj.GetUtcNow().UtcDateTime }, cancellationToken);
        return ApiResponse<Pagina<IntentoPendienteDetalle>>.Ok(new Pagina<IntentoPendienteDetalle>(items, total, numeroPagina, tamano), AppResponseMessages.EndpointOperations.PlataformaPanelListarIntentosPendientes, AppResponseCodes.Messages.EndpointOperations.PlataformaPanelListarIntentosPendientes);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> RevisarIncidenciaAsync(Guid operadorId, Guid pagoId, SolicitudRevisionIncidencia solicitud, CancellationToken cancellationToken = default)
    {
        var motivo = solicitud?.Motivo?.Trim();
        if (pagoId == Guid.Empty || string.IsNullOrWhiteSpace(motivo) || motivo.Length > 500)
        {
            return ApiResponse<bool>.Invalid("motivo", AppResponseMessages.BusinessErrors.Validation104, AppResponseCodes.Messages.BusinessErrors.Validation104);
        }

        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true })
        {
            return ApiResponse<bool>.Forbidden(MensajeOperadorNoDisponible, AppResponseCodes.Messages.SharedErrors.OperatorUnavailable);
        }

        var revisado = await pagos.RegistrarRevisionAsync(pagoId, operador.Id, motivo, reloj.GetUtcNow().UtcDateTime, cancellationToken);
        return revisado ? ApiResponse<bool>.Ok(true, AppResponseMessages.EndpointOperations.PlataformaPanelRevisarIncidencia, AppResponseCodes.Messages.EndpointOperations.PlataformaPanelRevisarIncidencia) : ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict125, AppResponseCodes.Messages.BusinessErrors.Conflict125);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<int>> RehabilitarPeriodosAsync(Guid operadorId, Guid cuentaId, SolicitudRevisionIncidencia solicitud, CancellationToken cancellationToken = default)
    {
        var motivo = solicitud?.Motivo?.Trim();
        if (cuentaId == Guid.Empty || string.IsNullOrWhiteSpace(motivo) || motivo.Length > 500)
        {
            return ApiResponse<int>.Invalid("motivo", AppResponseMessages.BusinessErrors.Validation104, AppResponseCodes.Messages.BusinessErrors.Validation104);
        }

        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true })
        {
            return ApiResponse<int>.Forbidden(MensajeOperadorNoDisponible, AppResponseCodes.Messages.SharedErrors.OperatorUnavailable);
        }

        var rehabilitados = await pagos.RehabilitarPeriodosAsync(cuentaId, operador.Id, motivo, reloj.GetUtcNow().UtcDateTime, cancellationToken);
        return rehabilitados > 0 ? ApiResponse<int>.Ok(rehabilitados, AppResponseMessages.EndpointOperations.PlataformaPanelRehabilitarPeriodos, AppResponseCodes.Messages.EndpointOperations.PlataformaPanelRehabilitarPeriodos) : ApiResponse<int>.Conflict(AppResponseMessages.BusinessErrors.Conflict178, AppResponseCodes.Messages.BusinessErrors.Conflict178);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<Pagina<IncidenciaPagoDetalle>>> ListarIncidenciasAsync(Guid operadorId, int numeroPagina, int tamano, CancellationToken cancellationToken = default)
    {
        if (numeroPagina < 1 || tamano is < 1 or > 100 || (long)(numeroPagina - 1) * tamano > int.MaxValue)
        {
            return ApiResponse<Pagina<IncidenciaPagoDetalle>>.Invalid("paginacion", AppResponseMessages.BusinessErrors.Validation103, AppResponseCodes.Messages.BusinessErrors.Validation103);
        }

        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true })
        {
            return ApiResponse<Pagina<IncidenciaPagoDetalle>>.Forbidden(MensajeOperadorNoDisponible, AppResponseCodes.Messages.SharedErrors.OperatorUnavailable);
        }

        var (items, total) = await panel.ListarIncidenciasAsync(numeroPagina, tamano, cancellationToken);
        await auditoria.RegistrarAsync(new Auditoria { UsuarioId = operador.Id, Accion = "plataforma.pagos.incidencias.listar", Entidad = nameof(PagoVerificado), Fecha = reloj.GetUtcNow().UtcDateTime }, cancellationToken);

        return ApiResponse<Pagina<IncidenciaPagoDetalle>>.Ok(new Pagina<IncidenciaPagoDetalle>(items, total, numeroPagina, tamano), AppResponseMessages.EndpointOperations.PlataformaPanelListarIncidencias, AppResponseCodes.Messages.EndpointOperations.PlataformaPanelListarIncidencias);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<Pagina<CuentaPlataformaDetalle>>> ListarCuentasAsync(Guid operadorId, string texto, EstadoCuentaPlataforma? estado, int? vencenEnDias, int numeroPagina, int tamano, CancellationToken cancellationToken = default)
    {
        texto = texto?.Trim();
        if (texto?.Length > 100 || estado is not null && !Enum.IsDefined(estado.Value) || vencenEnDias is < 1 or > 365 || numeroPagina < 1 || tamano is < 1 or > 100 || (long)(numeroPagina - 1) * tamano > int.MaxValue)
        {
            return ApiResponse<Pagina<CuentaPlataformaDetalle>>.Invalid("filtros", AppResponseMessages.BusinessErrors.Validation105, AppResponseCodes.Messages.BusinessErrors.Validation105);
        }

        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true })
        {
            return ApiResponse<Pagina<CuentaPlataformaDetalle>>.Forbidden(MensajeOperadorNoDisponible, AppResponseCodes.Messages.SharedErrors.OperatorUnavailable);
        }

        var ahora = reloj.GetUtcNow().UtcDateTime;
        var (items, total) = await panel.ListarCuentasAsync(texto, estado, vencenEnDias, numeroPagina, tamano, ahora, cancellationToken);
        await auditoria.RegistrarAsync(new Auditoria { UsuarioId = operador.Id, Accion = "plataforma.cuentas.listar", Entidad = nameof(Cuenta), Fecha = ahora }, cancellationToken);

        return ApiResponse<Pagina<CuentaPlataformaDetalle>>.Ok(new Pagina<CuentaPlataformaDetalle>(items, total, numeroPagina, tamano), AppResponseMessages.EndpointOperations.PlataformaPanelListarCuentas, AppResponseCodes.Messages.EndpointOperations.PlataformaPanelListarCuentas);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<ResumenPlataforma>> ObtenerAsync(Guid operadorId, CancellationToken cancellationToken = default)
    {
        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true })
        {
            return ApiResponse<ResumenPlataforma>.Forbidden(MensajeOperadorNoDisponible, AppResponseCodes.Messages.SharedErrors.OperatorUnavailable);
        }

        var ahora = reloj.GetUtcNow().UtcDateTime;
        var resumen = await panel.ObtenerAsync(ahora, cancellationToken);
        await auditoria.RegistrarAsync(new Auditoria { UsuarioId = operador.Id, Accion = "plataforma.panel.consultar", Entidad = nameof(Cuenta), Fecha = ahora }, cancellationToken);

        return ApiResponse<ResumenPlataforma>.Ok(resumen, AppResponseMessages.EndpointOperations.PlataformaPanelObtener, AppResponseCodes.Messages.EndpointOperations.PlataformaPanelObtener);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<TendenciaMensualPlataforma>>> TendenciasAsync(Guid operadorId, int meses, CancellationToken cancellationToken = default)
    {
        var operador = await usuarios.ObtenerPorIdPublicoAsync(operadorId, cancellationToken);
        if (operador is not { Activo: true, MfaHabilitado: true })
        {
            return ApiResponse<IReadOnlyList<TendenciaMensualPlataforma>>.Forbidden(MensajeOperadorNoDisponible, AppResponseCodes.Messages.SharedErrors.OperatorUnavailable);
        }

        var ahora = reloj.GetUtcNow().UtcDateTime;
        var tendencias = await panel.TendenciasAsync(Math.Clamp(meses, 3, 24), ahora, cancellationToken);
        await auditoria.RegistrarAsync(new Auditoria { UsuarioId = operador.Id, Accion = "plataforma.panel.tendencias", Entidad = nameof(Cuenta), Fecha = ahora }, cancellationToken);

        return ApiResponse<IReadOnlyList<TendenciaMensualPlataforma>>.Ok(tendencias, AppResponseMessages.EndpointOperations.PlataformaPanelTendencias, AppResponseCodes.Messages.EndpointOperations.PlataformaPanelTendencias);
    }
}