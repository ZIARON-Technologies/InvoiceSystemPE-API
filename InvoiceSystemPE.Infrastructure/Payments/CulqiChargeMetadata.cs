using System.Text.Json.Serialization;

namespace InvoiceSystemPE.Infrastructure.Payments;

/// <summary>Identificador comercial que se contrasta al consultar el cargo.</summary>
public sealed record CulqiChargeMetadata([property: JsonPropertyName("order_id")] string OrderId);