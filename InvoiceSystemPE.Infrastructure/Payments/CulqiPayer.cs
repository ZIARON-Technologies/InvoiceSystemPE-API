using System.Text.Json.Serialization;

namespace InvoiceSystemPE.Infrastructure.Payments;

/// <summary>Identificación del pagador que Culqi solicita al crear una orden.</summary>
public sealed record CulqiPayer(
    [property: JsonPropertyName("first_name")] string Names,
    [property: JsonPropertyName("last_name")] string Surnames,
    [property: JsonPropertyName("email")] string Email,
    [property: JsonPropertyName("phone_number")] string Phone);