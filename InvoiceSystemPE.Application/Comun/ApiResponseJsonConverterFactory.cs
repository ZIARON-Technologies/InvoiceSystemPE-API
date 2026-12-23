using System.Text.Json;
using System.Text.Json.Serialization;

namespace InvoiceSystemPE.Application.Comun;

/// <summary>Conserva un valor JSON nulo para cualquier respuesta fallida, incluso con tipos por valor.</summary>
public sealed class ApiResponseJsonConverterFactory : JsonConverterFactory
{
    /// <inheritdoc />
    public override bool CanConvert(Type typeToConvert)
    {
        return typeToConvert.IsGenericType && typeToConvert.GetGenericTypeDefinition() == typeof(ApiResponse<>);
    }

    /// <inheritdoc />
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
            var status = root.GetProperty(Name(nameof(ApiResponse<T>.Status), options)).GetBoolean();
            var valueElement = root.GetProperty(Name(nameof(ApiResponse<T>.Value), options));
            var value = valueElement.ValueKind == JsonValueKind.Null ? default : valueElement.Deserialize<T>(options);
            var message = ReadString(root, nameof(ApiResponse<T>.Message), options);
            var errorCode = ReadString(root, nameof(ApiResponse<T>.ErrorCode), options);
            var messageCode = ReadString(root, nameof(ApiResponse<T>.MessageCode), options);
            object metadata = root.TryGetProperty(Name(nameof(ApiResponse<T>.Metadata), options), out var metadataElement) && metadataElement.ValueKind != JsonValueKind.Null
                ? metadataElement.Clone()
                : null;
            var messageCodes = root.TryGetProperty(Name(nameof(ApiResponse<T>.MessageCodes), options), out var codesElement) && codesElement.ValueKind != JsonValueKind.Null
                ? codesElement.Deserialize<Dictionary<string, string[]>>(options)
                : null;
            return new ApiResponse<T>(status, value, message, errorCode, metadata, messageCode, messageCodes);
        }

        public override void Write(Utf8JsonWriter writer, ApiResponse<T> response, JsonSerializerOptions options)
        {
            writer.WriteStartObject();
            writer.WriteBoolean(Name(nameof(ApiResponse<T>.Status), options), response.Status);
            writer.WritePropertyName(Name(nameof(ApiResponse<T>.Value), options));
            if (response.Status)
            {
                JsonSerializer.Serialize(writer, response.Value, options);
            }
            else
            {
                writer.WriteNullValue();
            }

            writer.WriteString(Name(nameof(ApiResponse<T>.Message), options), response.Message);
            writer.WriteString(Name(nameof(ApiResponse<T>.ErrorCode), options), response.ErrorCode);
            writer.WritePropertyName(Name(nameof(ApiResponse<T>.Metadata), options));
            JsonSerializer.Serialize(writer, response.Metadata, options);
            if (response.MessageCode is not null)
            {
                writer.WriteString(Name(nameof(ApiResponse<T>.MessageCode), options), response.MessageCode);
            }

            if (response.MessageCodes is not null)
            {
                writer.WritePropertyName(Name(nameof(ApiResponse<T>.MessageCodes), options));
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