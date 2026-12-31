using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Documents;

/// <summary>
/// Nombres para el usuario de los tipos y estados de comprobante, importes con su signo y situación del comprobante:
/// lo comparten el listado, el panel y los reportes para que digan lo mismo.
/// </summary>
public static class DocumentTexts
{
    /// <summary>Nombre del tipo ("Factura electrónica").</summary>
    /// <param name="type">Catálogo 01.</param>
    /// <returns>El nombre.</returns>
    public static string Type(string type)
    {
        return type switch
        {
            DocumentType.Invoice => AppResponseMessages.DocumentLabels.Invoice,
            DocumentType.Receipt => AppResponseMessages.DocumentLabels.Receipt,
            DocumentType.CreditNote => AppResponseMessages.DocumentLabels.CreditNote,
            DocumentType.DebitNote => AppResponseMessages.DocumentLabels.DebitNote,
            _ => AppResponseMessages.DocumentLabels.ElectronicDocument
        };
    }

    /// <summary>Estado en palabras del usuario ("Aceptado con observaciones").</summary>
    /// <param name="status">Estado interno.</param>
    /// <returns>El texto.</returns>
    public static string Status(DocumentStatus status)
    {
        return status switch
        {
            DocumentStatus.Accepted => AppResponseMessages.DocumentLabels.StatusAccepted,
            DocumentStatus.AcceptedWithObservations => AppResponseMessages.DocumentLabels.StatusAcceptedWithObservations,
            DocumentStatus.Rejected => AppResponseMessages.DocumentLabels.StatusRejected,
            DocumentStatus.Voided => AppResponseMessages.DocumentLabels.StatusVoided,
            DocumentStatus.SubmissionError => AppResponseMessages.DocumentLabels.StatusSendError,
            DocumentStatus.Sent => AppResponseMessages.DocumentLabels.StatusSent,
            _ => AppResponseMessages.DocumentLabels.StatusPending
        };
    }

    /// <summary>Si cuenta como venta: aceptado por SUNAT (con o sin observaciones).</summary>
    /// <param name="status">Estado.</param>
    /// <returns><c>true</c> si es venta.</returns>
    public static bool IsSale(DocumentStatus status)
    {
        return status is DocumentStatus.Accepted or DocumentStatus.AcceptedWithObservations;
    }

    /// <summary>Si espera respuesta de SUNAT (por enviar, enviado o con error de envío que se reintenta).</summary>
    /// <param name="status">Estado.</param>
    /// <returns><c>true</c> si está pendiente.</returns>
    public static bool IsPending(DocumentStatus status)
    {
        return status is DocumentStatus.SubmissionPending or DocumentStatus.Sent or DocumentStatus.SubmissionError;
    }

    /// <summary>Importe con signo para sumar ventas: la nota de crédito resta.</summary>
    /// <param name="type">Catálogo 01.</param>
    /// <param name="total">Total del comprobante.</param>
    /// <returns>El importe con signo.</returns>
    public static decimal NetAmount(string type, decimal total)
    {
        return type == DocumentType.CreditNote ? -total : total;
    }

    /// <summary>Situación para el panel: anulación pedida, notas que lo modifican y documento que modifica.</summary>
    /// <param name="status">Estado del comprobante.</param>
    /// <param name="modifiedDocument">En una nota, el comprobante que modifica ("F001-00000001").</param>
    /// <param name="data">Situación leída de la base; <c>null</c> si no tiene anulación ni notas.</param>
    /// <returns>La situación.</returns>
    public static DocumentState State(DocumentStatus status, string modifiedDocument, DocumentStateData data)
    {
        // Ya anulado: basta con el estado. Una anulación aceptada deja el comprobante en Anulado.
        var voiding = status == DocumentStatus.Voided ? null : data?.VoidingStatus switch
        {
            BatchSubmissionStatus.Generated or BatchSubmissionStatus.Sent or BatchSubmissionStatus.SubmissionError => "InProcess",
            BatchSubmissionStatus.Rejected => "Rejected",
            _ => null
        };

        return new DocumentState(voiding, voiding is null ? null : data.VoidingBatch, voiding is null ? null : data.VoidingMessage,
            data?.CreditNotes ?? 0, data?.DebitNotes ?? 0, modifiedDocument);
    }
}