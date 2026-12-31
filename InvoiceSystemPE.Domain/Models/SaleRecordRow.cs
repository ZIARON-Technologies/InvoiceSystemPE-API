using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Domain.Models;

/// <summary>Comprobante con los importes del Registro de Ventas e Ingresos Electrónico.</summary>
/// <param name="DocumentType">01, 03, 07 u 08.</param>
/// <param name="Series">Serie.</param>
/// <param name="Number">Número.</param>
/// <param name="IssueDate">Fecha de emisión (hora de Perú).</param>
/// <param name="CustomerDocumentType">Catálogo 06.</param>
/// <param name="CustomerDocumentNumber">Documento del cliente.</param>
/// <param name="CustomerName">Nombre o razón social del cliente.</param>
/// <param name="Export">Valor facturado de la exportación.</param>
/// <param name="TaxableBase">Base imponible gravada (sin los anticipos deducidos).</param>
/// <param name="Igv">IGV.</param>
/// <param name="Exempt">Importe exonerado (sin los anticipos deducidos).</param>
/// <param name="Nontaxable">Importe inafecto (sin los anticipos deducidos).</param>
/// <param name="Icbper">ICBPER.</param>
/// <param name="Total">Importe total.</param>
/// <param name="Currency">Moneda.</param>
/// <param name="ExchangeRate">Tipo de cambio, si la moneda no es PEN.</param>
/// <param name="Status">Estado en SUNAT.</param>
/// <param name="TypeModified">Tipo del comprobante que modifica una nota.</param>
/// <param name="ModifiedSeries">Serie del comprobante que modifica una nota.</param>
/// <param name="NumberModified">Número del comprobante que modifica una nota.</param>
/// <param name="DateModified">Fecha de emisión del comprobante que modifica una nota.</param>
public sealed record SaleRecordRow(
    string DocumentType,
    string Series,
    int Number,
    DateTime IssueDate,
    string CustomerDocumentType,
    string CustomerDocumentNumber,
    string CustomerName,
    decimal Export,
    decimal TaxableBase,
    decimal Igv,
    decimal Exempt,
    decimal Nontaxable,
    decimal Icbper,
    decimal Total,
    string Currency,
    decimal? ExchangeRate,
    DocumentStatus Status,
    string TypeModified,
    string ModifiedSeries,
    int? NumberModified,
    DateTime? DateModified);