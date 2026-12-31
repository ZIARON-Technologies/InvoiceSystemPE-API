namespace InvoiceSystemPE.Application.Series;

/// <summary>
/// Una serie, como la ve la pantalla.
/// </summary>
/// <param name="DocumentType">Código del catálogo 01.</param>
/// <param name="NameDocumentType">Nombre del tipo ("Factura").</param>
/// <param name="Code">Código de la serie.</param>
/// <param name="LastNumber">Último número usado.</param>
/// <param name="NumberNext">Número que tomará el próximo comprobante.</param>
/// <param name="Active">Si se puede usar para emitir.</param>
public sealed record DocumentSeriesDetail(string DocumentType, string NameDocumentType, string Code, int LastNumber, int NumberNext, bool Active);