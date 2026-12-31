namespace InvoiceSystemPE.Domain.Models;

/// <summary>
/// Comprobante incluido en un resumen o una baja.
/// </summary>
/// <param name="DocumentType">Catálogo 01 (01 factura, 03 boleta, 07 nota de crédito, 08 nota de débito).</param>
/// <param name="SeriesNumber">Serie y número con 8 dígitos ("F001-00000003").</param>
public sealed record BatchDocument(string DocumentType, string SeriesNumber);