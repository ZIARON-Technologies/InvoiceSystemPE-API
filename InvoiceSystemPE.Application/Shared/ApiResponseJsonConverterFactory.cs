using System.Text.Json;
using System.Text.Json.Serialization;

namespace InvoiceSystemPE.Application.Shared;

/// <summary>Conserva un valor JSON nulo para cualquier respuesta fallida, incluso con tipos por valor.</summary>
public sealed class ApiResponseJsonConverterFactory : JsonConverterFactory
{
    /// <summary>
    /// Indica si el tipo es una respuesta de la API que este convertidor sabe serializar.
    /// </summary>
    /// <param name="typeToConvert">Tipo que se va a convertir.</param>
    /// <returns><c>true</c> si es una respuesta de la API.</returns>
    public override bool CanConvert(Type typeToConvert)
    {
        return typeToConvert.IsGenericType && typeToConvert.GetGenericTypeDefinition() == typeof(ApiResponse<>);
    }

    /// <summary>
    /// Crea el convertidor para el tipo de respuesta indicado.
    /// </summary>
    /// <param name="typeToConvert">Tipo que se va a convertir.</param>
    /// <param name="options">Opciones de serialización.</param>
    /// <returns>El convertidor.</returns>
    public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options)
    {
        var converterType = typeof(ApiResponseJsonConverter<>).MakeGenericType(typeToConvert.GetGenericArguments());
        return (JsonConverter)Activator.CreateInstance(converterType);
    }

    private sealed class ApiResponseJsonConverter<T> : JsonConverter<ApiResponse<T>>
    {
        public override ApiResponse<T> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            using var document = JsonDocument.ParseValue(ref reader);
            var root = document.RootElement;
            var status = root.GetProperty(Name(nameof(ApiResponse<>.Status), options)).GetBoolean();
            var valueElement = root.GetProperty(Name(nameof(ApiResponse<>.Value), options));
            var value = valueElement.ValueKind == JsonValueKind.Null ? default : valueElement.Deserialize<T>(options);
            var message = ReadString(root, nameof(ApiResponse<>.Message), options);
            var errorCode = ReadString(root, nameof(ApiResponse<>.ErrorCode), options);
            var messageCode = ReadString(root, nameof(ApiResponse<>.MessageCode), options);
            object metadata = root.TryGetProperty(Name(nameof(ApiResponse<>.Metadata), options), out var metadataElement) && metadataElement.ValueKind != JsonValueKind.Null
                ? metadataElement.Clone()
                : null;
            var messageCodes = root.TryGetProperty(Name(nameof(ApiResponse<>.MessageCodes), options), out var codesElement) && codesElement.ValueKind != JsonValueKind.Null
                ? codesElement.Deserialize<Dictionary<string, string[]>>(options)
                : null;
            return new ApiResponse<T>(status, value, message, errorCode, metadata, messageCode, messageCodes);
        }

        public override void Write(Utf8JsonWriter writer, ApiResponse<T> response, JsonSerializerOptions options)
        {
            writer.WriteStartObject();
            writer.WriteBoolean(Name(nameof(ApiResponse<>.Status), options), response.Status);
            writer.WritePropertyName(Name(nameof(ApiResponse<>.Value), options));
            if (response.Status)
            {
                JsonSerializer.Serialize(writer, response.Value, options);
            }
            else
            {
                writer.WriteNullValue();
            }

            writer.WriteString(Name(nameof(ApiResponse<>.Message), options), response.Message);
            writer.WriteString(Name(nameof(ApiResponse<>.ErrorCode), options), response.ErrorCode);
            writer.WritePropertyName(Name(nameof(ApiResponse<>.Metadata), options));
            JsonSerializer.Serialize(writer, response.Metadata, options);
            if (response.MessageCode is not null)
            {
                writer.WriteString(Name(nameof(ApiResponse<>.MessageCode), options), response.MessageCode);
            }

            if (response.MessageCodes is not null)
            {
                writer.WritePropertyName(Name(nameof(ApiResponse<>.MessageCodes), options));
                JsonSerializer.Serialize(writer, response.MessageCodes, options);
            }

            writer.WriteEndObject();
        }

        private static string Name(string name, JsonSerializerOptions options)
        {
            return options.PropertyNamingPolicy?.ConvertName(name) ?? name;
        }

        private static string ReadString(JsonElement element, string name, JsonSerializerOptions options)
        {
            return element.TryGetProperty(Name(name, options), out var value) && value.ValueKind == JsonValueKind.String
                ? value.GetString()
                : null;
        }
    }
}