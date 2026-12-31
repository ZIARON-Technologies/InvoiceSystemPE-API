namespace InvoiceSystemPE.Common.Enums;

/// <summary>
/// A quién se envían los comprobantes.
/// </summary>
public enum SubmissionMode : byte
{
    /// <summary>
    /// Envío directo a SUNAT.
    /// </summary>
    Sunat = 1,
    /// <summary>
    /// Envío a través de un operador de servicios electrónicos (OSE).
    /// </summary>
    Ose = 2
}