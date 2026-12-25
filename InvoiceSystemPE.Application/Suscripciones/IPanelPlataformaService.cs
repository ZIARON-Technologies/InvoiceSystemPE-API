using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Indicadores administrativos de la plataforma.</summary>
public interface IPanelPlataformaService
{
    /// <summary>Consulta los pagos verificados de una cuenta.</summary>
    Task<ApiResponse<Pagina<PagoCuentaPlataformaDetalle>>> ListarPagosCuentaAsync(Guid operadorId, Guid cuentaId, int numeroPagina, int tamano, CancellationToken cancellationToken = default);

    /// <summary>Consulta el historial comercial de una cuenta.</summary>
    Task<ApiResponse<Pagina<PeriodoCuentaPlataformaDetalle>>> ListarPeriodosCuentaAsync(Guid operadorId, Guid cuentaId, int numeroPagina, int tamano, CancellationToken cancellationToken = default);

    /// <summary>Lista operaciones de tarjeta pendientes para revisión administrativa.</summary>
    Task<ApiResponse<Pagina<TarjetaPendienteDetalle>>> ListarTarjetasPendientesAsync(Guid operadorId, int numeroPagina, int tamano, CancellationToken cancellationToken = default);

    /// <summary>Lista intentos pendientes sin exponer datos sensibles.</summary>
    Task<ApiResponse<Pagina<IntentoPendienteDetalle>>> ListarIntentosPendientesAsync(Guid operadorId, int numeroPagina, int tamano, CancellationToken cancellationToken = default);

    /// <summary>Registra la revisión sin reactivar la suscripción.</summary>
    Task<ApiResponse<bool>> RevisarIncidenciaAsync(Guid operadorId, Guid pagoId, SolicitudRevisionIncidencia solicitud, CancellationToken cancellationToken = default);

    /// <summary>Rehabilita los períodos bloqueados de una cuenta cuyas incidencias ya fueron revisadas.</summary>
    Task<ApiResponse<int>> RehabilitarPeriodosAsync(Guid operadorId, Guid cuentaId, SolicitudRevisionIncidencia solicitud, CancellationToken cancellationToken = default);

    /// <summary>Lista las incidencias de pago pendientes y audita la consulta.</summary>
    Task<ApiResponse<Pagina<IncidenciaPagoDetalle>>> ListarIncidenciasAsync(Guid operadorId, int numeroPagina, int tamano, CancellationToken cancellationToken = default);

    /// <summary>Obtiene indicadores y audita la consulta del operador.</summary>
    Task<ApiResponse<ResumenPlataforma>> ObtenerAsync(Guid operadorId, CancellationToken cancellationToken = default);

    /// <summary>Altas, primeras contrataciones, vencimientos sin renovar y cobros de los últimos meses (de 3 a 24).</summary>
    Task<ApiResponse<IReadOnlyList<TendenciaMensualPlataforma>>> TendenciasAsync(Guid operadorId, int meses, CancellationToken cancellationToken = default);

    /// <summary>Lista cuentas y suscripción actual para el operador de plataforma.</summary>
    Task<ApiResponse<Pagina<CuentaPlataformaDetalle>>> ListarCuentasAsync(Guid operadorId, string texto, EstadoCuentaPlataforma? estado, int? vencenEnDias, int numeroPagina, int tamano, CancellationToken cancellationToken = default);
}