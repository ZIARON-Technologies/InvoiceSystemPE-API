namespace InvoiceSystemPE.Common.Enums;

/// <summary>
/// Condición del comprobante dentro del resumen diario.
/// </summary>
public enum ConditionSummary : byte
{
    /// <summary>
    /// Se informa el comprobante por primera vez.
    /// </summary>
    Add = 1,
    /// <summary>
    /// Se corrige un comprobante ya informado.
    /// </summary>
    Modify = 2,
    /// <summary>
    /// Se anula un comprobante ya informado.
    /// </summary>
    Void = 3
}