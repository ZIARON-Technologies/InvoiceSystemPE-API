using System.Text.Json.Serialization;

namespace InvoiceSystemPE.Infrastructure.Pagos;

/// <summary>Identificación del pagador que Culqi solicita al crear una orden.</summary>
public sealed record PagadorCulqi(
    [property: JsonPropertyName("first_name")] string Nombres,
    [property: JsonPropertyName("last_name")] string Apellidos,
    [property: JsonPropertyName("email")] string Correo,
    [property: JsonPropertyName("phone_number")] string Telefono);

/// <summary>Orden de prueba para el checkout externo; nunca contiene datos de tarjeta.</summary>
public sealed record DatosOrdenCulqi(
    [property: JsonPropertyName("amount")] long Centimos,
    [property: JsonPropertyName("currency_code")] string Moneda,
    [property: JsonPropertyName("description")] string Descripcion,
    [property: JsonPropertyName("order_number")] string Numero,
    [property: JsonPropertyName("client_details")] PagadorCulqi Pagador,
    [property: JsonPropertyName("expiration_date")] long ExpiraUnix,
    [property: JsonPropertyName("confirm")] bool Confirmar);