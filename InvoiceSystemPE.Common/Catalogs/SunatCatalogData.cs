namespace InvoiceSystemPE.Common.Catalogs;

/// <summary>
/// Un catálogo del Anexo N.° 8 de SUNAT (por ejemplo el 07: tipo de afectación del IGV).
/// </summary>
public sealed record SunatCatalogData(string Number, string Name, IReadOnlyList<SunatCatalogDataItem> Items);