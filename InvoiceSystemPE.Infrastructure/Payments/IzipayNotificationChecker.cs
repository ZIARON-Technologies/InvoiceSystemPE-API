using InvoiceSystemPE.Domain.Interfaces;
using Microsoft.Extensions.Options;
using System.Globalization;
using System.Text.Json;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Infrastructure.Payments;

/// <summary>
/// Verifica las notificaciones de Izipay con <see cref="IzipaySignature"/> y lee del <c>payloadHttp</c> firmado (no del resto
/// del cuerpo) el código, la transacción, el comercio y la única orden. Rechaza propiedades duplicadas, otro comercio o más
/// de una orden. No conserva la tarjeta enmascarada ni los datos del comprador.
/// </summary>
/// <param name="options">Configuración de Izipay.</param>
public sealed class IzipayNotificationChecker(IOptions<IzipaySessionOptions> options) : IIzipayNotificationChecker
{
    /// <summary>Largo mínimo exigido a la clave hash.</summary>
    private const int MinSigningKeyLength = 16;

    /// <summary>Indica si la pasarela de pruebas tiene la configuración necesaria para iniciar un checkout.</summary>
    public bool Available()
    {
        var o = options.Value;
        return o.Enabled && o.EnabledNotifications && o.MaxNotificationBytes > 0 && !string.IsNullOrWhiteSpace(o.MerchantCode) && o.HashKey is { Length: >= MinSigningKeyLength };
    }

    /// <summary>Verifica la firma (HMAC-SHA256 en Base64 del <c>payloadHttp</c> original con la clave hash) y el comercio.</summary>
    /// <param name="payloadHttp">Texto original firmado por Izipay.</param>
    /// <param name="signature">Firma recibida.</param>
    /// <returns>Los datos si la firma es válida y el comercio es el configurado; null en otro caso.</returns>
    public IzipayNotification Verify(string payloadHttp, string signature)
    {
        var o = options.Value;
        if (!Available() || !IzipaySignature.Verify(payloadHttp, signature, o.HashKey))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(payloadHttp);
            var root = document.RootElement;
            if (IzipaySignature.HasDuplicateProperties(root))
            {
                return null;
            }

            var response = root.GetProperty("response");
            var orders = response.GetProperty("order");
            if (response.GetProperty("merchant").GetProperty("merchantCode").GetString() != o.MerchantCode || orders.ValueKind != JsonValueKind.Array || orders.GetArrayLength() != 1)
            {
                return null;
            }

            var order = orders[0];
            if (!decimal.TryParse(order.GetProperty("amount").GetString(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var amount))
            {
                return null;
            }

            return new IzipayNotification(root.GetProperty("code").GetString(), root.GetProperty("transactionId").GetString(), order.GetProperty("orderNumber").GetString(), order.GetProperty("currency").GetString(), amount);
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
        {
            return null;
        }
    }
}