using System.Text.Json.Serialization;

namespace InvoiceSystemPE.Infrastructure.Pagos;

/// <summary>Campos mínimos de un cargo de Culqi; no contiene datos de la tarjeta.</summary>
public sealed record CargoCulqi(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("amount")] long? Centimos,
    [property: JsonPropertyName("current_amount")] long? CentimosActuales,
    [property: JsonPropertyName("currency_code")] string Moneda,
    [property: JsonPropertyName("capture")] bool? Capturado,
    [property: JsonPropertyName("paid")] bool? Pagado,
    [property: JsonPropertyName("dispute")] bool? EnDisputa,
    [property: JsonPropertyName("amount_refunded")] long? CentimosDevueltos,
    [property: JsonPropertyName("metadata")] MetadataCargoCulqi Metadata);

/// <summary>Identificador comercial que se contrasta al consultar el cargo.</summary>
public sealed record MetadataCargoCulqi([property: JsonPropertyName("order_id")] string OrdenId);