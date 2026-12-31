using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Application.Documents;

/// <summary>
/// Detalle completo de un comprobante, con su estado en SUNAT.
/// </summary>
/// <param name="PublicId">Identificador para la API.</param>
/// <param name="DocumentType">Catálogo 01: 01 factura, 03 boleta.</param>
/// <param name="Series">Serie.</param>
/// <param name="Number">Número correlativo.</param>
/// <param name="SeriesNumber">Para mostrar, con el número a 8 dígitos: "F001-00000025".</param>
/// <param name="IssueDate">Fecha y hora de emisión (hora de Perú).</param>
/// <param name="DueDate">Fecha de vencimiento (solo factura, opcional).</param>
/// <param name="Currency">PEN, USD o EUR.</param>
/// <param name="OperationType">Catálogo 51: 0101 venta interna.</param>
/// <param name="CustomerDocumentType">Catálogo 06: 6 RUC, 1 DNI, 0 sin documento…</param>
/// <param name="CustomerDocumentNumber">Número de documento del cliente ("-" si no se identificó).</param>
/// <param name="CustomerName">Nombre o razón social del cliente.</param>
/// <param name="CustomerAddress">Dirección del cliente.</param>
/// <param name="CustomerEmail">Correo del cliente.</param>
/// <param name="PaymentTerms">Contado o crédito.</param>
/// <param name="TaxableTotal">Base de las operaciones gravadas.</param>
/// <param name="ExemptTotal">Total de las operaciones exoneradas.</param>
/// <param name="NontaxableTotal">Total de las operaciones inafectas.</param>
/// <param name="FreeTotal">Valor referencial de las operaciones gratuitas (no se cobra).</param>
/// <param name="GlobalDiscount">Descuento global, sin IGV.</param>
/// <param name="DiscountsTotal">Descuentos de ítem y global.</param>
/// <param name="IgvPercentage">Tasa del IGV aplicada.</param>
/// <param name="TotalIgv">IGV total.</param>
/// <param name="TotalIcbper">Impuesto a las bolsas plásticas.</param>
/// <param name="TaxesTotal">IGV + ICBPER.</param>
/// <param name="Total">Importe total a pagar.</param>
/// <param name="AmountInWords">Importe total en letras.</param>
/// <param name="Observations">Notas internas.</param>
/// <param name="Status">Estado en SUNAT.</param>
/// <param name="Hash">Código hash de la firma (va en la representación impresa).</param>
/// <param name="SunatCode">Código de la última respuesta de SUNAT ("0" aceptado).</param>
/// <param name="SunatMessage">Mensaje para el usuario, en lenguaje claro.</param>
/// <param name="SunatObservations">Observaciones del CDR.</param>
/// <param name="SubmissionAttempts">Veces que se intentó enviar.</param>
/// <param name="SubmissionDate">Último envío (UTC).</param>
/// <param name="ResponseDate">Respuesta de SUNAT (UTC).</param>
/// <param name="NextAttemptAt">Cuándo se reintentará solo (UTC); <c>null</c> si no se reintentará.</param>
/// <param name="HasXml">Si se puede descargar el XML firmado.</param>
/// <param name="HasCdr">Si se puede descargar la constancia de SUNAT.</param>
/// <param name="Items">Ítems, en orden.</param>
/// <param name="Installments">Cuotas (factura al crédito).</param>
public sealed record DocumentDetail(
    Guid PublicId,
    string DocumentType,
    string Series,
    int Number,
    string SeriesNumber,
    DateTime IssueDate,
    DateOnly? DueDate,
    string Currency,
    string OperationType,
    string CustomerDocumentType,
    string CustomerDocumentNumber,
    string CustomerName,
    string CustomerAddress,
    string CustomerEmail,
    PaymentTerms PaymentTerms,
    decimal TaxableTotal,
    decimal ExemptTotal,
    decimal NontaxableTotal,
    decimal FreeTotal,
    decimal GlobalDiscount,
    decimal DiscountsTotal,
    decimal IgvPercentage,
    decimal TotalIgv,
    decimal TotalIcbper,
    decimal TaxesTotal,
    decimal Total,
    string AmountInWords,
    string Observations,
    DocumentStatus Status,
    string Hash,
    string SunatCode,
    string SunatMessage,
    IReadOnlyList<ObservationDetail> SunatObservations,
    int SubmissionAttempts,
    DateTime? SubmissionDate,
    DateTime? ResponseDate,
    DateTime? NextAttemptAt,
    bool HasXml,
    bool HasCdr,
    IReadOnlyList<ItemDetail> Items,
    IReadOnlyList<InstallmentDetail> Installments)
{
    /// <summary>
    /// Tipo de cambio (moneda distinta de soles).
    /// </summary>
    public decimal? ExchangeRate { get; init; }

    /// <summary>Anulación solicitada, notas que lo modifican y, en una nota, el comprobante que modifica.</summary>
    public DocumentState State { get; init; }

    /// <summary>Acciones permitidas (baja y notas) y, si no, por qué.</summary>
    public DocumentActions Actions { get; init; }

    /// <summary>
    /// Total valor de venta de exportación.
    /// </summary>
    public decimal ExportTotal { get; init; }

    /// <summary>
    /// La factura es por un anticipo.
    /// </summary>
    public bool IsPrepayment { get; init; }

    /// <summary>
    /// Total precio de venta antes de descontar los anticipos.
    /// </summary>
    public decimal SalePriceTotal { get; init; }

    /// <summary>
    /// Total de anticipos descontados.
    /// </summary>
    public decimal PrepaymentsTotal { get; init; }

    /// <summary>
    /// Anticipos descontados.
    /// </summary>
    public IReadOnlyList<PrepaymentDetail> Prepayments { get; init; } = [];

    /// <summary>
    /// Detracción (tipo de operación 1001).
    /// </summary>
    public DetractionDetail Detraction { get; init; }

    /// <summary>
    /// Percepción (tipo de operación 2001).
    /// </summary>
    public PerceptionDetail Perception { get; init; }

    /// <summary>
    /// Retención del IGV.
    /// </summary>
    public WithholdingDetail Withholding { get; init; }

    /// <summary>
    /// Monto neto pendiente de pago (importe total menos detracción y retención).
    /// </summary>
    public decimal PendingNet { get; init; }
}