using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Consultas agregadas, de solo lectura, para el panel y los reportes. No expone entidades ni permite
/// saltarse el aislamiento de la empresa activa.
/// </summary>
public interface IPanelRepository
{
    /// <summary>
    /// Obtiene los comprobantes de una empresa dentro de un período cerrado por fechas.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="from">Inicio inclusivo en hora de Perú.</param>
    /// <param name="untilExclusive">Fin exclusivo en hora de Perú.</param>
    /// <param name="cancellationToken">Token para cancelar la consulta.</param>
    /// <returns>Filas mínimas para los cálculos y la exportación.</returns>
    Task<IReadOnlyList<DocumentReportRow>> ListDocumentsAsync(int companyId, DateTime from, DateTime untilExclusive, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene el resumen de todas las empresas activas a las que el usuario tiene acceso. La relación se hace
    /// dentro de la consulta para que nunca se pueda pedir la vista de otro usuario.
    /// </summary>
    /// <param name="userPublicId">Identificador público del usuario autenticado.</param>
    /// <param name="from">Inicio inclusivo del período.</param>
    /// <param name="untilExclusive">Fin exclusivo del período.</param>
    /// <param name="cancellationToken">Token para cancelar la consulta.</param>
    /// <returns>Empresas con sus totales y alertas básicas.</returns>
    Task<IReadOnlyList<MulticompanySummaryRow>> ListMulticompanySummaryAsync(Guid userPublicId, DateTime from, DateTime untilExclusive, CancellationToken cancellationToken = default);

    /// <summary>Empresas activas cuyo certificado vence antes de <paramref name="until"/> (y no venció hace más de un día).</summary>
    /// <param name="from">Límite inferior (UTC).</param>
    /// <param name="until">Límite superior (UTC).</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Las empresas con sus administradores.</returns>
    Task<IReadOnlyList<ExpiringCertificate>> ExpiringCertificatesAsync(DateTime from, DateTime until, CancellationToken cancellationToken = default);

    /// <summary>
    /// Comprobantes de venta (factura, boleta y notas) de la empresa en un período, con los importes que pide el
    /// Registro de Ventas e Ingresos Electrónico (SIRE).
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="from">Inicio inclusivo en hora de Perú.</param>
    /// <param name="untilExclusive">Fin exclusivo en hora de Perú.</param>
    /// <param name="cancellationToken">Token para cancelar la consulta.</param>
    /// <returns>Filas ordenadas por fecha, tipo, serie y número.</returns>
    Task<IReadOnlyList<SaleRecordRow>> ListSaleRecordAsync(int companyId, DateTime from, DateTime untilExclusive, CancellationToken cancellationToken = default);
}