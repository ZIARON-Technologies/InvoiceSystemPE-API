using System.Text.Json.Serialization;

namespace InvoiceSystemPE.Infrastructure.Pagos;

/// <summary>Datos de una orden de Culqi que se deben contrastar con la solicitud registrada.</summary>
public sealed record OrdenCulqi(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("amount")] long Centimos,
    [property: JsonPropertyName("currency_code")] string Moneda,
    [property: JsonPropertyName("order_number")] string Numero,
    [property: JsonPropertyName("state")] string Estado);