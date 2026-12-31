namespace InvoiceSystemPE.Common.Enums;

/// <summary>
/// Filtro del listado por lo que le pasó al comprobante después de emitirlo.
/// </summary>
public enum DocumentStateFilter : byte
{
    /// <summary>Tiene al menos una nota de crédito vigente.</summary>
    WithCreditNote = 1,

    /// <summary>Tiene al menos una nota de débito vigente.</summary>
    WithDebitNote = 2,

    /// <summary>Anulación pedida y sin respuesta final de SUNAT.</summary>
    VoidingInProcess = 3,

    /// <summary>La última anulación fue rechazada por SUNAT (se puede volver a pedir).</summary>
    RejectedVoiding = 4
}