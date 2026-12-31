namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Calcula indicadores agregados para operadores de plataforma.</summary>
public interface IRepositorioPanelPlataforma
{
    /// <summary>Lista pagos verificados de una cuenta, sin datos del medio de pago.</summary>
    Task<(bool Existe, IReadOnlyList<PagoCuentaPlataformaDetalle> Items, int Total)> ListarPagosCuentaAsync(Guid cuentaId, int numeroPagina, int tamano, CancellationToken cancellationToken = default);

    /// <summary>Lista períodos contratados de una cuenta existente, sin referencias de pago.</summary>
    Task<(bool Existe, IReadOnlyList<PeriodoCuentaPlataformaDetalle> Items, int Total)> ListarPeriodosCuentaAsync(Guid cuentaId, int numeroPagina, int tamano, CancellationToken cancellationToken = default);

    /// <summary>Lista operaciones de tarjeta sin resolver sin exponer referencias protegidas.</summary>
    Task<(IReadOnlyList<TarjetaPendienteDetalle> Items, int Total)> ListarTarjetasPendientesAsync(int numeroPagina, int tamano, CancellationToken cancellationToken = default);

    /// <summary>Lista intentos sin período aplicado para su seguimiento administrativo.</summary>
    Task<(IReadOnlyList<IntentoPendienteDetalle> Items, int Total)> ListarIntentosPendientesAsync(int numeroPagina, int tamano, CancellationToken cancellationToken = default);

    /// <summary>Lista incidencias pendientes sin datos de tarjeta.</summary>
    Task<(IReadOnlyList<IncidenciaPagoDetalle> Items, int Total)> ListarIncidenciasAsync(int numeroPagina, int tamano, CancellationToken cancellationToken = default);

    /// <summary>Consulta estados e importes aplicados sin exponer información de tarjetas.</summary>
    Task<ResumenPlataforma> ObtenerAsync(DateTime ahoraUtc, CancellationToken cancellationToken = default);

    /// <summary>Indicadores por mes calendario de Perú, del más antiguo al actual (incluido, hasta la fecha).</summary>
    Task<IReadOnlyList<TendenciaMensualPlataforma>> TendenciasAsync(int meses, DateTime ahoraUtc, CancellationToken cancellationToken = default);

    /// <summary>Lista cuentas activas y su suscripción actual, con filtros operativos.</summary>
    Task<(IReadOnlyList<CuentaPlataformaDetalle> Items, int Total)> ListarCuentasAsync(string texto, EstadoCuentaPlataforma? estado, int? vencenEnDias, int numeroPagina, int tamano, DateTime ahoraUtc, CancellationToken cancellationToken = default);
}