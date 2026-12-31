using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Interfaces;
using Microsoft.Extensions.Options;
using System.Net.Http.Headers;
using System.Text.Json;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Infrastructure.Payments;

/// <summary>Adaptador de clientes y tarjetas Culqi limitado a pruebas y deshabilitado por defecto.</summary>
public sealed class CulqiCardClient(HttpClient http, IOptions<CulqiOptions> options) : ICardGateway
{
    /// <summary>Indica si la pasarela de pruebas tiene la configuración necesaria para iniciar un checkout.</summary>
    public bool Available()
    {
        var o = options.Value;
        return o.EnableTestCards && o.PrivateKey?.StartsWith("sk_test_", StringComparison.Ordinal) == true && o.WaitSeconds > 0
            && Uri.TryCreate(o.UrlBase, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps && string.IsNullOrEmpty(uri.UserInfo) && string.IsNullOrEmpty(uri.Query) && string.IsNullOrEmpty(uri.Fragment)
            && ValidPath(o.CustomerPath) && ValidPath(o.CardPath);
    }

    /// <summary>Crea un cliente en la pasarela; una respuesta ambigua requiere conciliación.</summary>
    public async Task<string> CreateCustomerAsync(GatewayCustomerData data, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (new[] { data.Names, data.Surnames, data.Email, data.Address, data.City, data.CountryCode, data.Phone }.Any(x => string.IsNullOrWhiteSpace(x) || x.Length > 200))
        {
            throw new ArgumentException(AppResponseMessages.TechnicalErrors.Message094, nameof(data));
        }

        using var response = await SendAsync(options.Value.CustomerPath, new { first_name = data.Names, last_name = data.Surnames, email = data.Email, address = data.Address, address_city = data.City, country_code = data.CountryCode, phone_number = data.Phone }, cancellationToken);
        var id = Field(response.RootElement, "id");
        return IdValid(id, "cus_test_") ? id : throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message095);
    }

    /// <summary>Asocia un token efímero a un cliente; no acepta datos completos de tarjeta.</summary>
    public async Task<GatewayCard> CreateCardAsync(string customerId, string temporaryToken, CancellationToken cancellationToken = default)
    {
        if (!IdValid(customerId, "cus_test_") || !IdValid(temporaryToken, "tkn_test_"))
        {
            throw new ArgumentException(AppResponseMessages.TechnicalErrors.Message096);
        }

        using var response = await SendAsync(options.Value.CardPath, new { customer_id = customerId, token_id = temporaryToken }, cancellationToken);
        var root = response.RootElement;
        var id = Field(root, "id");
        var customer = Field(root, "customer_id");
        var token = CardData(root);
        var lastItems = Field(token, "last_four");
        var brand = token.ValueKind == JsonValueKind.Object && token.TryGetProperty("iin", out var iin) ? Field(iin, "card_brand") : null;
        if (!IdValid(id, "crd_test_") || customer != customerId || lastItems?.Length != 4 || !lastItems.All(char.IsAsciiDigit) || string.IsNullOrWhiteSpace(brand) || brand.Length > 40)
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message097);
        }

        return new GatewayCard(id, customerId, brand, lastItems);
    }

    /// <summary>Consulta una tarjeta de prueba para comprobar su titularidad y estado en la pasarela.</summary>
    public async Task<GatewayCard> QueryCardAsync(string cardId, CancellationToken cancellationToken = default)
    {
        if (!IdValid(cardId, "crd_test_"))
        {
            throw new ArgumentException(AppResponseMessages.TechnicalErrors.Message098, nameof(cardId));
        }

        if (!Available())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message099);
        }

        using var response = await SendAsync($"{options.Value.CardPath.TrimEnd('/')}/{cardId}", null, cancellationToken, HttpMethod.Get);
        var root = response.RootElement;
        var id = Field(root, "id");
        var customer = Field(root, "customer_id");
        var token = CardData(root);
        var lastItems = Field(token, "last_four");
        var brand = token.ValueKind == JsonValueKind.Object && token.TryGetProperty("iin", out var iin) ? Field(iin, "card_brand") : null;
        if (id != cardId || !IdValid(customer, "cus_test_") || !root.TryGetProperty("active", out var active) || active.ValueKind is not (JsonValueKind.True or JsonValueKind.False)
            || lastItems?.Length != 4 || !lastItems.All(char.IsAsciiDigit) || string.IsNullOrWhiteSpace(brand) || brand.Length > 40)
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message100);
        }

        return new GatewayCard(id, customer, brand, lastItems, active.GetBoolean());
    }

    /// <summary>Solicita al proveedor eliminar una tarjeta de prueba; un fallo puede ser ambiguo.</summary>
    public async Task DeleteCardAsync(string cardId, CancellationToken cancellationToken = default)
    {
        if (!IdValid(cardId, "crd_test_"))
        {
            throw new ArgumentException(AppResponseMessages.TechnicalErrors.Message098, nameof(cardId));
        }

        if (!Available())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message099);
        }

        var baseUri = new Uri(options.Value.UrlBase);
        // Las rutas HTTP usan '/', independientemente del separador del sistema de archivos.
#pragma warning disable S1075
        var uri = new Uri(baseUri, $"{options.Value.CardPath.TrimEnd('/')}/{cardId}");
#pragma warning restore S1075
        if (uri.Scheme != baseUri.Scheme || uri.Host != baseUri.Host || uri.Port != baseUri.Port)
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message101);
        }

        using var request = new HttpRequestMessage(HttpMethod.Delete, uri);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.Value.PrivateKey);
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(TimeSpan.FromSeconds(options.Value.WaitSeconds));
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, limit.Token);
        if (response.StatusCode != System.Net.HttpStatusCode.OK)
        {
            throw new HttpRequestException(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.TechnicalTemplates.Message011, (object)((int)response.StatusCode)), null, response.StatusCode);
        }
    }

    private async Task<JsonDocument> SendAsync(string path, object data, CancellationToken cancellationToken, HttpMethod method = null)
    {
        if (!Available())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message099);
        }

        var baseUri = new Uri(options.Value.UrlBase);
        var uri = new Uri(baseUri, path);
        if (uri.Scheme != baseUri.Scheme || uri.Host != baseUri.Host || uri.Port != baseUri.Port)
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message101);
        }

        using var request = new HttpRequestMessage(method ?? HttpMethod.Post, uri);
        if (data is not null)
        {
            request.Content = JsonContent.Create(data);
        }
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.Value.PrivateKey);
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(TimeSpan.FromSeconds(options.Value.WaitSeconds));
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, limit.Token);
        var expected = method == HttpMethod.Get ? System.Net.HttpStatusCode.OK : System.Net.HttpStatusCode.Created;
        if (response.StatusCode != expected)
        {
            throw new HttpRequestException(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.TechnicalTemplates.Message011, (object)((int)response.StatusCode)), null, response.StatusCode);
        }

        await using var stream = await response.Content.ReadAsStreamAsync(limit.Token);
        using var buffer = new MemoryStream();
        var block = new byte[4096];
        int readItems;
        while ((readItems = await stream.ReadAsync(block, limit.Token)) > 0)
        {
            if (buffer.Length + readItems > 65536)
            {
                throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message102);
            }

            await buffer.WriteAsync(block.AsMemory(0, readItems), limit.Token);
        }

        try
        {
            return JsonDocument.Parse(buffer.ToArray());
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message103, ex);
        }
    }

    private static bool ValidPath(string path)
    {
        return !string.IsNullOrWhiteSpace(path) && !Uri.TryCreate(path, UriKind.Absolute, out _) && !path.Contains('\\') && !path.Contains('?') && !path.Contains('#');
    }

    private static bool IdValid(string id, string prefix)
    {
        return id?.StartsWith(prefix, StringComparison.Ordinal) == true && id.Length > prefix.Length && id.Length <= 100 && id.All(c => char.IsAsciiLetterOrDigit(c) || c == '_');
    }

    private static string Field(JsonElement item, string name)
    {
        return item.ValueKind == JsonValueKind.Object && item.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
    }

    private static JsonElement CardData(JsonElement root)
    {
        if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("source", out var source) && source.ValueKind == JsonValueKind.Object)
        {
            return source;
        }

        if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("token", out var token) && token.ValueKind == JsonValueKind.Object)
        {
            return token;
        }

        return default;
    }
}