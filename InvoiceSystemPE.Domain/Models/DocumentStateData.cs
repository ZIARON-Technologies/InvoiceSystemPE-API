using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Domain.Models;

/// <summary>
/// Lo que le pasó a un comprobante después de emitirlo: su última solicitud de anulación y cuántas notas lo modifican.
/// </summary>
/// <param name="DocumentId">Comprobante.</param>
/// <param name="VoidingStatus">Estado del último lote (baja o resumen) que lo anula; <c>null</c> si no se pidió.</param>
/// <param name="VoidingBatch">Identificador de ese lote (RA-… o RC-…).</param>
/// <param name="VoidingMessage">Mensaje de SUNAT de ese lote.</param>
/// <param name="CreditNotes">Notas de crédito vigentes (no rechazadas ni anuladas) que lo modifican.</param>
/// <param name="DebitNotes">Notas de débito vigentes que lo modifican.</param>
public sealed record DocumentStateData(
    long DocumentId,
    BatchSubmissionStatus? VoidingStatus,
    string VoidingBatch,
    string VoidingMessage,
    int CreditNotes,
    int DebitNotes)
{
    /// <summary>Suma de los totales de las notas de crédito vigentes que lo modifican.</summary>
    public decimal CreditNotesTotal { get; init; }

    /// <summary>
    /// Nota de crédito vigente que lo anula por completo (motivo 01, 02 o 06), como "FC01-00000001"; <c>null</c> si no tiene.
    /// </summary>
    public string VoidedWithNote { get; init; }
}