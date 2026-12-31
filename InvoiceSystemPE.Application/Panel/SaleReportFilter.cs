using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Application.Panel;

/// <summary>Filtros opcionales del reporte de ventas.</summary>
/// <param name="DocumentType">Catálogo 01; vacío: todos.</param>
/// <param name="Status">Estado; <c>null</c>: todos.</param>
public sealed record SaleReportFilter(string DocumentType = null, DocumentStatus? Status = null);