using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Application.DespatchAdvices;

/// <summary>Datos de una Guía de Remisión Electrónica remitente (09) o transportista (31).</summary>
public sealed record DespatchAdviceData
{
    /// <summary>Remitente (09) o Transportista (31).</summary>
    public DespatchAdviceType Type { get; init; }

    /// <summary>Serie T### (remitente) o V### (transportista).</summary>
    public string Series { get; init; }

    /// <summary>
    /// Fecha del traslado: inicio del traslado (privado y guía transportista) o entrega de los bienes al transportista
    /// (público). No puede ser anterior a hoy.
    /// </summary>
    public DateTime TransferStartDate { get; init; }

    /// <summary>Catálogo 20 (solo guía remitente).</summary>
    public string TransferReason { get; init; }

    /// <summary>Descripción del motivo cuando es 13 (Otros).</summary>
    public string ReasonDescription { get; init; }

    /// <summary>Catálogo 18: 01 público, 02 privado (solo guía remitente).</summary>
    public string TransportMode { get; init; }

    /// <summary>Traslado en vehículo de categoría M1 o L (auto o moto): no se informa vehículo ni conductor.</summary>
    public bool LM1Vehicle { get; init; }

    /// <summary>Observaciones (hasta 250 caracteres, sin saltos de línea).</summary>
    public string Observations { get; init; }

    /// <summary>Destinatario. En los motivos 02, 04, 07 y 18 es la propia empresa y se completa solo.</summary>
    public DespatchAdvicePart Recipient { get; init; }

    /// <summary>Proveedor (obligatorio en los motivos 02 Compra y 07 Recojo de bienes transformados).</summary>
    public DespatchAdvicePart Provider { get; init; }

    /// <summary>Comprador (obligatorio en el motivo 03 Venta con entrega a terceros).</summary>
    public DespatchAdvicePart Buyer { get; init; }

    /// <summary>Remitente de los bienes (obligatorio en la guía transportista).</summary>
    public DespatchAdvicePart Sender { get; init; }

    /// <summary>Guía transportista: quién paga el flete (Remitente o Tercero).</summary>
    public string FreightPayer { get; init; }

    /// <summary>Guía transportista: datos de quien paga el flete cuando es un tercero.</summary>
    public DespatchAdvicePart Payer { get; init; }

    /// <summary>Punto de partida.</summary>
    public DespatchAdvicePoint Departure { get; init; }

    /// <summary>Punto de llegada.</summary>
    public DespatchAdvicePoint Arrival { get; init; }

    /// <summary>Transportista (guía remitente con transporte público).</summary>
    public DespatchAdviceCarrier Carrier { get; init; }

    /// <summary>Guía transportista: número de registro MTC de la empresa emisora.</summary>
    public string MtcRecord { get; init; }

    /// <summary>Placa del vehículo principal (transporte privado y guía transportista).</summary>
    public string VehiclePlate { get; init; }

    /// <summary>Conductor principal (transporte privado y guía transportista).</summary>
    public DespatchAdviceDriver Driver { get; init; }

    /// <summary>Documentos relacionados (hasta 10).</summary>
    public IReadOnlyList<DespatchAdviceRelatedDocumentInput> Documents { get; init; } = [];

    /// <summary>Bienes trasladados.</summary>
    public IReadOnlyList<DespatchAdviceItemData> Items { get; init; } = [];

    /// <summary>Peso bruto total de la carga.</summary>
    public decimal GrossWeight { get; init; }

    /// <summary>KGM o TNE.</summary>
    public string WeightUnit { get; init; } = "KGM";

    /// <summary>Evita registrar dos veces la misma guía si se repite el pedido.</summary>
    public string IdempotencyKey { get; init; }
}