using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Indicadores administrativos de la plataforma.</summary>
public interface IPanelPlataformaService
{
    /// <summary>Consulta los pagos verificados de una cuenta.</summary>
    Task<Resultado<Pagina<PagoCuentaPlataformaDetalle>>> ListarPagosCuentaAsync(Guid operadorId, Guid cuentaId, int numeroPagina, int tamano, CancellationToken cancellationToken = default);

    /// <summary>Consulta el historial comercial de una cuenta.</summary>
    Task<Resultado<Pagina<PeriodoCuentaPlataformaDetalle>>> ListarPeriodosCuentaAsync(Guid operadorId, Guid cuentaId, int numeroPagina, int tamano, CancellationToken cancellationToken = default);

    /// <summary>Lista operaciones de tarjeta pendientes para revisión administrativa.</summary>
    Task<Resultado<Pagina<TarjetaPendienteDetalle>>> ListarTarjetasPendientesAsync(Guid operadorId, int numeroPagina, int tamano, CancellationToken cancellationToken = default);

    /// <summary>Lista intentos pendientes sin exponer datos sensibles.</summary>
    Task<Resultado<Pagina<IntentoPendienteDetalle>>> ListarIntentosPendientesAsync(Guid operadorId, int numeroPagina, int tamano, CancellationToken cancellationToken = default);

    /// <summary>Registra la revisión sin reactivar la suscripción.</summary>
    Task<Resultado<bool>> RevisarIncidenciaAsync(Guid operadorId, Guid pagoId, SolicitudRevisionIncidencia solicitud, CancellationToken cancellationToken = default);

    /// <summary>Lista las incidencias de pago pendientes y audita la consulta.</summary>
    Task<Resultado<Pagina<IncidenciaPagoDetalle>>> ListarIncidenciasAsync(Guid operadorId, int numeroPagina, int tamano, CancellationToken cancellationToken = default);

    /// <summary>Obtiene indicadores y audita la consulta del operador.</summary>
    Task<Resultado<ResumenPlataforma>> ObtenerAsync(Guid operadorId, CancellationToken cancellationToken = default);

    /// <summary>Lista cuentas y suscripción actual para el operador de plataforma.</summary>
    Task<Resultado<Pagina<CuentaPlataformaDetalle>>> ListarCuentasAsync(Guid operadorId, string texto, EstadoCuentaPlataforma? estado, int? vencenEnDias, int numeroPagina, int tamano, CancellationToken cancellationToken = default);
}