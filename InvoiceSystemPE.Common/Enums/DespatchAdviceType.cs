namespace InvoiceSystemPE.Common.Enums;

/// <summary>
/// Tipo de Guía de Remisión Electrónica conforme al catálogo 01 de SUNAT.
/// </summary>
public enum DespatchAdviceType : byte
{
    /// <summary>Guía de Remisión Electrónica emitida por quien remite los bienes.</summary>
    Sender = 9,

    /// <summary>Guía de Remisión Electrónica emitida por quien transporta los bienes.</summary>
    Carrier = 31
}