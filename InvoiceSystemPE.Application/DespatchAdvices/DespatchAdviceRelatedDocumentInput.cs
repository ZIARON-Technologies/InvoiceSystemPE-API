namespace InvoiceSystemPE.Application.DespatchAdvices;

/// <summary>Documento relacionado al traslado (catálogo 61).</summary>
/// <param name="DocumentType">01 factura, 03 boleta, 04 liquidación de compra, 09 guía remitente, 12 ticket, 48 comprobante de operaciones, 80 constancia de detracción, etc.</param>
/// <param name="Number">Serie y número, por ejemplo F001-123.</param>
/// <param name="IssuerRuc">RUC de quien emitió el documento (obligatorio para comprobantes y guías).</param>
public sealed record DespatchAdviceRelatedDocumentInput(string DocumentType, string Number, string IssuerRuc);