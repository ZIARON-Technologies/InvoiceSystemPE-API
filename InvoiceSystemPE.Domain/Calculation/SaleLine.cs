using InvoiceSystemPE.Common.Catalogs;

namespace InvoiceSystemPE.Domain.Calculation;

/// <summary>
/// Una línea de la venta: lo que se cobra y cómo se describe en el comprobante.
/// </summary>
public sealed record SaleLine(
    SaleItem Sale,
    string Description,
    string UnitOfMeasure = UnitOfMeasure.Unit,
    string Code = null,
    string SunatProductCode = null,
    int? ProductId = null);