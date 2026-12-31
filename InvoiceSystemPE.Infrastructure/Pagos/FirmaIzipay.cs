using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace InvoiceSystemPE.Infrastructure.Pagos;

/// <summary>Comprueba la firma de un payload original de Izipay sin interpretar ni registrar sus datos.</summary>
public static class FirmaIzipay
{
    /// <summary>Compara HMAC-SHA256 del texto UTF-8 original con la firma recibida en Base64.</summary>
    /// <param name="payload">Texto original recibido en payloadHttp, sin volver a serializar.</param>
    /// <param name="firma">Firma del proveedor codificada en Base64.</param>
    /// <param name="claveHash">Clave hash del comercio, recuperada de configuración segura.</param>
    /// <returns>Verdadero solo si la firma tiene el formato y valor esperados.</returns>
    public static bool Verificar(string payload, string firma, string claveHash)
    {
        if (string.IsNullOrEmpty(payload) || string.IsNullOrEmpty(firma) || string.IsNullOrEmpty(claveHash) || firma.Length != 44)
        {
            return false;
        }

        Span<byte> recibida = stackalloc byte[32];
        if (!Convert.TryFromBase64String(firma, recibida, out var longitud) || longitud != recibida.Length)
        {
            return false;
        }

        var clave = Encoding.UTF8.GetBytes(claveHash);
        try
        {
            var esperada = HMACSHA256.HashData(clave, Encoding.UTF8.GetBytes(payload));

            return CryptographicOperations.FixedTimeEquals(esperada, recibida);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(clave);
        }
    }

    /// <summary>Comprueba que el resultado firmado corresponde exactamente a la operación esperada.</summary>
    /// <param name="payload">Texto original firmado por el proveedor.</param>
    /// <param name="firma">Firma Base64 del texto original.</param>
    /// <param name="claveHash">Clave hash del comercio.</param>
    /// <param name="transaccion">Identificador esperado de la transacción.</param>
    /// <param name="comercio">Código esperado del comercio.</param>
    /// <param name="orden">Número esperado de la orden.</param>
    /// <param name="moneda">Moneda esperada de la orden.</param>
    /// <param name="importe">Importe esperado de la orden.</param>
    /// <returns>Verdadero si los datos firmados coinciden y el código es 00; no confirma el pago.</returns>
#pragma warning disable S107
    public static bool CoincideConOperacion(string payload, string firma, string claveHash, string transaccion, string comercio, string orden, string moneda, decimal importe)
#pragma warning restore S107
    {
        if (string.IsNullOrWhiteSpace(transaccion) || string.IsNullOrWhiteSpace(comercio) || string.IsNullOrWhiteSpace(orden) || string.IsNullOrWhiteSpace(moneda) || importe <= 0 || !Verificar(payload, firma, claveHash))
        {
            return false;
        }

        try
        {
            using var documento = JsonDocument.Parse(payload);
            var raiz = documento.RootElement;
            if (TienePropiedadesDuplicadas(raiz))
            {
                return false;
            }

            if (raiz.GetProperty("code").GetString() != "00" || raiz.GetProperty("transactionId").GetString() != transaccion)
            {
                return false;
            }

            var respuesta = raiz.GetProperty("response");
            var ordenes = respuesta.GetProperty("order");
            if (respuesta.GetProperty("merchant").GetProperty("merchantCode").GetString() != comercio || ordenes.ValueKind != JsonValueKind.Array || ordenes.GetArrayLength() != 1)
            {
                return false;
            }

            var item = ordenes[0];
            return item.GetProperty("orderNumber").GetString() == orden && item.GetProperty("currency").GetString() == moneda
                && decimal.TryParse(item.GetProperty("amount").GetString(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var recibido) && recibido == importe;
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
        {
            return false;
        }
    }
    internal static bool TienePropiedadesDuplicadas(JsonElement elemento)
    {
        if (elemento.ValueKind == JsonValueKind.Object)
        {
            var nombres = new HashSet<string>(StringComparer.Ordinal);
            return elemento.EnumerateObject().Any(propiedad => !nombres.Add(propiedad.Name) || TienePropiedadesDuplicadas(propiedad.Value));
        }
        else if (elemento.ValueKind == JsonValueKind.Array)
        {
            return elemento.EnumerateArray().Any(TienePropiedadesDuplicadas);
        }

        return false;
    }
}