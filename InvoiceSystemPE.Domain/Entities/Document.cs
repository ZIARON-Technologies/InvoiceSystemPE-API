using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Comprobante electrónico: factura (01), boleta (03), nota de crédito (07) o nota de débito (08).
/// Los datos del cliente se copian aquí porque el comprobante es un documento legal que no debe
/// cambiar si luego se edita al cliente. Nunca se borra.
/// </summary>
public class Document : AuditableEntity, ICompanyOwned
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Guid PublicId { get; set; } = Guid.NewGuid();

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int CompanyId { get; set; }

    // Identificación
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string DocumentType { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Series { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int Number { get; set; }

    /// <summary>
    /// Fecha y hora de emisión en hora de Perú (la que va en el XML).
    /// </summary>
    public DateTime IssueDate { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DateOnly? DueDate { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Currency { get; set; } = "PEN";

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public decimal? ExchangeRate { get; set; }

    /// <summary>
    /// Catálogo 51: 0101 venta interna.
    /// </summary>
    public string OperationType { get; set; } = "0101";

    // Cliente (copia)
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int? CustomerId { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string CustomerDocumentType { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string CustomerDocumentNumber { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string CustomerName { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string CustomerAddress { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string CustomerEmail { get; set; }

    // Totales
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public decimal TaxableTotal { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public decimal ExemptTotal { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public decimal NontaxableTotal { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public decimal FreeTotal { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public decimal ExportTotal { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public decimal GlobalDiscount { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public decimal DiscountsTotal { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public decimal TotalIgv { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public decimal TotalIcbper { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public decimal TaxesTotal { get; set; }

    /// <summary>
    /// Porcentaje de IGV vigente al emitir.
    /// </summary>
    public decimal IgvPercentage { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public decimal Total { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string AmountInWords { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public PaymentTerms PaymentTerms { get; set; } = PaymentTerms.Cash;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Observations { get; set; }

    /// <summary>
    /// Total precio de venta (TaxInclusiveAmount): valor de venta más impuestos, antes de descontar los anticipos.
    /// </summary>
    public decimal SalePriceTotal { get; set; }

    /// <summary>
    /// La factura es por un anticipo: después se descuenta en la factura final.
    /// </summary>
    public bool IsPrepayment { get; set; }

    /// <summary>
    /// Total de los anticipos descontados (con impuestos).
    /// </summary>
    public decimal PrepaymentsTotal { get; set; }

    /// <summary>
    /// Valor de venta gravado de los anticipos descontados (cargo/descuento 04).
    /// </summary>
    public decimal TaxablePrepayments { get; set; }

    /// <summary>
    /// Valor de venta exonerado de los anticipos descontados (cargo/descuento 05).
    /// </summary>
    public decimal ExemptPrepayments { get; set; }

    /// <summary>
    /// Valor de venta inafecto de los anticipos descontados (cargo/descuento 06).
    /// </summary>
    public decimal NontaxablePrepayments { get; set; }

    /// <summary>
    /// Detracción: código del bien o servicio (catálogo 54).
    /// </summary>
    public string DetractionCode { get; set; }

    /// <summary>
    /// Detracción: porcentaje.
    /// </summary>
    public decimal? DetractionPercentage { get; set; }

    /// <summary>
    /// Detracción: monto a depositar, en soles y sin decimales.
    /// </summary>
    public decimal? DetractionAmount { get; set; }

    /// <summary>
    /// Detracción: cuenta del emisor en el Banco de la Nación.
    /// </summary>
    public string AccountDetraction { get; set; }

    /// <summary>
    /// Detracción: medio de pago (catálogo 59; 001 depósito en cuenta).
    /// </summary>
    public string DetractionPaymentMethod { get; set; }

    /// <summary>
    /// Percepción: régimen (catálogo 53: 51, 52 o 53).
    /// </summary>
    public string PerceptionCode { get; set; }

    /// <summary>
    /// Percepción: tasa como porcentaje (2, 1 o 0.5).
    /// </summary>
    public decimal? PerceptionPercentage { get; set; }

    /// <summary>
    /// Percepción: base imponible en soles (importe total).
    /// </summary>
    public decimal? PerceptionBase { get; set; }

    /// <summary>
    /// Percepción: monto percibido en soles.
    /// </summary>
    public decimal? PerceptionAmount { get; set; }

    /// <summary>
    /// Percepción: total a cobrar en soles (importe total más la percepción).
    /// </summary>
    public decimal? TotalPerception { get; set; }

    /// <summary>
    /// Retención del IGV: porcentaje (3).
    /// </summary>
    public decimal? WithholdingPercentage { get; set; }

    /// <summary>
    /// Retención del IGV: importe de la operación, en la moneda del comprobante.
    /// </summary>
    public decimal? WithholdingBase { get; set; }

    /// <summary>
    /// Retención del IGV: monto retenido, en la moneda del comprobante.
    /// </summary>
    public decimal? WithholdingAmount { get; set; }

    // Documento que modifica (solo notas de crédito y débito)
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public long? ModifiedDocumentId { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string ModifiedDocumentType { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string ModifiedDocumentSeries { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int? ModifiedDocumentNumber { get; set; }

    /// <summary>
    /// Catálogo 09 (crédito) o 10 (débito).
    /// </summary>
    public string ReasonCode { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string DescriptionReason { get; set; }

    // Envío a SUNAT
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DocumentStatus Status { get; set; } = DocumentStatus.Draft;

    /// <summary>
    /// Resumen de la firma digital (va en el PDF y en el QR).
    /// </summary>
    public string HashCode { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string XmlPath { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string CdrPath { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string PdfPath { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string SunatCode { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string SunatMessage { get; set; }

    /// <summary>
    /// JSON con las observaciones del CDR.
    /// </summary>
    public string SunatObservations { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DateTime? SubmissionDate { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DateTime? ResponseDate { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int SubmissionAttempts { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DateTime? NextAttemptAt { get; set; }

    // Origen
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DocumentSource Source { get; set; } = DocumentSource.Panel;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int? ApiKeyId { get; set; }

    /// <summary>
    /// Evita duplicados si la API recibe dos veces el mismo pedido.
    /// </summary>
    public string IdempotencyKey { get; set; }

    /// <summary>Huella de la solicitud asociada a la clave de idempotencia.</summary>
    public string IdempotencyFingerprint { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public byte[] RowVersion { get; set; } = [];

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Company Company { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Customer Customer { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Document ModifiedDocument { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public ApiKey ApiKey { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public ICollection<DocumentLine> Items { get; set; } = [];

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public ICollection<DocumentInstallment> Installments { get; set; } = [];

    /// <summary>
    /// Anticipos descontados en esta factura.
    /// </summary>
    public ICollection<DocumentPrepayment> Prepayments { get; set; } = [];
}