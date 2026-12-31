namespace InvoiceSystemPE.Application.Documents;

/// <summary>
/// Qué se puede hacer con un comprobante ya emitido: darlo de baja y emitirle notas.
/// </summary>
/// <param name="CanVoid">Se puede pedir su baja (comunicación de baja o resumen diario).</param>
/// <param name="NotReasonVoid">Por qué no se puede dar de baja, para mostrarlo; <c>null</c> si se puede o si no aplica.</param>
/// <param name="VoidUntil">Último día para pedir la baja; <c>null</c> si no aplica.</param>
/// <param name="CanIssueCreditNote">Admite otra nota de crédito.</param>
/// <param name="CanIssueDebitNote">Admite otra nota de débito.</param>
/// <param name="NoteNotReason">Por qué no admite notas, para mostrarlo; <c>null</c> si las admite o si no aplica.</param>
/// <param name="CreditNoteBalance">Importe que aún puede cubrir una nota de crédito.</param>
public sealed record DocumentActions(
    bool CanVoid,
    string NotReasonVoid,
    DateOnly? VoidUntil,
    bool CanIssueCreditNote,
    bool CanIssueDebitNote,
    string NoteNotReason,
    decimal CreditNoteBalance);