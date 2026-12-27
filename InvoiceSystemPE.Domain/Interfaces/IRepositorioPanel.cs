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

    /// <summary>Empresas activas cuyo certificado vence antes de <paramref name="hasta"/> (y no venció hace más de un día).</summary>
    /// <param name="desde">Límite inferior (UTC).</param>
    /// <param name="hasta">Límite superior (UTC).</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Las empresas con sus administradores.</returns>
    Task<IReadOnlyList<CertificadoPorVencer>> CertificadosPorVencerAsync(DateTime desde, DateTime hasta, CancellationToken cancellationToken = default);

    /// <summary>
    /// Comprobantes de venta (factura, boleta y notas) de la empresa en un período, con los importes que pide el
    /// Registro de Ventas e Ingresos Electrónico (SIRE).
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="desde">Inicio inclusivo en hora de Perú.</param>
    /// <param name="hastaExclusiva">Fin exclusivo en hora de Perú.</param>
    /// <param name="cancellationToken">Token para cancelar la consulta.</param>
    /// <returns>Filas ordenadas por fecha, tipo, serie y número.</returns>
    Task<IReadOnlyList<FilaRegistroVentas>> ListarRegistroVentasAsync(int empresaId, DateTime desde, DateTime hastaExclusiva, CancellationToken cancellationToken = default);
}

/// <summary>Comprobante con los importes del Registro de Ventas e Ingresos Electrónico.</summary>
/// <param name="TipoDocumento">01, 03, 07 u 08.</param>
/// <param name="Serie">Serie.</param>
/// <param name="Numero">Número.</param>
/// <param name="FechaEmision">Fecha de emisión (hora de Perú).</param>
/// <param name="ClienteTipoDocumento">Catálogo 06.</param>
/// <param name="ClienteNumeroDocumento">Documento del cliente.</param>
/// <param name="ClienteNombre">Nombre o razón social del cliente.</param>
/// <param name="Exportacion">Valor facturado de la exportación.</param>
/// <param name="BaseGravada">Base imponible gravada (sin los anticipos deducidos).</param>
/// <param name="Igv">IGV.</param>
/// <param name="Exonerado">Importe exonerado (sin los anticipos deducidos).</param>
/// <param name="Inafecto">Importe inafecto (sin los anticipos deducidos).</param>
/// <param name="Icbper">ICBPER.</param>
/// <param name="Total">Importe total.</param>
/// <param name="Moneda">Moneda.</param>
/// <param name="TipoCambio">Tipo de cambio, si la moneda no es PEN.</param>
/// <param name="Estado">Estado en SUNAT.</param>
/// <param name="ModificadoTipo">Tipo del comprobante que modifica una nota.</param>
/// <param name="ModificadoSerie">Serie del comprobante que modifica una nota.</param>
/// <param name="ModificadoNumero">Número del comprobante que modifica una nota.</param>
/// <param name="ModificadoFecha">Fecha de emisión del comprobante que modifica una nota.</param>
public sealed record FilaRegistroVentas(
    string TipoDocumento,
    string Serie,
    int Numero,
    DateTime FechaEmision,
    string ClienteTipoDocumento,
    string ClienteNumeroDocumento,
    string ClienteNombre,
    decimal Exportacion,
    decimal BaseGravada,
    decimal Igv,
    decimal Exonerado,
    decimal Inafecto,
    decimal Icbper,
    decimal Total,
    string Moneda,
    decimal? TipoCambio,
    EstadoComprobante Estado,
    string ModificadoTipo,
    string ModificadoSerie,
    int? ModificadoNumero,
    DateTime? ModificadoFecha);

/// <summary>Fila mínima de un comprobante para panel, reporte y exportación.</summary>
/// <summary>Empresa con certificado digital por vencer y sus administradores (para avisarles por correo).</summary>
/// <param name="EmpresaId">Empresa.</param>
/// <param name="CuentaId">Cuenta dueña.</param>
/// <param name="RazonSocial">Razón social.</param>
/// <param name="CertificadoVence">Vencimiento del certificado (UTC).</param>
/// <param name="Administradores">Correo y nombre de los administradores activos.</param>
public sealed record CertificadoPorVencer(int EmpresaId, int CuentaId, string RazonSocial, DateTime CertificadoVence, IReadOnlyList<(string Correo, string Nombre)> Administradores);

public sealed record FilaReporteComprobante(Guid IdPublico, string TipoDocumento, string Serie, int Numero, DateTime FechaEmision, string ClienteNombre, string ClienteNumeroDocumento, string Moneda, decimal Total, EstadoComprobante Estado, string SunatMensaje)
{
    /// <summary>Identificador interno (para leer notas y anulación de los últimos comprobantes).</summary>
    public long Id { get; init; }

    /// <summary>En una nota: serie y número del comprobante que modifica ("F001-00000001").</summary>
    public string DocumentoModificado { get; init; }
}

/// <summary>Resumen de una empresa a la que el usuario tiene acceso.</summary>
public sealed record FilaResumenMultiempresa(Guid EmpresaIdPublico, string Ruc, string RazonSocial, decimal TotalVentas, int Emitidos, int Pendientes, int Rechazados, DateTime? CertificadoVence);