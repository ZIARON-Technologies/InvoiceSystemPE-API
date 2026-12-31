using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Documents;

/// <summary>
/// Reglas de baja y de notas sobre un comprobante emitido. Las usan el detalle (para mostrar u ocultar acciones) y la API
/// (para rechazar la operación), así ambos dicen lo mismo.
/// </summary>
public static class DocumentOperationRules
{
    /// <summary>Días calendario, desde la emisión, para dar de baja un comprobante ante SUNAT.</summary>
    public const int VoidingDeadlineDays = 7;

    /// <summary>Calcula las acciones permitidas.</summary>
    /// <param name="document">Comprobante emitido.</param>
    /// <param name="data">Anulación y notas leídas de la base; <c>null</c> si no tiene.</param>
    /// <param name="today">Fecha de hoy en Perú.</param>
    /// <returns>Las acciones permitidas y, si no, el motivo.</returns>
    public static DocumentActions Evaluate(Document document, DocumentStateData data, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(document);
        var accepted = document.Status is DocumentStatus.Accepted or DocumentStatus.AcceptedWithObservations;
        var inProcess = data?.VoidingStatus is BatchSubmissionStatus.Generated or BatchSubmissionStatus.Sent or BatchSubmissionStatus.SubmissionError;
        if (!accepted || inProcess)
        {
            // Sin aceptar, anulado o con una baja sin respuesta: nada que ofrecer (el detalle ya explica el estado).
            return new DocumentActions(false, null, null, false, false, null, 0);
        }

        var voidUntil = DateOnly.FromDateTime(document.IssueDate).AddDays(VoidingDeadlineDays);
        var voidedWithNote = data?.VoidedWithNote is not null;
        var notReasonVoid = NotReasonVoid(data, voidUntil, today);

        if (DocumentType.IsNote(document.DocumentType))
        {
            // Una nota se da de baja, pero no recibe notas (SUNAT no admite una nota sobre otra).
            return new DocumentActions(notReasonVoid is null, notReasonVoid, voidUntil, false, false, null, 0);
        }

        var balance = Math.Max(0, document.Total - (data?.CreditNotesTotal ?? 0));
        var noteNotReason = voidedWithNote ? AppResponseMessages.BusinessErrors.Conflict182 : null;
        return new DocumentActions(notReasonVoid is null, notReasonVoid, voidUntil,
            !voidedWithNote && balance > 0, !voidedWithNote, noteNotReason, voidedWithNote ? 0 : balance);
    }

    /// <summary>Por qué no se puede pedir la baja; <c>null</c> si se puede.</summary>
    /// <param name="data">Anulación y notas del comprobante.</param>
    /// <param name="voidUntil">Último día del plazo.</param>
    /// <param name="today">Fecha de hoy en Perú.</param>
    /// <returns>El mensaje, o <c>null</c>.</returns>
    private static string NotReasonVoid(DocumentStateData data, DateOnly voidUntil, DateOnly today)
    {
        if (data?.VoidedWithNote is not null)
        {
            return AppResponseMessages.BusinessErrors.Conflict182;
        }

        if (data is not null && data.CreditNotes + data.DebitNotes > 0)
        {
            return AppResponseMessages.BusinessErrors.Conflict181;
        }

        return today > voidUntil ? AppResponseMessages.BusinessErrors.Conflict180 : null;
    }
}