namespace InvoiceSystemPE.Common.Enums;

/// <summary>
/// Estado de una Guía de Remisión Electrónica durante su ciclo de emisión ante SUNAT.
/// </summary>
public enum DespatchAdviceStatus : byte
{
    /// <summary>La guía aún puede editarse.</summary>
    Draft = 0,

    /// <summary>La guía espera ser enviada por el Worker.</summary>
    SubmissionPending = 1,

    /// <summary>La guía fue enviada y se espera la respuesta de SUNAT.</summary>
    Sent = 2,

    /// <summary>SUNAT aceptó la guía.</summary>
    Accepted = 3,

    /// <summary>SUNAT aceptó la guía con observaciones.</summary>
    AcceptedWithObservations = 4,

    /// <summary>SUNAT rechazó la guía.</summary>
    Rejected = 5,

    /// <summary>Ocurrió un error temporal y el Worker volverá a intentar el envío.</summary>
    SubmissionError = 6,

    /// <summary>La guía fue dada de baja o quedó sin conformidad.</summary>
    Voided = 7
}