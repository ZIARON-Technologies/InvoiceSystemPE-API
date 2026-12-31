namespace InvoiceSystemPE.Common.Enums;

/// <summary>
/// Forma de pago del comprobante.
/// </summary>
public enum PaymentTerms : byte
{
    /// <summary>
    /// Pago al contado.
    /// </summary>
    Cash = 1,
    /// <summary>
    /// Pago al crédito, en cuotas.
    /// </summary>
    Credit = 2
}