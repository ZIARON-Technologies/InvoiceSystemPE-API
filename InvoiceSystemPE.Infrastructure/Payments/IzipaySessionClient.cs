using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Interfaces;
using Microsoft.Extensions.Options;
using System.Globalization;
using System.Text.Json;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Infrastructure.Payments;

/// <summary>Solicita una sesión Izipay; no registra ni confirma pagos.</summary>
public sealed class IzipaySessionClient(HttpClient http, IOptions<IzipaySessionOptions> options) : IIzipaySessionGateway
{
    /// <summary>Datos públicos para inicializar el formulario de pago.</summary>
    /// <returns>Los datos configurados.</returns>
    public IzipayPublicData PublicData()
    {
        var settings = options.Value;
        var url = Uri.TryCreate(settings.NotificationUrl, UriKind.Absolute, out var notification) && notification.Scheme == Uri.UriSchemeHttps && string.IsNullOrEmpty(notification.Query) ? notification.ToString() : null;
        return new IzipayPublicData(settings.MerchantCode, string.IsNullOrWhiteSpace(settings.RsaPublicKey) ? null : settings.RsaPublicKey.Trim(), url);
    }

    /// <summary>Indica si la pasarela de pruebas tiene la configuración necesaria para iniciar un checkout.</summary>
    public bool Available()
    {
        var settings = options.Value;
        return settings.Enabled && Uri.TryCreate(settings.SessionUrl, UriKind.Absolute, out var url) && url.Scheme == Uri.UriSchemeHttps
            && string.IsNullOrEmpty(url.UserInfo) && string.IsNullOrEmpty(url.Query) && string.IsNullOrEmpty(url.Fragment)
            && settings.WaitSeconds > 0 && settings.MaxResponseBytes > 0 && !string.IsNullOrWhiteSpace(settings.MerchantCode)
            && settings.MerchantCode.Length <= 15 && !string.IsNullOrWhiteSpace(settings.ApiKey) && settings.ApiKey.Length is >= 16 and <= 400;
    }

    /// <summary>Solicita un token de sesión de un solo uso asociado a una operación.</summary>
    /// <param name="transaction">Identificador único de transacción.</param>
    /// <param name="order">Número de orden aceptado por el proveedor.</param>
    /// <param name="amount">Importe esperado con dos decimales como máximo.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Token de sesión; no acredita un pago.</returns>
    public async Task<string> GenerateAsync(string transaction, string order, decimal amount, CancellationToken cancellationToken = default)
    {
        var settings = options.Value;
        if (!settings.Enabled || !Uri.TryCreate(settings.SessionUrl, UriKind.Absolute, out var url) || url.Scheme != Uri.UriSchemeHttps || !string.IsNullOrEmpty(url.UserInfo) || !string.IsNullOrEmpty(url.Fragment) || !string.IsNullOrEmpty(url.Query)
            || settings.WaitSeconds <= 0 || settings.MaxResponseBytes <= 0
            || string.IsNullOrWhiteSpace(settings.MerchantCode) || settings.MerchantCode.Length > 15 || string.IsNullOrWhiteSpace(settings.ApiKey) || settings.ApiKey.Length is < 16 or > 400)
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message089);
        }

        if (!ValidIdentifier(transaction, 5, 40) || !ValidIdentifier(order, 5, 15) || amount <= 0 || decimal.Round(amount, 2) != amount)
        {
            throw new ArgumentException(AppResponseMessages.TechnicalErrors.Message090);
        }

        var amountText = amount.ToString("F2", CultureInfo.InvariantCulture);
        if (amountText.Length > 13)
        {
            throw new ArgumentException(AppResponseMessages.TechnicalErrors.Message091);
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Headers.Add("transactionId", transaction);
        request.Content = JsonContent.Create(new { requestSource = "ECOMMERCE", merchantCode = settings.MerchantCode, orderNumber = order, publicKey = settings.ApiKey, amount = amountText });
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(TimeSpan.FromSeconds(settings.WaitSeconds));
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, limit.Token);
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(AppResponseMessages.TechnicalErrors.Message092, null, response.StatusCode);
        }

        try
        {
            await response.Content.LoadIntoBufferAsync(settings.MaxResponseBytes, limit.Token);
            using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(limit.Token), cancellationToken: limit.Token);
            var root = document.RootElement;
            if (IzipaySignature.HasDuplicateProperties(root))
            {
                throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message093);
            }

            var token = root.GetProperty("response").GetProperty("token").GetString();
            if (root.GetProperty("code").GetString() != "00" || string.IsNullOrWhiteSpace(token) || token.Length is < 255 or > 4096)
            {
                throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message093);
            }

            return token;
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or FormatException)
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message093, ex);
        }
    }

    private static bool ValidIdentifier(string value, int min, int max)
    {
        return value is not null && value.Length >= min && value.Length <= max && value.All(char.IsAsciiLetterOrDigit);
    }
}