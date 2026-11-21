namespace InvoiceSystemPE.Common.Enums;

/// <summary>
/// Estado de una Guía de Remisión Electrónica durante su ciclo de emisión ante SUNAT.
/// </summary>
public enum EstadoGuiaRemision : byte
{
    /// <summary>La guía aún puede editarse.</summary>
    Borrador = 0,

    /// <summary>La guía espera ser enviada por el Worker.</summary>
    PendienteEnvio = 1,

    /// <summary>La guía fue enviada y se espera la respuesta de SUNAT.</summary>
    Enviada = 2,

    /// <summary>SUNAT aceptó la guía.</summary>
    Aceptada = 3,

    /// <summary>SUNAT aceptó la guía con observaciones.</summary>
    AceptadaConObservaciones = 4,

    /// <summary>SUNAT rechazó la guía.</summary>
    Rechazada = 5,

    /// <summary>Ocurrió un error temporal y el Worker volverá a intentar el envío.</summary>
    ErrorEnvio = 6,

    /// <summary>La guía fue dada de baja o quedó sin conformidad.</summary>
    Anulada = 7
}