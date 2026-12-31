using System.Text.Json.Serialization;

namespace InvoiceSystemPE.Infrastructure.Payments;

/// <summary>Datos de una orden de Culqi que se deben contrastar con la solicitud registrada.</summary>
public sealed record CulqiOrder(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("amount")] long Cents,
    [property: JsonPropertyName("currency_code")] string Currency,
    [property: JsonPropertyName("order_number")] string Number,
    [property: JsonPropertyName("state")] string Status);