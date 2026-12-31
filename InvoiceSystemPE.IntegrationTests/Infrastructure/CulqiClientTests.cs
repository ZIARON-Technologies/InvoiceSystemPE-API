using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.Payments;
using Microsoft.Extensions.Options;
using System.Net;
using System.Text.Json;
using InvoiceSystemPE.Domain.Models;
using InvoiceSystemPE.Domain.Exceptions;

namespace InvoiceSystemPE.IntegrationTests.Infrastructure;

/// <summary>Comprueba el contrato HTTP de Culqi sin efectuar pagos ni conexiones externas.</summary>
[TestFixture]
public sealed class CulqiClientTests
{
    private sealed class FakeHandler : HttpMessageHandler
    {
        public Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> Respond { get; init; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Respond(request, cancellationToken);
        }
    }

    /// <summary>El registro usa solamente un token temporal y recupera una referencia de prueba enmascarada.</summary>
    [Test]
    public async Task Card_of_test_only_accepts_token_and_valid_owner()
    {
        var handler = new FakeHandler
        {
            Respond = async (request, ct) =>
            {
                var body = await request.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct);
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(request.RequestUri.AbsolutePath, Is.EqualTo("/v2/cards"));
                    Assert.That(body.GetProperty("customer_id").GetString(), Is.EqualTo("cus_test_123"));
                    Assert.That(body.GetProperty("token_id").GetString(), Is.EqualTo("tkn_test_123"));
                    Assert.That(body.TryGetProperty("card_number", out _), Is.False);
                    Assert.That(body.TryGetProperty("cvv", out _), Is.False);
                }
                return new HttpResponseMessage(HttpStatusCode.Created) { Content = JsonContent.Create(new { id = "crd_test_123", customer_id = "cus_test_123", token = new { last_four = "1234", iin = new { card_brand = "Visa" } } }) };
            }
        };
        var options = Options.Create(new CulqiOptions { EnableTestCards = true, UrlBase = "https://pasarela.example.invalid/", CustomerPath = "v2/customers", CardPath = "v2/cards", PrivateKey = "sk_test_ficticia", WaitSeconds = 5 });
        var client = new CulqiCardClient(new HttpClient(handler), options);
        var card = await client.CreateCardAsync("cus_test_123", "tkn_test_123");
        using (Assert.EnterMultipleScope())
        {
            Assert.That(card.LastFour, Is.EqualTo("1234"));
            Assert.That(card.Brand, Is.EqualTo("Visa"));
            Assert.That(card.ToString(), Does.Not.Contain("crd_test_123"));
        }
        await Assert.ThrowsAsync<ArgumentException>(async () => await client.CreateCardAsync("cus_test_123", "tkn_live_123"));
        options.Value.EnableTestCards = false;
        await Assert.ThrowsAsync<InvalidOperationException>(async () => await client.CreateCardAsync("cus_test_123", "tkn_test_123"));
    }

    /// <summary>Una respuesta HTTP 200 que requiere 3DS no confirma el registro de la tarjeta.</summary>
    [Test]
    public async Task Card_that_requires_3_ds_not_considers_created()
    {
        var handler = new FakeHandler { Respond = (_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { id = "crd_test_123", customer_id = "cus_test_123", authentication = "required", source = new { last_four = "1234", iin = new { card_brand = "Visa" } } }) }) };
        var options = Options.Create(new CulqiOptions { EnableTestCards = true, UrlBase = "https://pasarela.example.invalid/", CustomerPath = "v2/customers", CardPath = "v2/cards", PrivateKey = "sk_test_ficticia", WaitSeconds = 5 });
        var client = new CulqiCardClient(new HttpClient(handler), options);

        await Assert.ThrowsAsync<HttpRequestException>(async () => await client.CreateCardAsync("cus_test_123", "tkn_test_123"));
    }

    /// <summary>La consulta informa el estado y admite el objeto source documentado por Culqi.</summary>
    [Test]
    public async Task Query_card_requires_identity_and_status_active()
    {
        var active = true;
        var handler = new FakeHandler
        {
            Respond = (request, _) =>
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
                Assert.That(request.RequestUri.AbsoluteUri, Is.EqualTo("https://pasarela.example.invalid/v2/cards/crd_test_123"));
            }
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { id = "crd_test_123", customer_id = "cus_test_123", active, source = new { last_four = "1234", iin = new { card_brand = "Visa" } } }) });
        }
        };
        var options = Options.Create(new CulqiOptions { EnableTestCards = true, UrlBase = "https://pasarela.example.invalid/", CustomerPath = "v2/customers", CardPath = "v2/cards", PrivateKey = "sk_test_ficticia", WaitSeconds = 5 });
        var client = new CulqiCardClient(new HttpClient(handler), options);
        Assert.That((await client.QueryCardAsync("crd_test_123")).CustomerId, Is.EqualTo("cus_test_123"));
        active = false;
        Assert.That((await client.QueryCardAsync("crd_test_123")).Active, Is.False);
        await Assert.ThrowsAsync<ArgumentException>(async () => await client.QueryCardAsync("crd_live_123"));
    }

    /// <summary>La eliminación usa la ruta configurada y solo considera confirmado el HTTP 200 documentado.</summary>
    [Test]
    public async Task Delete_card_valid_environment_path_and_response()
    {
        var status = HttpStatusCode.OK;
        var calls = 0;
        var handler = new FakeHandler
        {
            Respond = (request, _) =>
            {
                calls++;
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(request.Method, Is.EqualTo(HttpMethod.Delete));
                    Assert.That(request.RequestUri.AbsoluteUri, Is.EqualTo("https://pasarela.example.invalid/v2/cards/crd_test_123"));
                }
                return Task.FromResult(new HttpResponseMessage(status));
            }
        };
        var options = Options.Create(new CulqiOptions { EnableTestCards = true, UrlBase = "https://pasarela.example.invalid/", CustomerPath = "v2/customers", CardPath = "v2/cards", PrivateKey = "sk_test_ficticia", WaitSeconds = 5 });
        var client = new CulqiCardClient(new HttpClient(handler), options);

        await client.DeleteCardAsync("crd_test_123");
        status = HttpStatusCode.NotFound;
        await Assert.ThrowsAsync<HttpRequestException>(async () => await client.DeleteCardAsync("crd_test_123"));
        await Assert.ThrowsAsync<ArgumentException>(async () => await client.DeleteCardAsync("crd_live_123"));
        await Assert.ThrowsAsync<ArgumentException>(async () => await client.DeleteCardAsync("crd_test_123?otro=1"));
        Assert.That(calls, Is.EqualTo(2));
    }

    /// <summary>El cliente de prueba usa la ruta configurada y no acepta identificadores productivos.</summary>
    [Test]
    public async Task Customer_of_gateway_creates_only_in_test()
    {
        var handler = new FakeHandler
        {
            Respond = async (request, ct) =>
            {
                Assert.That(request.RequestUri.AbsolutePath, Is.EqualTo("/v2/customers"));
                var body = await request.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct);
                Assert.That(body.GetProperty("email").GetString(), Is.EqualTo("ana@example.invalid"));
                return new HttpResponseMessage(HttpStatusCode.Created) { Content = JsonContent.Create(new { id = "cus_test_123" }) };
            }
        };
        var options = Options.Create(new CulqiOptions { EnableTestCards = true, UrlBase = "https://pasarela.example.invalid/", CustomerPath = "v2/customers", CardPath = "v2/cards", PrivateKey = "sk_test_ficticia", WaitSeconds = 5 });
        var client = new CulqiCardClient(new HttpClient(handler), options);
        Assert.That(await client.CreateCustomerAsync(new GatewayCustomerData("Ana", "Pérez", "ana@example.invalid", "Dirección", "Lima", "PE", "999999999")), Is.EqualTo("cus_test_123"));
        options.Value.UrlBase = "http://pasarela.example.invalid/";
        Assert.That(client.Available(), Is.False);
    }

    /// <summary>La creación usa Bearer de prueba, centavos y confirma la orden para permitir el pago.</summary>
    [Test]
    public async Task Create_order_sends_contract_without_confirm()
    {
        var secret = "sk_test_credencial-ficticia";
        var handler = new FakeHandler
        {
            Respond = async (request, ct) =>
            {
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                    Assert.That(request.RequestUri.AbsoluteUri, Is.EqualTo("https://pasarela.example.invalid/v2/orders"));
                    Assert.That(request.Headers.Authorization.Parameter, Is.EqualTo(secret));
                }
                var body = await request.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct);
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(body.GetProperty("amount").GetInt64(), Is.EqualTo(3900));
                    Assert.That(body.GetProperty("confirm").GetBoolean(), Is.True);
                    Assert.That(body.TryGetProperty("card_number", out _), Is.False);
                }

                return new HttpResponseMessage(HttpStatusCode.Created) { Content = JsonContent.Create(new { id = "ord_test_123", amount = 3900, currency_code = "PEN", order_number = "solicitud-123", state = "pending" }) };
            }
        };
        var client = CreateCustomer(handler, secret);
        var data = new CulqiOrderData(3900, "PEN", "Plan básico", "solicitud-123", new CulqiPayer("Ana", "Pérez", "ana@example.invalid", "+51999999999"), DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds(), true);

        var order = await client.CreateOrderAsync(data);

        Assert.That(order.Id, Is.EqualTo("ord_test_123"));
    }

    /// <summary>El flujo de pasarela usa la descripción configurada y confirma la orden al crearla.</summary>
    [Test]
    public async Task Preparation_of_gateway_sends_description_configured_and_confirmation()
    {
        var id = Guid.NewGuid();
        var handler = new FakeHandler
        {
            Respond = async (request, ct) =>
            {
                var body = await request.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct);
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(body.GetProperty("description").GetString(), Is.EqualTo("Plan de prueba"));
                    Assert.That(body.GetProperty("confirm").GetBoolean(), Is.True);
                }
                return new HttpResponseMessage(HttpStatusCode.Created) { Content = JsonContent.Create(new { id = "ord_test_123", amount = 3900, currency_code = "PEN", order_number = id.ToString("N"), state = "pending" }) };
            }
        };
        var options = Options.Create(new CulqiOptions { UrlBase = "https://pasarela.example.invalid/", OrderPath = "v2/orders", PrivateKey = "sk_test_ficticia", OrderDescription = "Plan de prueba", WaitSeconds = 5 });
        var client = new CulqiClient(new HttpClient(handler), options);

        var order = await client.CreateAsync(new GatewayOrderRequest(id, 39m, "Ana", "Pérez", "ana@example.invalid", "+51999999999", DateTime.UtcNow.AddHours(1)));

        Assert.That(order.Status, Is.EqualTo("pending"));
    }

    /// <summary>Un cargo tokenizado usa credenciales de prueba y no envía datos de tarjeta.</summary>
    [Test]
    public async Task Create_charge_sends_token_temporary_and_metadata_without_number_of_card()
    {
        var orderId = Guid.NewGuid();
        var handler = new FakeHandler
        {
            Respond = async (request, ct) =>
            {
                Assert.That(request.RequestUri.AbsoluteUri, Is.EqualTo("https://pasarela.example.invalid/v2/charges"));
                var body = await request.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct);
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(body.GetProperty("source_id").GetString(), Is.EqualTo("tkn_test_ficticio"));
                    Assert.That(body.GetProperty("metadata").GetProperty("order_id").GetString(), Is.EqualTo(orderId.ToString("N")));
                    Assert.That(body.TryGetProperty("card_number", out _), Is.False);
                    Assert.That(body.TryGetProperty("cvv", out _), Is.False);
                }
                return new HttpResponseMessage(HttpStatusCode.Created) { Content = JsonContent.Create(new { id = "chr_test_123", amount = 3900, current_amount = 3900, amount_refunded = 0, currency_code = "PEN", capture = true, paid = true, dispute = false, metadata = new { order_id = orderId.ToString("N") } }) };
            }
        };
        var options = Options.Create(new CulqiOptions { Enabled = true, EnableTestCharges = true, UrlBase = "https://pasarela.example.invalid/", OrderPath = "v2/orders", ChargePath = "v2/charges", PrivateKey = "sk_test_ficticia", PublicKey = "pk_test_ficticia", OrderDescription = "Plan de prueba", WaitSeconds = 5 });
        IChargeGateway client = new CulqiClient(new HttpClient(handler), options);
        var request = new GatewayChargeRequest(orderId, 39m, "ana@example.invalid", "tkn_test_ficticio");

        var charge = await client.CreateAsync(request);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(charge.OrderId, Is.EqualTo(orderId));
            Assert.That(charge.Captured, Is.True);
            Assert.That(request.ToString(), Does.Not.Contain("tkn_test_ficticio"));
        }
    }

    /// <summary>El cargo recurrente exige habilitación expresa y usa únicamente la referencia de prueba.</summary>
    [Test]
    public async Task Charge_recurring_uses_card_of_test_and_metadata_of_order()
    {
        var order = Guid.NewGuid();
        var calls = 0;
        var handler = new FakeHandler
        {
            Respond = async (request, ct) =>
        {
            calls++;
            var body = await request.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(body.GetProperty("source_id").GetString(), Is.EqualTo("crd_test_ficticia"));
                Assert.That(body.GetProperty("amount").GetInt32(), Is.EqualTo(3900));
                Assert.That(body.GetProperty("metadata").GetProperty("order_id").GetString(), Is.EqualTo(order.ToString("N")));
                Assert.That(body.TryGetProperty("cvv", out _), Is.False);
            }
            return new HttpResponseMessage(HttpStatusCode.Created) { Content = JsonContent.Create(new { id = "chr_test_123", amount = 3900, current_amount = 3900, amount_refunded = 0, currency_code = "PEN", capture = true, paid = true, dispute = false, metadata = new { order_id = order.ToString("N") } }) };
        }
        };
        var options = Options.Create(new CulqiOptions { Enabled = true, EnableTestCharges = true, UrlBase = "https://pasarela.example.invalid/", OrderPath = "v2/orders", ChargePath = "v2/charges", PrivateKey = "sk_test_ficticia", PublicKey = "pk_test_ficticia", OrderDescription = "Plan de prueba", WaitSeconds = 5 });
        IRecurringChargeGateway client = new CulqiClient(new HttpClient(handler), options);
        var data = new GatewayRecurringChargeRequest(order, 39, "ana@example.invalid", "crd_test_ficticia");

        Assert.That(client.Available(), Is.False);
        await Assert.ThrowsAsync<InvalidOperationException>(async () => await client.CreateAsync(data));
        options.Value.EnableTestRecurringCharges = true;
        var result = await client.CreateAsync(data);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.OrderId, Is.EqualTo(order));
            Assert.That(data.ToString(), Does.Not.Contain("crd_test_ficticia"));
        }
        await Assert.ThrowsAsync<ArgumentException>(async () => await client.CreateAsync(new GatewayRecurringChargeRequest(order, 39, "ana@example.invalid", "crd_live_ficticia")));
        Assert.That(calls, Is.EqualTo(1));
    }

    /// <summary>Una respuesta que requiere 3DS no se interpreta como pago confirmado con ninguno de los códigos documentados.</summary>
    [TestCase(HttpStatusCode.OK)]
    [TestCase(HttpStatusCode.Created)]
    public async Task Charge_that_requires_3_ds_not_considers_approved(HttpStatusCode code)
    {
        var handler = new FakeHandler { Respond = (_, _) => Task.FromResult(new HttpResponseMessage(code) { Content = JsonContent.Create(new { authentication = "required" }) }) };
        var options = Options.Create(new CulqiOptions { Enabled = true, EnableTestCharges = true, UrlBase = "https://pasarela.example.invalid/", OrderPath = "v2/orders", ChargePath = "v2/charges", PrivateKey = "sk_test_ficticia", PublicKey = "pk_test_ficticia", OrderDescription = "Plan de prueba", WaitSeconds = 5 });
        IChargeGateway client = new CulqiClient(new HttpClient(handler), options);

        await Assert.ThrowsAsync<InvalidOperationException>(async () => await client.CreateAsync(new GatewayChargeRequest(Guid.NewGuid(), 39m, "ana@example.invalid", "tkn_test_ficticio")));
    }

    /// <summary>
    /// Como la documentación se contradice entre 200 y 201, un cargo creado se reconoce por su contenido (objeto cargo
    /// completo de la misma orden) con cualquiera de los dos códigos; el pago se confirma después consultándolo.
    /// </summary>
    [TestCase(HttpStatusCode.OK)]
    [TestCase(HttpStatusCode.Created)]
    public async Task Charge_complete_recognizes_by_its_content_with_200_or_201(HttpStatusCode code)
    {
        var orderId = Guid.NewGuid();
        var handler = new FakeHandler { Respond = (_, _) => Task.FromResult(new HttpResponseMessage(code) { Content = JsonContent.Create(new { id = "chr_test_123", amount = 3900, current_amount = 3900, amount_refunded = 0, currency_code = "PEN", capture = true, paid = true, dispute = false, metadata = new { order_id = orderId.ToString("N") } }) }) };
        IChargeGateway client = new CulqiClient(new HttpClient(handler), ChargeOptions());

        var charge = await client.CreateAsync(new GatewayChargeRequest(orderId, 39m, "ana@example.invalid", "tkn_test_ficticio"));

        Assert.That(charge.Id, Is.EqualTo("chr_test_123"));
    }

    /// <summary>Un cargo de otra orden o importe no se acepta aunque la respuesta tenga formato válido.</summary>
    [TestCase(true)]
    [TestCase(false)]
    public async Task Charge_created_must_match_with_order_and_amount(bool changesOrder)
    {
        var orderId = Guid.NewGuid();
        var receivedOrder = changesOrder ? Guid.NewGuid() : orderId;
        var receivedAmount = changesOrder ? 3900 : 4000;
        var handler = new FakeHandler { Respond = (_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.Created) { Content = JsonContent.Create(new { id = "chr_test_123", amount = receivedAmount, current_amount = receivedAmount, amount_refunded = 0, currency_code = "PEN", capture = true, paid = true, dispute = false, metadata = new { order_id = receivedOrder.ToString("N") } }) }) };
        IChargeGateway client = new CulqiClient(new HttpClient(handler), ChargeOptions());

        await Assert.ThrowsAsync<InvalidOperationException>(async () => await client.CreateAsync(new GatewayChargeRequest(orderId, 39m, "ana@example.invalid", "tkn_test_ficticio")));
    }
    /// <summary>El identificador de dispositivo de Culqi3DS viaja en antifraud_details y solo cuando se envía; uno inválido no llega al proveedor.</summary>
    [Test]
    public async Task Device_3_ds_sends_in_antifraud_details()
    {
        var orderId = Guid.NewGuid();
        var bodies = new List<string>();
        var handler = new FakeHandler
        {
            Respond = async (request, cancellationToken) =>
            {
                bodies.Add(await request.Content.ReadAsStringAsync(cancellationToken));
                return new HttpResponseMessage(HttpStatusCode.Created) { Content = JsonContent.Create(new { id = "chr_test_123", amount = 3900, current_amount = 3900, amount_refunded = 0, currency_code = "PEN", capture = true, paid = true, dispute = false, metadata = new { order_id = orderId.ToString("N") } }) };
            }
        };
        IChargeGateway client = new CulqiClient(new HttpClient(handler), ChargeOptions());

        await client.CreateAsync(new GatewayChargeRequest(orderId, 39m, "ana@example.invalid", "tkn_test_ficticio", "3f2b8c1e-5a4d-4c7e-9b1a-2d3e4f5a6b7c"));
        await client.CreateAsync(new GatewayChargeRequest(orderId, 39m, "ana@example.invalid", "tkn_test_ficticio"));
        await Assert.ThrowsAsync<ArgumentException>(async () => await client.CreateAsync(new GatewayChargeRequest(orderId, 39m, "ana@example.invalid", "tkn_test_ficticio", "<script>")));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(bodies, Has.Count.EqualTo(2));
            Assert.That(bodies[0], Does.Contain("\"antifraud_details\":{\"device_finger_print_id\":\"3f2b8c1e-5a4d-4c7e-9b1a-2d3e4f5a6b7c\"}"));
            Assert.That(bodies[1], Does.Not.Contain("antifraud_details"));
        }
    }

    /// <summary>
    /// Un desafío 3DS solo se reconoce con el contrato configurado (código, indicador y valor exactos), sin objeto cargo y
    /// cuando el primer cargo llevó dispositivo; sin contrato la misma respuesta es incierta.
    /// </summary>
    [Test]
    public async Task Challenge_3_ds_only_recognizes_with_the_contract_configured()
    {
        var orderId = Guid.NewGuid();
        var body = new { action_code = "REVIEW" };
        var handler = new FakeHandler { Respond = (_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(body) }) };
        IChargeGateway withContract = new CulqiClient(new HttpClient(handler), ChargeOptions(new Culqi3DsAuthenticationOptions { Enabled = true, ChallengeHttpCode = 200, IndicatorField = "action_code", IndicatorValue = "REVIEW" }));
        IChargeGateway otherValue = new CulqiClient(new HttpClient(handler), ChargeOptions(new Culqi3DsAuthenticationOptions { Enabled = true, ChallengeHttpCode = 200, IndicatorField = "action_code", IndicatorValue = "OTRO" }));
        IChargeGateway otherCode = new CulqiClient(new HttpClient(handler), ChargeOptions(new Culqi3DsAuthenticationOptions { Enabled = true, ChallengeHttpCode = 201, IndicatorField = "action_code", IndicatorValue = "REVIEW" }));
        IChargeGateway withoutContract = new CulqiClient(new HttpClient(handler), ChargeOptions());
        const string device = "3f2b8c1e-5a4d-4c7e-9b1a-2d3e4f5a6b7c";

        using (Assert.EnterMultipleScope())
        {
            Assert.That(withContract.AvailableAuthentication(), Is.True);
            Assert.That(withoutContract.AvailableAuthentication(), Is.False);
            await Assert.ThrowsAsync<AuthenticationChallengeException>(async () => await withContract.CreateAsync(new GatewayChargeRequest(orderId, 39m, "ana@example.invalid", "tkn_test_ficticio", device)));
            await Assert.ThrowsAsync<InvalidOperationException>(async () => await withContract.CreateAsync(new GatewayChargeRequest(orderId, 39m, "ana@example.invalid", "tkn_test_ficticio")));
            await Assert.ThrowsAsync<InvalidOperationException>(async () => await otherValue.CreateAsync(new GatewayChargeRequest(orderId, 39m, "ana@example.invalid", "tkn_test_ficticio", device)));
            await Assert.ThrowsAsync<InvalidOperationException>(async () => await otherCode.CreateAsync(new GatewayChargeRequest(orderId, 39m, "ana@example.invalid", "tkn_test_ficticio", device)));
            await Assert.ThrowsAsync<InvalidOperationException>(async () => await withoutContract.CreateAsync(new GatewayChargeRequest(orderId, 39m, "ana@example.invalid", "tkn_test_ficticio", device)));
            await Assert.ThrowsAsync<InvalidOperationException>(async () => await withoutContract.ContinueAsync(new GatewayChargeRequest(orderId, 39m, "ana@example.invalid", "tkn_test_ficticio", device), new Culqi3DsAuthenticationData("05", "x", "c", "2.2.0", "d")));
        }
    }

    /// <summary>
    /// La continuación envía authentication_3DS con los nombres documentados, el mismo token y dispositivo; un nuevo
    /// desafío o un cuerpo sin cargo en la continuación es incierto, y un cargo completo de la misma orden se acepta.
    /// </summary>
    [Test]
    public async Task Continuation_3_ds_sends_authentication_and_not_accepts_other_challenge()
    {
        var orderId = Guid.NewGuid();
        var bodies = new List<string>();
        var challenge = true;
        var handler = new FakeHandler
        {
            Respond = async (request, cancellationToken) =>
            {
                bodies.Add(await request.Content.ReadAsStringAsync(cancellationToken));
                return challenge
                    ? new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { action_code = "REVIEW" }) }
                    : new HttpResponseMessage(HttpStatusCode.Created) { Content = JsonContent.Create(new { id = "chr_test_3ds", amount = 3900, current_amount = 3900, amount_refunded = 0, currency_code = "PEN", capture = true, paid = true, dispute = false, metadata = new { order_id = orderId.ToString("N") } }) };
            }
        };
        IChargeGateway client = new CulqiClient(new HttpClient(handler), ChargeOptions(new Culqi3DsAuthenticationOptions { Enabled = true, ChallengeHttpCode = 200, IndicatorField = "action_code", IndicatorValue = "REVIEW" }));
        var request = new GatewayChargeRequest(orderId, 39m, "ana@example.invalid", "tkn_test_ficticio", "3f2b8c1e-5a4d-4c7e-9b1a-2d3e4f5a6b7c");
        var authentication = new Culqi3DsAuthenticationData("05", "eGlk", "Y2F2dg==", "2.2.0", "9b1a2d3e");

        await Assert.ThrowsAsync<InvalidOperationException>(async () => await client.ContinueAsync(request, authentication));
        await Assert.ThrowsAsync<ArgumentException>(async () => await client.ContinueAsync(request, authentication with { Cavv = "con espacio" }));
        challenge = false;
        var charge = await client.ContinueAsync(request, authentication);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(charge.Id, Is.EqualTo("chr_test_3ds"));
            Assert.That(bodies, Has.Count.EqualTo(2));
            Assert.That(bodies[1], Does.Contain("\"authentication_3DS\":{\"eci\":\"05\",\"xid\":\"eGlk\",\"cavv\":\"Y2F2dg==\",\"protocolVersion\":\"2.2.0\",\"directoryServerTransactionId\":\"9b1a2d3e\"}"));
            Assert.That(bodies[1], Does.Contain("\"source_id\":\"tkn_test_ficticio\"").And.Contain("\"device_finger_print_id\":\"3f2b8c1e-5a4d-4c7e-9b1a-2d3e4f5a6b7c\""));
            Assert.That(authentication.ToString(), Does.Not.Contain("Y2F2dg=="));
        }
    }

    /// <summary>Opciones de prueba con cargos habilitados.</summary>
    /// <param name="authentication">Contrato 3DS (opcional).</param>
    /// <returns>Las opciones.</returns>
    private static IOptions<CulqiOptions> ChargeOptions(Culqi3DsAuthenticationOptions authentication = null)
    {
        return Options.Create(new CulqiOptions { Enabled = true, EnableTestCharges = true, UrlBase = "https://pasarela.example.invalid/", OrderPath = "v2/orders", ChargePath = "v2/charges", PrivateKey = "sk_test_ficticia", PublicKey = "pk_test_ficticia", OrderDescription = "Plan de prueba", WaitSeconds = 5, ThreeDsAuthentication = authentication ?? new Culqi3DsAuthenticationOptions() });
    }

    /// <summary>Consulta el evento al proveedor con la ruta configurada y extrae la orden de forma tipada.</summary>
    [Test]
    public async Task Query_event_gets_order_from_response_of_provider()
    {
        var handler = new FakeHandler
        {
            Respond = (request, _) =>
            {
                Assert.That(request.RequestUri.AbsoluteUri, Is.EqualTo("https://pasarela.example.invalid/v2/events/evt_test_123"));
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { id = "evt_test_123", type = "order.status.changed", data = new { id = "ord_test_123" } }) });
            }
        };
        var client = CreateCustomer(handler, "sk_test_ficticia");

        var eventItem = await client.QueryEventAsync("evt_test_123");

        Assert.That(eventItem.OrderReference, Is.EqualTo("ord_test_123"));
    }

    /// <summary>Interpreta los datos de devolución que Culqi puede enviar como JSON serializado.</summary>
    [Test]
    public async Task Event_of_refund_extracts_the_charge_related()
    {
        var handler = new FakeHandler
        {
            Respond = (_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new { id = "evt_test_123", type = "refund.creation.succeeded", data = "{\"id\":\"ref_test_123\",\"charge_id\":\"chr_test_123\"}" })
            })
        };
        var client = CreateCustomer(handler, "sk_test_ficticia");

        var eventItem = await client.QueryEventAsync("evt_test_123");

        Assert.That(eventItem.ChargeReference, Is.EqualTo("chr_test_123"));
    }

    /// <summary>No se envían credenciales de producción desde este adaptador de pruebas.</summary>
    [Test]
    public async Task Rejects_password_of_production()
    {
        var handler = new FakeHandler { Respond = (_, _) => throw new AssertionException("No debe llamarse al proveedor.") };
        var client = CreateCustomer(handler, "sk_live_ficticia");

        await Assert.ThrowsAsync<InvalidOperationException>(async () => await client.QueryOrderAsync("ord_test_123"));
    }

    /// <summary>El checkout está deshabilitado por defecto aunque existan credenciales de prueba.</summary>
    [Test]
    public void Checkout_not_available_while_this_disabled()
    {
        var handler = new FakeHandler { Respond = (_, _) => throw new AssertionException("No debe llamarse al proveedor.") };
        var options = Options.Create(new CulqiOptions { UrlBase = "https://pasarela.example.invalid/", OrderPath = "v2/orders", PrivateKey = "sk_test_ficticia", PublicKey = "pk_test_ficticia", WaitSeconds = 5 });
        var client = new CulqiClient(new HttpClient(handler), options);

        Assert.That(client.Available(), Is.False);
    }

    /// <summary>No se aceptan identificadores que modifiquen la URL del proveedor.</summary>
    [TestCase("../otra-ruta")]
    [TestCase("ord_test_123?otro=1")]
    public async Task Rejects_identifier_invalid(string id)
    {
        var handler = new FakeHandler { Respond = (_, _) => throw new AssertionException("No debe llamarse al proveedor.") };
        var client = CreateCustomer(handler, "sk_test_ficticia");

        await Assert.ThrowsAsync<ArgumentException>(async () => await client.QueryOrderAsync(id));
    }

    private static CulqiClient CreateCustomer(HttpMessageHandler handler, string password)
    {
        var options = Options.Create(new CulqiOptions { UrlBase = "https://pasarela.example.invalid/", OrderPath = "v2/orders", EventPath = "v2/events", PrivateKey = password, WaitSeconds = 5 });

        return new CulqiClient(new HttpClient(handler), options);
    }
}