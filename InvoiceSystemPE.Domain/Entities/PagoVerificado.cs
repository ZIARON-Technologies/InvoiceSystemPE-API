namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Constancia de un pago consultado en el proveedor, pendiente de aplicar al plan.</summary>
public sealed class PagoVerificado : EntidadAuditable
{
    /// <summary>Identificador interno.</summary>
    public long Id { get; set; }

    /// <summary>Identificador público de la constancia.</summary>
    public Guid IdPublico { get; set; } = Guid.NewGuid();

    /// <summary>Intento de pago al que pertenece.</summary>
    public long IntentoPagoId { get; set; }

    /// <summary>Referencia de la orden del proveedor que fue consultada.</summary>
    public string ReferenciaProveedor { get; set; }

    /// <summary>Importe contrastado con la orden comercial.</summary>
    public decimal Importe { get; set; }

    /// <summary>Moneda informada y verificada.</summary>
    public string Moneda { get; set; }

    /// <summary>Instante UTC de la consulta exitosa al proveedor.</summary>
    public DateTime VerificadoEl { get; set; }

    /// <summary>Mayor importe devuelto confirmado por el proveedor, expresado en céntimos.</summary>
    public long CentimosDevueltos { get; set; }

    /// <summary>Indica que se detectó una disputa; se conserva hasta revisión administrativa.</summary>
    public bool DisputaDetectada { get; set; }

    /// <summary>Indica que se detectó una reversión de captura o pago.</summary>
    public bool ReversionDetectada { get; set; }

    /// <summary>Requiere revisión operativa de la incidencia.</summary>
    public bool RevisionRequerida { get; set; }

    /// <summary>Intento asociado.</summary>
    public IntentoPago IntentoPago { get; set; }
}