namespace InvoiceSystemPE.Application.Documents;

/// <summary>
/// Documento y sustento obligatorios al emitir una nota electrónica.
/// </summary>
/// <param name="PublicIdModifiedDocument">Factura electrónica o boleta electrónica aceptada que la nota modifica.</param>
/// <param name="ReasonCode">Catálogo 09 para crédito o catálogo 10 para débito.</param>
/// <param name="Support">Motivo legible para SUNAT, de 1 a 500 caracteres sin saltos de línea.</param>
public sealed record NoteData(Guid? PublicIdModifiedDocument, string ReasonCode, string Support);