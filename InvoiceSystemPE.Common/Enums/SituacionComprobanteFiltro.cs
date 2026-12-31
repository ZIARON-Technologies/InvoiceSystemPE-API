namespace InvoiceSystemPE.Common.Enums;

/// <summary>
/// Filtro del listado por lo que le pasó al comprobante después de emitirlo.
/// </summary>
public enum SituacionComprobanteFiltro : byte
{
    /// <summary>Tiene al menos una nota de crédito vigente.</summary>
    ConNotaCredito = 1,

    /// <summary>Tiene al menos una nota de débito vigente.</summary>
    ConNotaDebito = 2,

    /// <summary>Anulación pedida y sin respuesta final de SUNAT.</summary>
    AnulacionEnProceso = 3,

    /// <summary>La última anulación fue rechazada por SUNAT (se puede volver a pedir).</summary>
    AnulacionRechazada = 4
}