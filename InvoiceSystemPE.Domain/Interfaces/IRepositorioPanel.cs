using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Consultas agregadas, de solo lectura, para el panel y los reportes. No expone entidades ni permite
/// saltarse el aislamiento de la empresa activa.
/// </summary>
public interface IRepositorioPanel
{
    /// <summary>
    /// Obtiene los comprobantes de una empresa dentro de un período cerrado por fechas.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="desde">Inicio inclusivo en hora de Perú.</param>
    /// <param name="hastaExclusiva">Fin exclusivo en hora de Perú.</param>
    /// <param name="cancellationToken">Token para cancelar la consulta.</param>
    /// <returns>Filas mínimas para los cálculos y la exportación.</returns>
    Task<IReadOnlyList<FilaReporteComprobante>> ListarComprobantesAsync(int empresaId, DateTime desde, DateTime hastaExclusiva, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene el resumen de todas las empresas activas a las que el usuario tiene acceso. La relación se hace
    /// dentro de la consulta para que nunca se pueda pedir la vista de otro usuario.
    /// </summary>
    /// <param name="usuarioIdPublico">Identificador público del usuario autenticado.</param>
    /// <param name="desde">Inicio inclusivo del período.</param>
    /// <param name="hastaExclusiva">Fin exclusivo del período.</param>
    /// <param name="cancellationToken">Token para cancelar la consulta.</param>
    /// <returns>Empresas con sus totales y alertas básicas.</returns>
    Task<IReadOnlyList<FilaResumenMultiempresa>> ListarResumenMultiempresaAsync(Guid usuarioIdPublico, DateTime desde, DateTime hastaExclusiva, CancellationToken cancellationToken = default);
}

/// <summary>Fila mínima de un comprobante para panel, reporte y exportación.</summary>
public sealed record FilaReporteComprobante(Guid IdPublico, string TipoDocumento, string Serie, int Numero, DateTime FechaEmision, string ClienteNombre, string ClienteNumeroDocumento, string Moneda, decimal Total, EstadoComprobante Estado, string SunatMensaje);

/// <summary>Resumen de una empresa a la que el usuario tiene acceso.</summary>
public sealed record FilaResumenMultiempresa(Guid EmpresaIdPublico, string Ruc, string RazonSocial, decimal TotalVentas, int Emitidos, int Pendientes, int Rechazados, DateTime? CertificadoVence);