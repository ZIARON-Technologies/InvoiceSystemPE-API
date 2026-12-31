using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Application.DespatchAdvices;

/// <summary>Detalle de una GRE emitida.</summary>
public sealed record DespatchAdviceDetail
{
    /// <summary>Identificador público.</summary>
    public Guid PublicId { get; init; }

    /// <summary>Remitente o Transportista.</summary>
    public DespatchAdviceType Type { get; init; }

    /// <summary>Serie.</summary>
    public string Series { get; init; }

    /// <summary>Número.</summary>
    public int Number { get; init; }

    /// <summary>Fecha y hora de emisión (hora de Perú).</summary>
    public DateTime IssueDate { get; init; }

    /// <summary>Fecha del traslado.</summary>
    public DateTime TransferStartDate { get; init; }

    /// <summary>Catálogo 20.</summary>
    public string TransferReason { get; init; }

    /// <summary>Descripción del motivo 13.</summary>
    public string ReasonDescription { get; init; }

    /// <summary>Catálogo 18.</summary>
    public string TransportMode { get; init; }

    /// <summary>Vehículo de categoría M1 o L.</summary>
    public bool LM1Vehicle { get; init; }

    /// <summary>Observaciones.</summary>
    public string Observations { get; init; }

    /// <summary>Destinatario.</summary>
    public DespatchAdvicePart Recipient { get; init; }

    /// <summary>Proveedor (motivos 02 y 07).</summary>
    public DespatchAdvicePart Provider { get; init; }

    /// <summary>Comprador (motivo 03).</summary>
    public DespatchAdvicePart Buyer { get; init; }

    /// <summary>Remitente (guía transportista).</summary>
    public DespatchAdvicePart Sender { get; init; }

    /// <summary>Quién paga el flete (guía transportista).</summary>
    public string FreightPayer { get; init; }

    /// <summary>Tercero que paga el flete.</summary>
    public DespatchAdvicePart Payer { get; init; }

    /// <summary>Punto de partida.</summary>
    public DespatchAdvicePoint Departure { get; init; }

    /// <summary>Punto de llegada.</summary>
    public DespatchAdvicePoint Arrival { get; init; }

    /// <summary>Transportista (público) o datos MTC del emisor (guía transportista).</summary>
    public DespatchAdviceCarrier Carrier { get; init; }

    /// <summary>Placa del vehículo principal.</summary>
    public string VehiclePlate { get; init; }

    /// <summary>Conductor principal.</summary>
    public DespatchAdviceDriver Driver { get; init; }

    /// <summary>Documentos relacionados.</summary>
    public IReadOnlyList<DespatchAdviceRelatedDocumentInput> Documents { get; init; } = [];

    /// <summary>Bienes trasladados.</summary>
    public IReadOnlyList<DespatchAdviceItemData> Items { get; init; } = [];

    /// <summary>Peso bruto total de la carga.</summary>
    public decimal GrossWeight { get; init; }

    /// <summary>Unidad del peso bruto (KGM o TNE).</summary>
    public string WeightUnit { get; init; }

    /// <summary>Estado en SUNAT.</summary>
    public DespatchAdviceStatus Status { get; init; }

    /// <summary>Código de respuesta de SUNAT.</summary>
    public string SunatCode { get; init; }

    /// <summary>Mensaje de SUNAT.</summary>
    public string SunatMessage { get; init; }

    /// <summary>Cuándo se envió a SUNAT (UTC), o null si sigue en borrador.</summary>
    public DateTime? SubmissionDate { get; init; }

    /// <summary>Ya tiene XML firmado para descargar.</summary>
    public bool HasXml { get; init; }

    /// <summary>SUNAT ya entregó el CDR.</summary>
    public bool HasCdr { get; init; }

    /// <summary>Enlace de consulta de SUNAT (va en el QR de la representación impresa).</summary>
    public string QrLink { get; init; }
}