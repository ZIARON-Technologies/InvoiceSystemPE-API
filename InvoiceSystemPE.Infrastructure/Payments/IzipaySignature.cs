using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace InvoiceSystemPE.Infrastructure.Payments;

/// <summary>Comprueba la firma de un payload original de Izipay sin interpretar ni registrar sus datos.</summary>
public static class IzipaySignature
{
    /// <summary>Compara HMAC-SHA256 del texto UTF-8 original con la firma recibida en Base64.</summary>
    /// <param name="payload">Texto original recibido en payloadHttp, sin volver a serializar.</param>
    /// <param name="signature">Firma del proveedor codificada en Base64.</param>
    /// <param name="hashKey">Clave hash del comercio, recuperada de configuración segura.</param>
    /// <returns>Verdadero solo si la firma tiene el formato y valor esperados.</returns>
    public static bool Verify(string payload, string signature, string hashKey)
    {
        if (string.IsNullOrEmpty(payload) || string.IsNullOrEmpty(signature) || string.IsNullOrEmpty(hashKey) || signature.Length != 44)
        {
            return false;
        }

        Span<byte> received = stackalloc byte[32];
        if (!Convert.TryFromBase64String(signature, received, out var length) || length != received.Length)
        {
            return false;
        }

        var password = Encoding.UTF8.GetBytes(hashKey);
        try
        {
            var expected = HMACSHA256.HashData(password, Encoding.UTF8.GetBytes(payload));

            return CryptographicOperations.FixedTimeEquals(expected, received);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(password);
        }
    }

    /// <summary>Comprueba que el resultado firmado corresponde exactamente a la operación esperada.</summary>
    /// <param name="payload">Texto original firmado por el proveedor.</param>
    /// <param name="signature">Firma Base64 del texto original.</param>
    /// <param name="hashKey">Clave hash del comercio.</param>
    /// <param name="transaction">Identificador esperado de la transacción.</param>
    /// <param name="merchant">Código esperado del comercio.</param>
    /// <param name="order">Número esperado de la orden.</param>
    /// <param name="currency">Moneda esperada de la orden.</param>
    /// <param name="amount">Importe esperado de la orden.</param>
    /// <returns>Verdadero si los datos firmados coinciden y el código es 00; no confirma el pago.</returns>
#pragma warning disable S107
    public static bool MatchesWithOperation(string payload, string signature, string hashKey, string transaction, string merchant, string order, string currency, decimal amount)
#pragma warning restore S107
    {
        if (string.IsNullOrWhiteSpace(transaction) || string.IsNullOrWhiteSpace(merchant) || string.IsNullOrWhiteSpace(order) || string.IsNullOrWhiteSpace(currency) || amount <= 0 || !Verify(payload, signature, hashKey))
        {
            return false;
        }

        try
        {
            using var document = JsonDocument.Parse(payload);
            var root = document.RootElement;
            if (HasDuplicateProperties(root))
            {
                return false;
            }

            if (root.GetProperty("code").GetString() != "00" || root.GetProperty("transactionId").GetString() != transaction)
            {
                return false;
            }

            var response = root.GetProperty("response");
            var orders = response.GetProperty("order");
            if (response.GetProperty("merchant").GetProperty("merchantCode").GetString() != merchant || orders.ValueKind != JsonValueKind.Array || orders.GetArrayLength() != 1)
            {
                return false;
            }

            var item = orders[0];
            return item.GetProperty("orderNumber").GetString() == order && item.GetProperty("currency").GetString() == currency
                && decimal.TryParse(item.GetProperty("amount").GetString(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var received) && received == amount;
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
        {
            return false;
        }
    }
    internal static bool HasDuplicateProperties(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            return element.EnumerateObject().Any(property => !names.Add(property.Name) || HasDuplicateProperties(property.Value));
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            return element.EnumerateArray().Any(HasDuplicateProperties);
        }

        return false;
    }
}