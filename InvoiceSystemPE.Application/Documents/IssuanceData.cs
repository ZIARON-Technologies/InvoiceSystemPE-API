using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Application.Documents;

/// <summary>
/// Lo que se necesita para emitir una factura, boleta o nota electrónica.
/// </summary>
/// <param name="DocumentType">01 factura, 03 boleta, 07 nota de crédito u 08 nota de débito.</param>
/// <param name="Series">Serie activa del tipo de documento (F001, B001…). El número lo asigna el sistema.</param>
/// <param name="Currency">PEN, USD o EUR. Por defecto PEN.</param>
/// <param name="Customer">Cliente. En una boleta de hasta S/ 700 puede omitirse ("Clientes varios").</param>
/// <param name="Items">Ítems del comprobante (al menos uno).</param>
/// <param name="PercentageGlobalDiscount">Descuento sobre el total, de 0 a 100.</param>
/// <param name="PaymentTerms">Contado (por defecto) o crédito. Solo aplica a la factura.</param>
/// <param name="Installments">Cuotas, si la factura es al crédito.</param>
/// <param name="DueDate">Fecha de vencimiento de la factura (opcional).</param>
/// <param name="Observations">Notas internas; no van al XML.</param>
/// <param name="IdempotencyKey">
/// Identificador único del pedido elegido por quien llama. Si llega dos veces (por ejemplo, un reintento por mala
/// conexión), se devuelve el comprobante ya creado en lugar de emitir otro.
/// </param>
/// <param name="SendNow">Si se envía a SUNAT en la misma petición (por defecto sí). Si no, lo envía el Worker.</param>
/// <param name="IssueDate">
/// Fecha de la venta (hora de Perú). Vacía: hoy. Puede ser anterior, hasta <see cref="IssuanceOptions.MaxDelayDays"/>
/// días (plazo de envío de SUNAT); nunca futura.
/// </param>
/// <param name="Note">Referencia, motivo y sustento; obligatorio para los tipos 07 y 08.</param>
/// <param name="OperationType">
/// Catálogo 51. Vacío: venta interna (0101). Factura: 0200/0201 exportación, 1001 sujeta a detracción, 2001 sujeta a
/// percepción. Las notas toman el del comprobante que modifican.
/// </param>
/// <param name="ExchangeRate">Soles por unidad de la moneda; obligatorio si la moneda no es PEN (hasta 3 decimales).</param>
/// <param name="Detraction">Datos de la detracción; obligatorio con la operación 1001.</param>
/// <param name="Perception">Régimen de percepción; obligatorio con la operación 2001 (solo al contado).</param>
/// <param name="IgvWithholding">Si el cliente, agente de retención, retiene el 3 % del IGV (factura de más de S/ 700).</param>
/// <param name="IsPrepayment">Si la factura documenta un anticipo recibido.</param>
/// <param name="Prepayments">Facturas de anticipo aceptadas del mismo cliente y moneda que se deducen en esta factura.</param>
public sealed record IssuanceData(
    string DocumentType,
    string Series,
    string Currency,
    DocumentCustomerData Customer,
    IReadOnlyList<DocumentItemData> Items,
    decimal PercentageGlobalDiscount,
    PaymentTerms? PaymentTerms,
    IReadOnlyList<InstallmentData> Installments,
    DateOnly? DueDate,
    string Observations,
    string IdempotencyKey,
    bool? SendNow,
    DateOnly? IssueDate = null,
    NoteData Note = null,
    string OperationType = null,
    decimal? ExchangeRate = null,
    DetractionData Detraction = null,
    PerceptionData Perception = null,
    bool IgvWithholding = false,
    bool IsPrepayment = false,
    IReadOnlyList<Guid> Prepayments = null);