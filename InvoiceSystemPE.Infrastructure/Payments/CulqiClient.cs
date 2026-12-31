using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Interfaces;
using Microsoft.Extensions.Options;
using System.Net.Http.Headers;
using System.Text.Json;
using InvoiceSystemPE.Domain.Models;
using InvoiceSystemPE.Domain.Exceptions;

namespace InvoiceSystemPE.Infrastructure.Payments;

/// <summary>Cliente del API de órdenes de Culqi, restringido a credenciales de prueba.</summary>
public sealed class CulqiClient(HttpClient http, IOptions<CulqiOptions> options) : IOrderGateway, IEventGateway, IChargeGateway, IRecurringChargeGateway
{
    /// <summary>Indica si la pasarela de pruebas tiene la configuración necesaria para iniciar un checkout.</summary>
    public bool Available()
    {
        // El checkout permanece cerrado hasta completar y validar la conciliación y activación del plan.
        if (!options.Value.Enabled)
        {
            return false;
        }

        try
        {
            using var request = CreateRequest(HttpMethod.Get, null);

            return options.Value.PublicKey?.StartsWith("pk_test_", StringComparison.Ordinal) == true && options.Value.OrderDescription?.Trim().Length is >= 5 and <= 80;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }

    /// <summary>Clave pública de pruebas que necesita el checkout, sin exponer credenciales privadas.</summary>
    public string PublicKey()
    {
        return Available() ? options.Value.PublicKey : null;
    }

    /// <summary>Crea una orden externa aún no pagada.</summary>
    public async Task<GatewayOrder> CreateAsync(GatewayOrderRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.Amount <= 0 || decimal.Round(request.Amount, 2) != request.Amount)
        {
            throw new ArgumentException(AppResponseMessages.TechnicalErrors.Message064, nameof(request));
        }

        var cents = checked((long)(request.Amount * 100));
        var number = request.OrderId.ToString("N");
        var description = options.Value.OrderDescription?.Trim();
        if (description?.Length is not (>= 5 and <= 80))
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message065);
        }

        var data = new CulqiOrderData(cents, "PEN", description, number, new CulqiPayer(request.Names, request.Surnames, request.Email, request.Phone), new DateTimeOffset(DateTime.SpecifyKind(request.ExpiresAt, DateTimeKind.Utc)).ToUnixTimeSeconds(), true);
        var order = await CreateOrderAsync(data, cancellationToken);

        return new GatewayOrder(order.Id, order.Cents, order.Currency, order.Number, order.Status);
    }

    /// <summary>Crea una orden en Culqi. Ante un fallo ambiguo, el llamador debe conciliar antes de reintentar.</summary>
    /// <param name="data">Datos del pedido sin información de tarjeta.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Orden preparada para pago, todavía no pagada.</returns>
    public async Task<CulqiOrder> CreateOrderAsync(CulqiOrderData data, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (data.Cents <= 0 || string.IsNullOrWhiteSpace(data.Currency) || string.IsNullOrWhiteSpace(data.Number) || data.Number.Length > 36 || data.Payer is null || data.ExpiresUnix <= DateTimeOffset.UtcNow.ToUnixTimeSeconds() || !data.Confirm)
        {
            throw new ArgumentException(AppResponseMessages.TechnicalErrors.Message066, nameof(data));
        }

        using var request = CreateRequest(HttpMethod.Post, null);
        request.Content = JsonContent.Create(data);

        return await SendAsync(request, cancellationToken);
    }

    /// <summary>Consulta una orden directamente al proveedor antes de aplicar cualquier cambio de estado.</summary>
    /// <param name="id">Identificador de la orden del proveedor.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Estado informado por Culqi; debe verificarse importe, moneda e identidad de la orden.</returns>
    public async Task<CulqiOrder> QueryOrderAsync(string id, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(id) || id.Length > 100 || id.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_'))
        {
            throw new ArgumentException(AppResponseMessages.TechnicalErrors.Message067, nameof(id));
        }

        using var request = CreateRequest(HttpMethod.Get, id);

        return await SendAsync(request, cancellationToken);
    }

    /// <summary>Consulta el estado de una orden directamente en el proveedor.</summary>
    public async Task<GatewayOrder> QueryAsync(string reference, CancellationToken cancellationToken = default)
    {
        var order = await QueryOrderAsync(reference, cancellationToken);

        return new GatewayOrder(order.Id, order.Cents, order.Currency, order.Number, order.Status);
    }

    /// <summary>Recupera un evento autenticado con las credenciales del comercio.</summary>
    public async Task<GatewayEvent> QueryEventAsync(string id, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(id) || !id.StartsWith("evt_test_", StringComparison.Ordinal) || id.Length > 100 || id.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_'))
        {
            throw new ArgumentException(AppResponseMessages.TechnicalErrors.Message068, nameof(id));
        }

        if (string.IsNullOrWhiteSpace(options.Value.EventPath))
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message069);
        }

        using var request = CreateRequest(HttpMethod.Get, id, options.Value.EventPath);
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(TimeSpan.FromSeconds(options.Value.WaitSeconds));
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, limit.Token);
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.TechnicalTemplates.Message010, (object)((int)response.StatusCode)), null, response.StatusCode);
        }

        try
        {
            using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(limit.Token), cancellationToken: limit.Token);
            var root = document.RootElement;
            var eventId = root.GetProperty("id").GetString();
            var type = root.GetProperty("type").GetString();
            var data = root.GetProperty("data");
            using var textData = data.ValueKind == JsonValueKind.String ? JsonDocument.Parse(data.GetString()) : null;
            var item = textData?.RootElement ?? data;
            var reference = item.GetProperty("id").GetString();
            var chargeReference = item.TryGetProperty("charge_id", out var chargeField) && chargeField.ValueKind == JsonValueKind.String ? chargeField.GetString() : null;
            if (eventId != id || string.IsNullOrWhiteSpace(type) || string.IsNullOrWhiteSpace(reference))
            {
                throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message070);
            }

            return new GatewayEvent(eventId, type, reference, chargeReference);
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or KeyNotFoundException)
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message071, ex);
        }
    }

    bool IChargeGateway.Available()
    {
        if (!options.Value.EnableTestCharges || string.IsNullOrWhiteSpace(options.Value.ChargePath))
        {
            return false;
        }

        return Available();
    }

    async Task<GatewayCharge> IChargeGateway.CreateAsync(GatewayChargeRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!((IChargeGateway)this).Available())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message072);
        }

        var token = request.Token;
        if (request.OrderId == Guid.Empty || request.Amount <= 0 || decimal.Round(request.Amount, 2) != request.Amount || string.IsNullOrWhiteSpace(request.Email) || request.Email.Length > 50
            || string.IsNullOrWhiteSpace(token) || token.Length > 100 || !(token.StartsWith("tkn_test_", StringComparison.Ordinal) || token.StartsWith("ype_test_", StringComparison.Ordinal))
            || token.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_'))
        {
            throw new ArgumentException(AppResponseMessages.TechnicalErrors.Message073, nameof(request));
        }

        var device = request.DeviceId;
        if (device is not null && (device.Length is 0 or > 100 || device.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-')))
        {
            throw new ArgumentException(AppResponseMessages.TechnicalErrors.Message074, nameof(request));
        }

        return await CreateSourceChargeAsync(request.OrderId, request.Amount, request.Email, token, device, null, cancellationToken);
    }

    /// <summary>
    /// Indica si la continuación 3DS está habilitada y su contrato (código e indicador del desafío) está configurado.
    /// Por defecto, no.
    /// </summary>
    bool IChargeGateway.AvailableAuthentication()
    {
        return options.Value.ThreeDsAuthentication?.Configured() == true && ((IChargeGateway)this).Available();
    }

    /// <summary>
    /// Reenvía, una sola vez, el cargo con el resultado de la autenticación 3DS y los mismos token y dispositivo. Solo un
    /// cargo completo de la misma orden cuenta como creado; cualquier otra respuesta es incierta y no se repite.
    /// </summary>
    async Task<GatewayCharge> IChargeGateway.ContinueAsync(GatewayChargeRequest request, Culqi3DsAuthenticationData authentication, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!((IChargeGateway)this).AvailableAuthentication())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message075);
        }

        if (authentication?.ValidFormat() != true || string.IsNullOrEmpty(request.DeviceId))
        {
            throw new ArgumentException(AppResponseMessages.TechnicalErrors.Message076, nameof(authentication));
        }

        // Valida token, importe, correo y dispositivo con las mismas reglas del primer cargo.
        var token = request.Token;
        if (request.OrderId == Guid.Empty || request.Amount <= 0 || decimal.Round(request.Amount, 2) != request.Amount || string.IsNullOrWhiteSpace(request.Email) || request.Email.Length > 50
            || string.IsNullOrWhiteSpace(token) || token.Length > 100 || !(token.StartsWith("tkn_test_", StringComparison.Ordinal) || token.StartsWith("ype_test_", StringComparison.Ordinal))
            || token.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_') || request.DeviceId.Length > 100 || request.DeviceId.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-'))
        {
            throw new ArgumentException(AppResponseMessages.TechnicalErrors.Message073, nameof(request));
        }

        return await CreateSourceChargeAsync(request.OrderId, request.Amount, request.Email, token, request.DeviceId, authentication, cancellationToken);
    }

    bool IRecurringChargeGateway.Available()
    {
        return options.Value.EnableTestRecurringCharges && ((IChargeGateway)this).Available();
    }

    async Task<GatewayCharge> IRecurringChargeGateway.CreateAsync(GatewayRecurringChargeRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!((IRecurringChargeGateway)this).Available())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message077);
        }

        var reference = request.Card;
        if (request.OrderId == Guid.Empty || request.Amount <= 0 || decimal.Round(request.Amount, 2) != request.Amount || string.IsNullOrWhiteSpace(request.Email) || request.Email.Length > 50
            || reference?.StartsWith("crd_test_", StringComparison.Ordinal) != true || reference.Length <= 9 || reference.Length > 100 || reference.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_'))
        {
            throw new ArgumentException(AppResponseMessages.TechnicalErrors.Message078, nameof(request));
        }

        return await CreateSourceChargeAsync(request.OrderId, request.Amount, request.Email, reference, null, null, cancellationToken);
    }

    private async Task<GatewayCharge> CreateSourceChargeAsync(Guid orderId, decimal amount, string email, string source, string device, Culqi3DsAuthenticationData authentication, CancellationToken cancellationToken)
    {
        var cents = checked((long)(amount * 100));
        if (cents is < 100 or > 9999900)
        {
            throw new ArgumentException(AppResponseMessages.TechnicalErrors.Message079, nameof(amount));
        }

        using var request = CreateRequest(HttpMethod.Post, null, options.Value.ChargePath);
        var metadata = new { order_id = orderId.ToString("N") };
        var description = options.Value.OrderDescription.Trim();
        // antifraud_details.device_finger_print_id y authentication_3DS {eci, xid, cavv, protocolVersion,
        // directoryServerTransactionId}: nombres documentados en el uso de la librería Culqi3DS.
        if (authentication is not null)
        {
            var threeDsAuthentication = new { eci = authentication.Eci, xid = authentication.Xid, cavv = authentication.Cavv, protocolVersion = authentication.ProtocolVersion, directoryServerTransactionId = authentication.IdDirectoryServerTransaction };
            request.Content = JsonContent.Create(new { amount = cents, currency_code = "PEN", email, source_id = source, capture = true, description, metadata, antifraud_details = new { device_finger_print_id = device }, authentication_3DS = threeDsAuthentication });
        }
        else
        {
            request.Content = device is null
                ? JsonContent.Create(new { amount = cents, currency_code = "PEN", email, source_id = source, capture = true, description, metadata })
                : JsonContent.Create(new { amount = cents, currency_code = "PEN", email, source_id = source, capture = true, description, metadata, antifraud_details = new { device_finger_print_id = device } });
        }

        // Solo el primer cargo puede reconocerse como desafío; en la continuación, otro desafío es un resultado incierto.
        return await SendChargeAsync(request, true, orderId, cents, authentication is null && device is not null, cancellationToken);
    }

    async Task<GatewayCharge> IChargeGateway.QueryAsync(string id, CancellationToken cancellationToken)
    {
        if (!((IChargeGateway)this).Available() || string.IsNullOrWhiteSpace(id) || !id.StartsWith("chr_test_", StringComparison.Ordinal) || id.Length > 100 || id.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_'))
        {
            throw new ArgumentException(AppResponseMessages.TechnicalErrors.Message080, nameof(id));
        }

        using var request = CreateRequest(HttpMethod.Get, id, options.Value.ChargePath);
        var charge = await SendChargeAsync(request, false, null, null, false, cancellationToken);
        if (charge.Id != id)
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message081);
        }

        return charge;
    }
#pragma warning disable S3776
    private async Task<GatewayCharge> SendChargeAsync(HttpRequestMessage request, bool creation, Guid? expectedOrder, long? expectedCents, bool recognizeChallenge, CancellationToken cancellationToken)
#pragma warning restore S3776
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(TimeSpan.FromSeconds(options.Value.WaitSeconds));
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, limit.Token);
        // La documentación de Culqi se contradice sobre si 200 o 201 significa «cargo creado» o «requiere 3DS». Por eso al
        // crear no se confía en el código: solo un objeto cargo completo y de la misma orden cuenta como creado (y aun así
        // el pago se confirma después consultando el cargo); cualquier otro cuerpo con 200 o 201 se trata como «requiere
        // 3DS» y deja el intento en resultado desconocido, sin reenviar.
        if (!response.IsSuccessStatusCode || creation && response.StatusCode is not (System.Net.HttpStatusCode.OK or System.Net.HttpStatusCode.Created))
        {
            throw new HttpRequestException(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.TechnicalTemplates.Message010, (object)((int)response.StatusCode)), null, response.StatusCode);
        }

        try
        {
            var body = await response.Content.ReadAsStringAsync(limit.Token);
            if (recognizeChallenge && IsConfirmedChallenge((int)response.StatusCode, body))
            {
                throw new AuthenticationChallengeException();
            }

            var charge = JsonSerializer.Deserialize<CulqiCharge>(body);
            if (charge is null || string.IsNullOrWhiteSpace(charge.Id) || !charge.Id.StartsWith("chr_test_", StringComparison.Ordinal) || charge.Cents is null or <= 0
                || charge.CurrentCents is null or < 0 || charge.ReturnedCents is null or < 0 || charge.Captured is null || charge.Paid is null || charge.InDispute is null
                || charge.Currency != "PEN" || !Guid.TryParseExact(charge.Metadata?.OrderId, "N", out var orderId))
            {
                throw new InvalidOperationException(creation ? AppResponseMessages.ProviderMessages.AdditionalAuthentication : AppResponseMessages.ProviderMessages.IncompleteCharge);
            }

            if (creation && (orderId != expectedOrder || charge.Cents != expectedCents))
            {
                throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message082);
            }

            return new GatewayCharge(charge.Id, charge.Cents.Value, charge.CurrentCents.Value, charge.Currency, orderId, charge.Captured.Value, charge.Paid.Value, charge.InDispute.Value, charge.ReturnedCents.Value);
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message083, ex);
        }
    }

    /// <summary>
    /// Reconoce un desafío 3DS solo con el contrato configurado: mismo código HTTP, la propiedad indicadora con el valor
    /// exacto y ningún identificador de cargo en el cuerpo. Sin contrato configurado nunca lo reconoce.
    /// </summary>
    /// <param name="code">Código HTTP recibido.</param>
    /// <param name="body">Cuerpo recibido (no se registra).</param>
    /// <returns>Verdadero si es un desafío confirmado.</returns>
    private bool IsConfirmedChallenge(int code, string body)
    {
        var contract = options.Value.ThreeDsAuthentication;
        if (contract?.Configured() != true || code != contract.ChallengeHttpCode || string.IsNullOrEmpty(body))
        {
            return false;
        }

        try
        {
            using var document = JsonDocument.Parse(body);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object || root.TryGetProperty("id", out var id) && id.ValueKind == JsonValueKind.String && id.GetString()?.StartsWith("chr_", StringComparison.Ordinal) == true)
            {
                return false;
            }

            return root.TryGetProperty(contract.IndicatorField, out var indicator) && indicator.ValueKind == JsonValueKind.String && indicator.GetString() == contract.IndicatorValue;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private HttpRequestMessage CreateRequest(HttpMethod method, string id, string alternativePath = null)
    {
        var settings = options.Value;
        if (!Uri.TryCreate(settings.UrlBase, UriKind.Absolute, out var baseUri) || baseUri.Scheme != Uri.UriSchemeHttps || !string.IsNullOrEmpty(baseUri.UserInfo) || !string.IsNullOrEmpty(baseUri.Query) || !string.IsNullOrEmpty(baseUri.Fragment)
            || string.IsNullOrWhiteSpace(settings.OrderPath) || Uri.TryCreate(settings.OrderPath, UriKind.Absolute, out _) || settings.OrderPath.Contains('\\') || settings.OrderPath.Contains('?') || settings.OrderPath.Contains('#')
            || string.IsNullOrWhiteSpace(settings.PrivateKey) || !settings.PrivateKey.StartsWith("sk_test_", StringComparison.Ordinal) || settings.WaitSeconds <= 0)
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message084);
        }

        var path = (alternativePath ?? settings.OrderPath).TrimEnd('/');
        if (string.IsNullOrWhiteSpace(path) || Uri.TryCreate(path, UriKind.Absolute, out _) || path.Contains('\\') || path.Contains('?') || path.Contains('#'))
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message085);
        }
        var uri = new Uri(baseUri, id is null ? path : $"{path}/{Uri.EscapeDataString(id)}");
        if (uri.Scheme != baseUri.Scheme || uri.Host != baseUri.Host || uri.Port != baseUri.Port)
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message086);
        }

        var request = new HttpRequestMessage(method, uri);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.PrivateKey);

        return request;
    }

    private async Task<CulqiOrder> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(TimeSpan.FromSeconds(options.Value.WaitSeconds));
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, limit.Token);
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.TechnicalTemplates.Message010, (object)((int)response.StatusCode)), null, response.StatusCode);
        }

        try
        {
            var order = await response.Content.ReadFromJsonAsync<CulqiOrder>(cancellationToken: limit.Token);
            if (order is null || string.IsNullOrWhiteSpace(order.Id) || string.IsNullOrWhiteSpace(order.Number) || string.IsNullOrWhiteSpace(order.Status) || string.IsNullOrWhiteSpace(order.Currency) || order.Cents <= 0)
            {
                throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message087);
            }

            return order;
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message088, ex);
        }
    }
}