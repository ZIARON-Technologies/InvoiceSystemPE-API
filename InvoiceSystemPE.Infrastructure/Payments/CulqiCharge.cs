using System.Text.Json.Serialization;

namespace InvoiceSystemPE.Infrastructure.Payments;

/// <summary>Campos mínimos de un cargo de Culqi; no contiene datos de la tarjeta.</summary>
public sealed record CulqiCharge(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("amount")] long? Cents,
    [property: JsonPropertyName("current_amount")] long? CurrentCents,
    [property: JsonPropertyName("currency_code")] string Currency,
    [property: JsonPropertyName("capture")] bool? Captured,
    [property: JsonPropertyName("paid")] bool? Paid,
    [property: JsonPropertyName("dispute")] bool? InDispute,
    [property: JsonPropertyName("amount_refunded")] long? ReturnedCents,
    [property: JsonPropertyName("metadata")] CulqiChargeMetadata Metadata);