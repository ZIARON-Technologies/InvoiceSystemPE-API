using System.Text.Json.Serialization;

namespace InvoiceSystemPE.Infrastructure.Payments;

/// <summary>Orden de prueba para el checkout externo; nunca contiene datos de tarjeta.</summary>
public sealed record CulqiOrderData(
    [property: JsonPropertyName("amount")] long Cents,
    [property: JsonPropertyName("currency_code")] string Currency,
    [property: JsonPropertyName("description")] string Description,
    [property: JsonPropertyName("order_number")] string Number,
    [property: JsonPropertyName("client_details")] CulqiPayer Payer,
    [property: JsonPropertyName("expiration_date")] long ExpiresUnix,
    [property: JsonPropertyName("confirm")] bool Confirm);