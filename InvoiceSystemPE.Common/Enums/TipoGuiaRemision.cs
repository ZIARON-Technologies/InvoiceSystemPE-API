namespace InvoiceSystemPE.Common.Enums;

/// <summary>
/// Tipo de Guía de Remisión Electrónica conforme al catálogo 01 de SUNAT.
/// </summary>
public enum TipoGuiaRemision : byte
{
    /// <summary>Guía de Remisión Electrónica emitida por quien remite los bienes.</summary>
    Remitente = 9,

    /// <summary>Guía de Remisión Electrónica emitida por quien transporta los bienes.</summary>
    Transportista = 31
}