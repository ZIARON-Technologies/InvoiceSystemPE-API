namespace InvoiceSystemPE.Application.Documents;

/// <summary>
/// Lo que le pasó a un comprobante después de emitirlo, para mostrarlo en el listado y el detalle.
/// </summary>
/// <param name="Voiding"><c>InProcess</c> (pedida y sin respuesta final de SUNAT), <c>Rechazada</c> (SUNAT no la aceptó; se puede volver a pedir) o <c>null</c>.</param>
/// <param name="VoidingBatch">Identificador del lote de la última anulación (RA-… o RC-…).</param>
/// <param name="VoidingMessage">Mensaje de SUNAT de ese lote (por ejemplo, el motivo del rechazo).</param>
/// <param name="CreditNotes">Notas de crédito vigentes que lo modifican.</param>
/// <param name="DebitNotes">Notas de débito vigentes que lo modifican.</param>
/// <param name="ModifiedDocument">En una nota, el comprobante que modifica ("F001-00000001"); si no, <c>null</c>.</param>
public sealed record DocumentState(
    string Voiding,
    string VoidingBatch,
    string VoidingMessage,
    int CreditNotes,
    int DebitNotes,
    string ModifiedDocument);