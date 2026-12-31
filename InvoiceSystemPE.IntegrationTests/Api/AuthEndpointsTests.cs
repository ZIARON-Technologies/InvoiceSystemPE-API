using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Email;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using InvoiceSystemPE.IntegrationTests.Seed;

namespace InvoiceSystemPE.IntegrationTests.Api;

/// <summary>
/// Registro, inicio de sesión, renovación con la cookie y cierre de sesión contra la API en memoria
/// (base de datos en memoria de EF Core; la búsqueda con intercalación de SQL Server se prueba aparte).
/// </summary>
[TestFixture]
public class AuthEndpointsTests
{

    /// <summary>
    /// Define el valor constante Clave.
    /// </summary>
    private const string Password = "Factura2027";

    /// <summary>
    /// Almacena el estado asociado a _factory.
    /// </summary>
    private WebApplicationFactory<WebAPI.Program> _factory;

    /// <summary>
    /// Almacena el estado asociado a _client.
    /// </summary>
    private HttpClient _client;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [OneTimeSetUp]
    public void SetUp()
    {
        var dataBase = $"auth-{Guid.NewGuid()}";
        _factory = new WebApplicationFactory<WebAPI.Program>().WithWebHostBuilder(builder =>
        {
            // La suite abre varias sesiones desde la misma IP simulada; no debe activar el límite de producción.
            builder.UseSetting("RateLimit:AuthenticationAttemptsPerWindow", "10000");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                services.AddSeededInMemoryDatabase(dataBase);
            });
        });
        // https: la cookie de sesión es Secure y no viajaría por http.
        _client = _factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        SeedCatalog(_factory);
    }

    private sealed class TestCulqiProcessor : InvoiceSystemPE.Application.Subscriptions.IPaymentEventProcessor
    {
        public Task<InvoiceSystemPE.Application.Shared.ApiResponse<bool>> ProcessAsync(string eventId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(InvoiceSystemPE.Application.Shared.ApiResponse<bool>.Ok(true));
        }
    }

    /// <summary>
    /// La API indica si el envío de correos está activo: sin proveedor la pantalla de recuperar contraseña avisa que
    /// no llegarán; con proveedor, no.
    /// </summary>
    /// <param name="transport">Transporte de correo configurado.</param>
    /// <param name="active">Valor esperado.</param>
    /// <returns>Tarea de la prueba.</returns>
    [TestCase("Disabled", false)]
    [TestCase("LocalFolder", true)]
    public async Task Indicates_if_the_submission_of_emails_is_active(string transport, bool active)
    {
        using var factory = _factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Email:Transport", transport);
            builder.UseSetting("Email:RequiresConfirmation", "false");
        });
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

        var response = await client.GetAsync("/api/auth/active-email");
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(json.RootElement.GetProperty("value").GetBoolean(), Is.EqualTo(active));
        }
    }

    /// <summary>El rechazo de una pasarela conserva su respuesta HTTP vacía.</summary>
    [Test]
    public async Task Notification_culqi_keeps_responses_empty()
    {
        using var factory = _factory.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            services.PostConfigure<InvoiceSystemPE.Infrastructure.Payments.CulqiOptions>(options =>
            {
                options.Enabled = true;
                options.Notifications.Enabled = true;
                options.Notifications.User = "test-user";
                options.Notifications.Password = "clave-ficticia-de-prueba-con-32-caracteres";
            })));
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        var response = await client.PostAsJsonAsync("/api/notifications/culqi", new { id = "evt-test" });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That(await response.Content.ReadAsStringAsync(), Is.Empty);
        }
    }

    /// <summary>Una notificación válida se confirma sin envolver el cuerpo.</summary>
    [Test]
    public async Task Notification_culqi_valid_keeps_response_empty()
    {
        using var factory = _factory.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
        {
            services.PostConfigure<InvoiceSystemPE.Infrastructure.Payments.CulqiOptions>(options =>
            {
                options.Enabled = true;
                options.Notifications.Enabled = true;
                options.Notifications.User = "test-user";
                options.Notifications.Password = "clave-ficticia-de-prueba-con-32-caracteres";
            });
            services.RemoveAll<InvoiceSystemPE.Application.Subscriptions.IPaymentEventProcessor>();
            services.AddSingleton<InvoiceSystemPE.Application.Subscriptions.IPaymentEventProcessor, TestCulqiProcessor>();
        }));
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        var credentials = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes("test-user:clave-ficticia-de-prueba-con-32-caracteres"));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", credentials);
        var response = await client.PostAsJsonAsync("/api/notifications/culqi", new { id = "evt-test" });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(await response.Content.ReadAsStringAsync(), Is.Empty);
        }
    }

    /// <summary>Una notificación Izipay inválida conserva su respuesta HTTP vacía.</summary>
    [Test]
    public async Task Notification_izipay_invalid_keeps_response_empty()
    {
        using var factory = _factory.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            services.PostConfigure<InvoiceSystemPE.Infrastructure.Payments.IzipaySessionOptions>(options =>
            {
                options.Enabled = true;
                options.EnabledNotifications = true;
                options.MaxNotificationBytes = 1024;
            })));
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        var response = await client.PostAsJsonAsync("/api/notifications/izipay", new { invalidData = true });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(await response.Content.ReadAsStringAsync(), Is.Empty);
        }
    }

    /// <summary>Los errores de enrutamiento también devuelven mensajes y códigos trazables.</summary>
    [TestCase("/api/nonexistent-path", HttpStatusCode.NotFound, "Error.RouteNotFound")]
    [TestCase("/api/auth/sign-up", HttpStatusCode.MethodNotAllowed, "Error.MethodNotAllowed")]
    public async Task Error_of_routing_has_message_and_code(string path, HttpStatusCode status, string code)
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        var email = $"ruta-{Guid.NewGuid():N}@ejemplo.pe";
        await client.PostAsJsonAsync("/api/auth/sign-up", new { names = "Ana", paternalSurname = "Torres", maternalSurname = "Prado", email, password = Password });
        var session = await Json(await client.PostAsJsonAsync("/api/auth/sign-in", new { email, password = Password }));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.GetProperty("accessToken").GetString());
        var response = await client.GetAsync(path);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(status));
            Assert.That(body.GetProperty("status").GetBoolean(), Is.False);
            Assert.That(body.GetProperty("message").GetString(), Is.Not.Empty);
            Assert.That(body.GetProperty("messageCode").GetString(), Is.EqualTo(code));
        }
    }

    /// <summary>Crea el catálogo en la base aislada usada por los flujos de registro.</summary>
    private static void SeedCatalog(WebApplicationFactory<WebAPI.Program> factory)
    {
        using var scope = factory.Services.CreateScope();
        SeedLoader.LoadPlansAsync(scope.ServiceProvider.GetRequiredService<AppDbContext>()).GetAwaiter().GetResult();
    }

    /// <summary>La autorización sin credenciales devuelve el mensaje y código centralizados.</summary>
    [Test]
    public async Task Request_without_credentials_returns_code_of_authentication()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        using var response = await client.GetAsync("/api/companies");
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That(body.GetProperty("errorCode").GetString(), Is.EqualTo("401"));
            Assert.That(body.GetProperty("messageCode").GetString(), Is.EqualTo("PublicApi.AuthenticationRequired"));
            Assert.That(body.GetProperty("message").GetString(), Is.EqualTo(InvoiceSystemPE.Common.AppResponseMessages.PublicApi.AuthenticationRequired));
        }
    }
    /// <summary>Las reglas de registro devuelven códigos incluso cuando el texto contiene límites dinámicos.</summary>
    [Test]
    public async Task Record_invalid_includes_codes_by_field()
    {
        using var response = await _client.PostAsJsonAsync("/api/auth/sign-up", new { names = "", paternalSurname = "Perez", maternalSurname = "Gomez", email = "validacion@ejemplo.pe", password = "corta" });
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var codes = body.GetProperty("messageCodes");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(codes.GetProperty("names")[0].GetString(), Is.EqualTo("Dynamic.EnterValue"));
            Assert.That(codes.GetProperty("password")[0].GetString(), Is.EqualTo("Password.MinimumLength"));
        }
    }
    /// <summary>El registro informa su resultado y las solicitudes de correo no revelan si existe una cuenta.</summary>
    [Test]
    public async Task Messages_of_record_and_email_are_specific_and_neutral()
    {
        var email = "mensajes-auth@ejemplo.pe";
        using var record = await _client.PostAsJsonAsync("/api/auth/sign-up", Record(email));
        var created = await record.Content.ReadFromJsonAsync<JsonElement>();
        using var existing = await _client.PostAsJsonAsync("/api/auth/resend-confirmation", new { email });
        using var unknown = await _client.PostAsJsonAsync("/api/auth/resend-confirmation", new { email = "ausente@ejemplo.pe" });
        var existingResponse = await existing.Content.ReadFromJsonAsync<JsonElement>();
        var unknownResponse = await unknown.Content.ReadFromJsonAsync<JsonElement>();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(record.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            Assert.That(created.GetProperty("messageCode").GetString(), Is.EqualTo("Success.AccountRegistered"));
            Assert.That(existing.StatusCode, Is.EqualTo(HttpStatusCode.Accepted));
            Assert.That(unknown.StatusCode, Is.EqualTo(HttpStatusCode.Accepted));
            Assert.That(existingResponse.GetProperty("message").GetString(), Is.EqualTo(unknownResponse.GetProperty("message").GetString()));
            Assert.That(existingResponse.GetProperty("messageCode").GetString(), Is.EqualTo("Authentication.EmailInstructionsRequested"));
        }
    }

    /// <summary>Los cuatro canales de correo mantienen idéntica respuesta exista o no la cuenta.</summary>
    [TestCase("/api/auth/recover-password")]
    [TestCase("/api/auth/recover-password/code")]
    [TestCase("/api/auth/resend-confirmation")]
    [TestCase("/api/auth/resend-confirmation/code")]
    public async Task Requests_of_email_not_reveal_if_exists_the_account(string path)
    {
        var email = $"correo-{Guid.NewGuid():N}@ejemplo.pe";
        using var record = await _client.PostAsJsonAsync("/api/auth/sign-up", Record(email));
        using var existing = await _client.PostAsJsonAsync(path, new { email });
        using var unknown = await _client.PostAsJsonAsync(path, new { email = $"ausente-{Guid.NewGuid():N}@ejemplo.pe" });
        var existingResponse = await existing.Content.ReadFromJsonAsync<JsonElement>();
        var unknownResponse = await unknown.Content.ReadFromJsonAsync<JsonElement>();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(record.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            Assert.That(existing.StatusCode, Is.EqualTo(HttpStatusCode.Accepted));
            Assert.That(unknown.StatusCode, Is.EqualTo(HttpStatusCode.Accepted));
            Assert.That(existingResponse.ToString(), Is.EqualTo(unknownResponse.ToString()));
            Assert.That(existingResponse.GetProperty("messageCode").GetString(), Is.EqualTo("Authentication.EmailInstructionsRequested"));
        }
    }

    /// <summary>Un enlace público inexistente devuelve un mensaje neutro y su código tanto en la consulta como en el PDF.</summary>
    [TestCase("/api/public/documents/invalid-link")]
    [TestCase("/api/public/documents/invalid-link/pdf")]
    public async Task Link_shared_invalid_returns_error_cataloged(string path)
    {
        using var response = await _client.GetAsync(path);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
            Assert.That(body.GetProperty("messageCode").GetString(), Is.EqualTo("PublicApi.SharedDocumentUnavailable"));
            Assert.That(body.GetProperty("errorCode").GetString(), Is.EqualTo("404"));
        }
    }
    /// <summary>El mensaje de bloqueo dinámico conserva un código estable sin mostrar datos de la cuenta.</summary>
    [Test]
    public async Task Lock_temporary_includes_code_of_message()
    {
        var email = "bloqueo-mensajes@ejemplo.pe";
        using var record = await _client.PostAsJsonAsync("/api/auth/sign-up", Record(email));
        Assert.That(record.StatusCode, Is.EqualTo(HttpStatusCode.Created));

        HttpResponseMessage response = null;
        for (var attempt = 0; attempt < 11; attempt++)
        {
            response?.Dispose();
            response = await _client.PostAsJsonAsync("/api/auth/sign-in", new { email, password = "wrong-password" });
            if ((int)response.StatusCode == 423)
            {
                break;
            }
        }

        using (response)
        {
            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            using (Assert.EnterMultipleScope())
            {
                Assert.That((int)response.StatusCode, Is.EqualTo(423));
                Assert.That(body.GetProperty("messageCode").GetString(), Is.EqualTo("Authentication.AccountLocked"));
            }
        }
    }
    /// <summary>Un JSON inválido devuelve un error de formato catalogado sin copiar el contenido recibido.</summary>
    [Test]
    public async Task Model_http_invalid_returns_message_and_code_centralized()
    {
        using var content = new StringContent("{\"email\":", System.Text.Encoding.UTF8, "application/json");
        using var response = await _client.PostAsync("/api/auth/sign-up", content);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var codes = body.GetProperty("messageCodes").EnumerateObject().SelectMany(field => field.Value.EnumerateArray().Select(value => value.GetString())).ToArray();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(body.GetProperty("messageCode").GetString(), Is.EqualTo("Error.InvalidData"));
            Assert.That(codes, Does.Contain("Error.InvalidFieldValue"));
            Assert.That(body.ToString(), Does.Not.Contain("The JSON value"));
        }
    }
    /// <summary>El registro toma la duración configurada y el límite vigente del plan almacenado.</summary>
    [Test]
    public async Task Record_uses_the_catalog_and_the_duration_configured()
    {
        var dataBase = $"registro-configurado-{Guid.NewGuid()}";
        using var factory = new WebApplicationFactory<WebAPI.Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Test:DurationDays", "12");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                services.AddSeededInMemoryDatabase(dataBase);
            });
        });
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        SeedCatalog(factory);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var plan = await db.Plans.SingleAsync(p => p.Code == "TRIAL");
            plan.MaxMonthlyDocuments = 45;
            await db.SaveChangesAsync();
        }

        using var response = await client.PostAsJsonAsync("/api/auth/sign-up", Record("plan-configurado@ejemplo.pe"));
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        using var read = factory.Services.CreateScope();
        var context = read.ServiceProvider.GetRequiredService<AppDbContext>();
        var subscription = await context.Subscriptions.Include(x => x.Plan).SingleAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(subscription.Plan.Code, Is.EqualTo("TRIAL"));
            Assert.That(subscription.DocumentTestLimit, Is.EqualTo(45));
            Assert.That(subscription.TestEnd, Is.EqualTo(subscription.StartDate.AddDays(12)));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [OneTimeTearDown]
    public void TearDown()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="email">Valor de entrada 'email'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static object Record(string email)
    {
        return new
        {
            names = "Wilmer",
            paternalSurname = "Gomez",
            maternalSurname = "Prado",
            email,
            password = Password
        };
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Record_not_opens_session_and_the_start_explicit_allows_renew_and_close()
    {
        var record = await _client.PostAsJsonAsync("/api/auth/sign-up", Record("flujo@ejemplo.pe"));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(record.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            Assert.That(record.Headers.Contains("Set-Cookie"), Is.False, "Crear una cuenta no debe crear una sesión.");
        }

        var start = await _client.PostAsJsonAsync("/api/auth/sign-in", new
        {
            email = "flujo@ejemplo.pe",
            password = Password
        });
        var cookie = start.Headers.GetValues("Set-Cookie").Single();
        Assert.That(cookie, Does.StartWith("isp_session=").And.Contain("httponly").IgnoreCase.And.Contain("path=/api/auth").IgnoreCase);
        var session = await Json(start);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(session.TryGetProperty("refreshToken", out _), Is.False, "El token de refresco solo va en la cookie.");
            Assert.That(session.TryGetProperty("refreshToken", out _), Is.False);
            Assert.That(session.TryGetProperty("refreshTokenExpires", out _), Is.False);
            Assert.That(session.GetProperty("user").GetProperty("email").GetString(), Is.EqualTo("flujo@ejemplo.pe"));
        }

        using var companies = new HttpRequestMessage(HttpMethod.Get, "/api/companies");
        companies.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session.GetProperty("accessToken").GetString());
        var list = await _client.SendAsync(companies);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(list.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That((await Json(list)).GetProperty("total").GetInt32(), Is.Zero);
        }

        var renewed = await _client.PostAsync("/api/auth/renew", null);
        Assert.That(renewed.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var closing = await _client.PostAsync("/api/auth/sign-out", null);
        Assert.That(closing.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));

        var withoutSession = await _client.PostAsync("/api/auth/renew", null);
        Assert.That(withoutSession.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    /// <summary>El cierre revoca solo la sesión correspondiente aunque se permitan sesiones simultáneas.</summary>
    [Test]
    public async Task Close_session_invalid_the_token_still_with_sessions_multiple()
    {
        using var factory = TestFactory(new TestEmail(), ("Session:UniqueSession", "false"));
        using var first = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        using var second = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        SeedCatalog(factory);
        Assert.That((await first.PostAsJsonAsync("/api/auth/sign-up", Record("sesiones@ejemplo.pe"))).StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var firstToken = (await Json(await first.PostAsJsonAsync("/api/auth/sign-in", new { email = "sesiones@ejemplo.pe", password = Password }))).GetProperty("accessToken").GetString();
        var secondToken = (await Json(await second.PostAsJsonAsync("/api/auth/sign-in", new { email = "sesiones@ejemplo.pe", password = Password }))).GetProperty("accessToken").GetString();
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await GetWithToken(first, "/api/companies", firstToken)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That((await GetWithToken(second, "/api/companies", secondToken)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That((await first.PostAsync("/api/auth/sign-out", null)).StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        }

        using (Assert.EnterMultipleScope())
        {
            Assert.That((await GetWithToken(first, "/api/companies", firstToken)).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That((await GetWithToken(second, "/api/companies", secondToken)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        }

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var user = await db.Users.SingleAsync(x => x.Email == "sesiones@ejemplo.pe");
            user.Active = false;
            await db.SaveChangesAsync();
        }

        Assert.That((await GetWithToken(second, "/api/companies", secondToken)).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Start_session_and_errors_in_language_light()
    {
        await _client.PostAsJsonAsync("/api/auth/sign-up", Record("login@ejemplo.pe"));

        var correct = await _client.PostAsJsonAsync("/api/auth/sign-in", new
        {
            email = "LOGIN@ejemplo.pe",
            password = Password
        });
        var incorrect = await _client.PostAsJsonAsync("/api/auth/sign-in", new
        {
            email = "login@ejemplo.pe",
            password = "Otra2027"
        });
        var duplicate = await _client.PostAsJsonAsync("/api/auth/sign-up", Record("login@ejemplo.pe"));
        var invalid = await _client.PostAsJsonAsync("/api/auth/sign-up", new
        {
            names = "W",
            paternalSurname = "G",
            maternalSurname = "Prado",
            email = "not-an-email",
            password = "123"
        });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(correct.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(incorrect.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That((await Json(incorrect)).GetProperty("message").GetString(),
                Is.EqualTo("El correo o la contraseña no son correctos."));
            Assert.That(duplicate.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
            Assert.That(invalid.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            var errors = Errors(await Json(invalid));
            Assert.That(errors.TryGetProperty("email", out _) && errors.TryGetProperty("password", out _), Is.True);
        }
    }

    /// <summary>
    /// Confirma y recupera una cuenta por los endpoints anónimos sin revelar tokens ni depender de correo real.
    /// </summary>
    [Test]
    public async Task Confirmation_and_recovery_consume_links_of_a_only_use()
    {
        var testEmail = new TestEmail();
        var dataBase = $"correo-{Guid.NewGuid()}";
        using var factory = new WebApplicationFactory<WebAPI.Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Email:RequiresConfirmation", "true");
            builder.UseSetting("RateLimit:AuthenticationAttemptsPerWindow", "10000");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                services.RemoveAll<IEmailService>();
                services.AddSingleton<IEmailService>(testEmail);
                services.AddSeededInMemoryDatabase(dataBase);
            });
        });
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        var email = "enlaces@ejemplo.pe";
        SeedCatalog(factory);
        var record = await client.PostAsJsonAsync("/api/auth/sign-up", Record(email));
        var recordCode = testEmail.ConfirmationCode;
        var withoutConfirm = await client.PostAsJsonAsync("/api/auth/sign-in", new { email, password = Password });
        var requestLink = await client.PostAsJsonAsync("/api/auth/resend-confirmation", new { email });
        var confirm = await client.PostAsJsonAsync("/api/auth/confirm-email", new { token = testEmail.ConfirmationToken });
        var confirmOtherTime = await client.PostAsJsonAsync("/api/auth/confirm-email", new { token = testEmail.ConfirmationToken });
        var start = await client.PostAsJsonAsync("/api/auth/sign-in", new { email, password = Password });
        var previousToken = (await Json(start)).GetProperty("accessToken").GetString();
        var request = await client.PostAsJsonAsync("/api/auth/recover-password", new { email });
        var change = await client.PostAsJsonAsync("/api/auth/reset-password", new { token = testEmail.RecoveryToken, newPassword = "NuevaClave2027" });
        var revokedSession = await GetWithToken(client, "/api/companies", previousToken);
        var previous = await client.PostAsJsonAsync("/api/auth/sign-in", new { email, password = Password });
        var newItem = await client.PostAsJsonAsync("/api/auth/sign-in", new { email, password = "NuevaClave2027" });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(record.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            Assert.That(recordCode, Does.Match("^[0-9]{6}$"), "El registro envía el código de confirmación.");
            Assert.That(requestLink.StatusCode, Is.EqualTo(HttpStatusCode.Accepted));
            Assert.That(testEmail.ConfirmationToken, Is.Not.Empty);
            Assert.That(withoutConfirm.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
            Assert.That(confirm.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
            Assert.That(confirmOtherTime.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(start.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(request.StatusCode, Is.EqualTo(HttpStatusCode.Accepted));
            Assert.That(testEmail.RecoveryToken, Is.Not.Empty);
            Assert.That(change.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
            Assert.That(revokedSession.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That(previous.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That(newItem.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        }
    }

    /// <summary>
    /// Verificación en dos pasos de punta a punta: activar con el QR, iniciar sesión con desafío (202 sin cookie),
    /// entrar con un código de recuperación, recuperar la contraseña con código por correo y desactivar.
    /// </summary>
    [Test]
    public async Task Verification_in_two_steps_of_tip_to_tip()
    {
        var testEmail = new TestEmail();
        var dataBase = $"mfa-{Guid.NewGuid()}";
        using var factory = new WebApplicationFactory<WebAPI.Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("RateLimit:AuthenticationAttemptsPerWindow", "10000");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                services.RemoveAll<IEmailService>();
                services.AddSingleton<IEmailService>(testEmail);
                services.AddSeededInMemoryDatabase(dataBase);
            });
        });
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        var email = "mfa@ejemplo.pe";
        SeedCatalog(factory);
        await client.PostAsJsonAsync("/api/auth/sign-up", Record(email));
        var token = (await Json(await client.PostAsJsonAsync("/api/auth/sign-in", new { email, password = Password }))).GetProperty("accessToken").GetString();

        var start = await Json(await Send(client, "/api/my-profile/security/mfa/start", token, new { }));
        var secret = start.GetProperty("manualKey").GetString().Replace(" ", "");
        var confirm = await Send(client, "/api/my-profile/security/mfa/confirm", token,
            new { code = InvoiceSystemPE.Application.Authentication.Totp.CalculateCode(secret, DateTime.UtcNow) });
        var codes = (await Json(confirm)).GetProperty("codes").EnumerateArray().Select(c => c.GetString()).ToList();
        using var statusQuery = new HttpRequestMessage(HttpMethod.Get, "/api/my-profile/security");
        statusQuery.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var status = await Json(await client.SendAsync(statusQuery));

        var step1 = await client.PostAsJsonAsync("/api/auth/sign-in", new { email, password = Password });
        var challenge = await Json(step1);
        var incorrect = await client.PostAsJsonAsync("/api/auth/second-factor", new { challenge = challenge.GetProperty("challenge").GetGuid(), code = "AAAAA-AAAAA" });
        var step2 = await client.PostAsJsonAsync("/api/auth/second-factor", new { challenge = challenge.GetProperty("challenge").GetGuid(), code = codes[0] });
        var newToken = (await Json(step2)).GetProperty("accessToken").GetString();

        var requestCode = await client.PostAsJsonAsync("/api/auth/recover-password/code", new { email });
        var reset = await client.PostAsJsonAsync("/api/auth/reset-password/code", new { email, code = testEmail.RecoveryCode, newPassword = "NuevaClave2027" });
        var withNewPassword = await Json(await client.PostAsJsonAsync("/api/auth/sign-in", new { email, password = "NuevaClave2027" }));
        var finalSession = await Json(await client.PostAsJsonAsync("/api/auth/second-factor", new { challenge = withNewPassword.GetProperty("challenge").GetGuid(), code = codes[1] }));
        var deactivate = await Send(client, "/api/my-profile/security/mfa/deactivate", finalSession.GetProperty("accessToken").GetString(),
            new { currentPassword = "NuevaClave2027", code = codes[2] });
        var withoutMfa = await client.PostAsJsonAsync("/api/auth/sign-in", new { email, password = "NuevaClave2027" });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(start.GetProperty("uriOtpauth").GetString(), Does.StartWith("otpauth://totp/"));
            Assert.That(start.GetProperty("qrPng").GetString(), Does.StartWith("data:image/png;base64,iVBOR"));
            Assert.That(confirm.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(codes, Has.Count.EqualTo(10));
            Assert.That(status.GetProperty("mfaEnabled").GetBoolean(), Is.True);
            Assert.That(step1.StatusCode, Is.EqualTo(HttpStatusCode.Accepted));
            Assert.That(step1.Headers.Contains("Set-Cookie"), Is.False, "La contraseña sola no abre sesión.");
            Assert.That(challenge.GetProperty("requiresSecondFactor").GetBoolean(), Is.True);
            Assert.That(challenge.TryGetProperty("accessToken", out _), Is.False);
            Assert.That(incorrect.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That(step2.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(step2.Headers.Contains("Set-Cookie"), Is.True);
            Assert.That(newToken, Is.Not.Empty);
            Assert.That(requestCode.StatusCode, Is.EqualTo(HttpStatusCode.Accepted));
            Assert.That(reset.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
            Assert.That(withNewPassword.GetProperty("requiresSecondFactor").GetBoolean(), Is.True, "Recuperar la contraseña no apaga la verificación en dos pasos.");
            Assert.That(deactivate.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
            Assert.That(withoutMfa.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        }
    }

    /// <summary>
    /// Confirmar el correo con el código de 6 dígitos (alternativa al enlace) y ver la actividad de la cuenta.
    /// </summary>
    [Test]
    public async Task Confirm_the_email_with_code_and_view_the_activity()
    {
        var testEmail = new TestEmail();
        using var factory = TestFactory(testEmail, ("Email:RequiresConfirmation", "true"));
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        var email = "codigo@ejemplo.pe";
        SeedCatalog(factory);
        await client.PostAsJsonAsync("/api/auth/sign-up", Record(email));

        var withoutConfirm = await client.PostAsJsonAsync("/api/auth/sign-in", new { email, password = Password });
        var request = await client.PostAsJsonAsync("/api/auth/resend-confirmation/code", new { email });
        var wrong = await client.PostAsJsonAsync("/api/auth/confirm-email/code", new { email, code = testEmail.ConfirmationCode == "000000" ? "111111" : "000000" });
        var confirm = await client.PostAsJsonAsync("/api/auth/confirm-email/code", new { email, code = testEmail.ConfirmationCode });
        var start = await client.PostAsJsonAsync("/api/auth/sign-in", new { email, password = Password });
        var token = (await Json(start)).GetProperty("accessToken").GetString();
        var activity = await GetWithToken(client, "/api/my-profile/security/activity", token);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(withoutConfirm.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
            Assert.That(ErrorCode(await Json(withoutConfirm)), Is.EqualTo("email-not-confirmed"));
            Assert.That(request.StatusCode, Is.EqualTo(HttpStatusCode.Accepted));
            Assert.That(wrong.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(confirm.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
            Assert.That(start.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(activity.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That((await Json(activity)).EnumerateArray().Select(e => e.GetProperty("action").GetString()),
                Does.Contain("account.confirmed-email").And.Contain("account.started-session"));
        }
    }

    /// <summary>Código del error: <c>errorCode</c> si la respuesta va envuelta, o la extensión <c>codigo</c> del ProblemDetails.</summary>
    private static string ErrorCode(JsonElement response)
    {
        return response.TryGetProperty("errorCode", out var code) ? code.GetString() : response.GetProperty("code").GetString();
    }

    /// <summary>API en memoria con un correo de prueba y opciones propias.</summary>
    private static WebApplicationFactory<WebAPI.Program> TestFactory(TestEmail testEmail, params (string Password, string Value)[] options)
    {
        var dataBase = $"auth-{Guid.NewGuid()}";
        return new WebApplicationFactory<WebAPI.Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("RateLimit:AuthenticationAttemptsPerWindow", "10000");
            foreach (var (password, value) in options)
            {
                builder.UseSetting(password, value);
            }

            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                services.RemoveAll<IEmailService>();
                services.AddSingleton<IEmailService>(testEmail);
                services.AddSeededInMemoryDatabase(dataBase);
            });
        });
    }

    /// <summary>GET con token de acceso.</summary>
    private static async Task<HttpResponseMessage> GetWithToken(HttpClient client, string path, string token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return await client.SendAsync(request);
    }

    /// <summary>POST con token de acceso.</summary>
    private static async Task<HttpResponseMessage> Send(HttpClient client, string path, string token, object body)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = JsonContent.Create(body) };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return await client.SendAsync(request);
    }

    /// <summary>
    /// Limita las solicitudes anónimas de recuperación para impedir abuso y enumeración de cuentas.
    /// </summary>
    [Test]
    public async Task Recover_password_limits_the_requests_anonymous()
    {
        var dataBase = $"limite-correo-{Guid.NewGuid()}";
        using var factory = new WebApplicationFactory<WebAPI.Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("RateLimit:GeneralRequestsPerWindow", "10000");
            builder.UseSetting("RateLimit:AuthenticationAttemptsPerWindow", "1");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                services.AddSeededInMemoryDatabase(dataBase);
            });
        });
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

        var first = await client.PostAsJsonAsync("/api/auth/recover-password", new { email = "nadie@ejemplo.pe" });
        var second = await client.PostAsJsonAsync("/api/auth/recover-password", new { email = "nadie@ejemplo.pe" });
        using var limit = JsonDocument.Parse(await second.Content.ReadAsStringAsync());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(first.StatusCode, Is.EqualTo(HttpStatusCode.Accepted));
            Assert.That(second.StatusCode, Is.EqualTo(HttpStatusCode.TooManyRequests));
            Assert.That(limit.RootElement.GetProperty("status").GetBoolean(), Is.False);
            Assert.That(limit.RootElement.GetProperty("errorCode").GetString(), Is.EqualTo("429"));
            Assert.That(limit.RootElement.GetProperty("value").ValueKind, Is.EqualTo(JsonValueKind.Null));
        }
    }

    /// <summary>
    /// Devuelve la misma aceptación aunque el correo no exista para no revelar qué cuentas están registradas.
    /// </summary>
    [Test]
    public async Task Recover_password_not_reveals_if_the_email_is_registered()
    {
        var registeredEmail = "existente@ejemplo.pe";
        await _client.PostAsJsonAsync("/api/auth/sign-up", Record(registeredEmail));

        var existing = await _client.PostAsJsonAsync("/api/auth/recover-password", new { email = registeredEmail });
        var nonexistent = await _client.PostAsJsonAsync("/api/auth/recover-password", new { email = "ausente@ejemplo.pe" });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(existing.StatusCode, Is.EqualTo(HttpStatusCode.Accepted));
            Assert.That(nonexistent.StatusCode, Is.EqualTo(HttpStatusCode.Accepted));
            Assert.That(existing.Content.Headers.ContentLength, Is.EqualTo(nonexistent.Content.Headers.ContentLength));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task The_companies_require_session()
    {
        var response = await _client.GetAsync("/api/companies");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task The_catalogs_require_session_by_the_policy_global()
    {
        var response = await _client.GetAsync("/api/catalogs/01");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Start_session_in_other_browser_closes_the_session_of_first()
    {
        await _client.PostAsJsonAsync("/api/auth/sign-up", Record("unica@ejemplo.pe"));
        var first = await _client.PostAsJsonAsync("/api/auth/sign-in", new
        {
            email = "unica@ejemplo.pe",
            password = Password
        });
        var firstToken = (await Json(first)).GetProperty("accessToken").GetString();

        // Otro navegador: otro cliente, con sus propias cookies.
        using var otherBrowser = _factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        var second = await otherBrowser.PostAsJsonAsync("/api/auth/sign-in", new
        {
            email = "unica@ejemplo.pe",
            password = Password
        });
        var secondToken = (await Json(second)).GetProperty("accessToken").GetString();

        var withFirst = await GetWithToken("/api/companies", firstToken);
        var withSecond = await GetWithToken("/api/companies", secondToken);
        var renewFirst = await _client.PostAsync("/api/auth/renew", null);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(withFirst.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That((await Json(withFirst)).GetProperty("errorCode").GetString(), Is.EqualTo("session-replaced"));
            Assert.That(withSecond.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(renewFirst.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That((await Json(renewFirst)).GetProperty("errorCode").GetString(), Is.EqualTo("session-replaced"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task If_the_company_of_the_screen_not_is_the_of_the_session_not_runs_nothing()
    {
        using var browser = _factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        await browser.PostAsJsonAsync("/api/auth/sign-up", Record("pestanas@ejemplo.pe"));
        var start = await browser.PostAsJsonAsync("/api/auth/sign-in", new
        {
            email = "pestanas@ejemplo.pe",
            password = Password
        });
        var token = (await Json(start)).GetProperty("accessToken").GetString();

        var withoutCompany = await GetWithToken("/api/companies", token, companyInScreen: string.Empty);
        var otherCompany = await GetWithToken("/api/companies", token, companyInScreen: Guid.NewGuid().ToString());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(withoutCompany.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(otherCompany.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
            Assert.That((await Json(otherCompany)).GetProperty("errorCode").GetString(), Is.EqualTo("company-changed"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="path">Valor de entrada 'path'.</param>
    /// <param name="token">Valor de entrada 'token'.</param>
    /// <param name="companyInScreen">Valor de entrada 'companyInScreen'.</param>
    /// <returns>El resultado de la operación.</returns>
    private async Task<HttpResponseMessage> GetWithToken(string path, string token, string companyInScreen = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (companyInScreen is not null)
        {
            request.Headers.TryAddWithoutValidation("X-Company", companyInScreen);
        }

        return await _client.SendAsync(request);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="response">Valor de entrada 'response'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static async Task<JsonElement> Json(HttpResponseMessage response)
    {
        var content = await response.Content.ReadFromJsonAsync<JsonElement>();

        return content.TryGetProperty("status", out var status) && status.ValueKind is JsonValueKind.True && content.TryGetProperty("value", out var value)
            ? value
            : content;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="response">Valor de entrada 'response'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static JsonElement Errors(JsonElement response)
    {
        return response.TryGetProperty("metadata", out var metadata)
        ? metadata
        : response.GetProperty("errors");
    }

    /// <summary>Proveedor aislado para capturar los tokens y códigos de la prueba HTTP.</summary>
    private sealed class TestEmail : IEmailService
    {
        /// <summary>Hay proveedor de correo para enviar invitaciones.</summary>
        public bool Available => true;

        /// <summary>Mensajes enviados.</summary>
        public List<EmailMessage> Sent { get; } = [];

        /// <summary>Último token de confirmación enviado.</summary>
        public string ConfirmationToken => Sent.OfType<ConfirmationEmail>().LastOrDefault()?.Token;

        /// <summary>Último token de recuperación enviado.</summary>
        public string RecoveryToken => Sent.OfType<PasswordResetEmail>().LastOrDefault()?.Token;

        /// <summary>Último código corto de recuperación enviado.</summary>
        public string RecoveryCode => Sent.OfType<CodeEmail>().LastOrDefault(c => c.Purpose == VerificationCodePurpose.PasswordRecovery)?.Code;

        /// <summary>Último código para confirmar el correo.</summary>
        public string ConfirmationCode => Sent.OfType<CodeEmail>().LastOrDefault(c => c.Purpose == VerificationCodePurpose.EmailConfirmation)?.Code;

        /// <summary>Arma el mensaje con su plantilla y lo entrega.</summary>
        /// <param name="message">Mensaje a enviar; su tipo decide la plantilla.</param>
        /// <param name="cancellationToken">Cancela la operación.</param>
        /// <returns>Una tarea que termina al entregar el mensaje al medio de envío.</returns>
        public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
        {
            lock (Sent)
            {
                Sent.Add(message);
            }

            return Task.CompletedTask;
        }
    }
}