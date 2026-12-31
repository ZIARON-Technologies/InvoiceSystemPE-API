using InvoiceSystemPE.Application.Companies;
using InvoiceSystemPE.Application.Subscriptions;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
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
/// Recorrido completo con la API en memoria: registrar una empresa, editarla, registrar clientes, crear un
/// perfil, dar acceso a otra persona con contraseña temporal y comprobar que sus permisos se respetan.
/// </summary>
[TestFixture]
public class CompaniesAndSecurityTests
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
    /// Campos obligatorios al registrar una empresa.
    /// </summary>
    private static readonly string[] CompanyRequiredFields = ["ruc", "legalName", "address", "ubigeo"];

    /// <summary>
    /// Permisos del perfil de prueba "Caja".
    /// </summary>
    private static readonly string[] BoxPermissions = ["customers.view"];

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [OneTimeSetUp]
    public void SetUp()
    {
        var dataBase = $"empresas-{Guid.NewGuid()}";
        _factory = new WebApplicationFactory<WebAPI.Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                services.AddSeededInMemoryDatabase(dataBase);
            });
        });

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Plans.Add(new SubscriptionPlan { Id = 1, Code = "TRIAL", Name = "Prueba", Description = "Plan de pruebas.", MaxCompanies = 1, MaxUsers = 2, MaxMonthlyDocuments = 50, AllowsApi = true });
        db.Ubigeos.Add(new Ubigeo { Code = "150122", Department = "LIMA", Province = "LIMA", District = "MIRAFLORES" });
        db.SaveChanges();
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [OneTimeTearDown]
    public void TearDown()
    {
        _factory.Dispose();
    }

    /// <summary>Una persona invitada sin cuenta propia recibe la prueba configurada al crearla.</summary>
    [Test]
    public async Task User_invited_creates_account_own_with_test()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = new AppUser { Email = "invitado-cuenta@ejemplo.pe", Names = "Persona", PaternalSurname = "Invitada", MaternalSurname = "Prueba", PasswordHash = "fake-hash", Active = true };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        var service = scope.ServiceProvider.GetRequiredService<ICompanyService>();

        var result = await service.RegisterAsync(user.PublicId, new CompanyData("20131312955", "Empresa propia", null, "Av. Prueba 123", null, "150122", null, null));

        Assert.That(result.Status, Is.True, result.Message);
        var account = await db.Accounts.Include(x => x.Subscriptions).SingleAsync(x => x.Users.Any(u => u.UserId == user.Id && u.IsOwner));
        var test = account.Subscriptions.Single();
        var company = await db.Companies.IgnoreQueryFilters().SingleAsync(x => x.PublicId == result.Value.PublicId);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(test.Status, Is.EqualTo(SubscriptionStatus.Test));
            Assert.That(test.TestEnd.Value - test.StartDate, Is.EqualTo(TimeSpan.FromDays(30)));
            Assert.That(test.DocumentTestLimit, Is.EqualTo(50));
            Assert.That((await scope.ServiceProvider.GetRequiredService<ISubscriptionService>().CanUseApiAsync(company.Id)).Status, Is.False);
        }
    }

    /// <summary>
    /// Cliente HTTP con su propio almacén de cookies (un navegador por persona).
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    private HttpClient Browser()
    {
        return _factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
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

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="client">Datos del cliente que realiza la solicitud.</param>
    /// <param name="session">Valor de entrada 'session'.</param>
    private static void WithToken(HttpClient client, JsonElement session)
    {
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.GetProperty("accessToken").GetString());
    }

    /// <summary>
    /// Inicia sesión con una cuenta que ya fue creada.
    /// </summary>
    /// <param name="client">Navegador que iniciará sesión.</param>
    /// <param name="email">Correo de la cuenta.</param>
    /// <returns>La sesión iniciada.</returns>
    private static async Task<JsonElement> SignIn(HttpClient client, string email)
    {
        var response = await client.PostAsJsonAsync("/api/auth/sign-in", new
        {
            email,
            password = Password
        });

        return await Json(response);
    }

    /// <summary>El token pierde los permisos revocados y el acceso al desactivar la empresa.</summary>
    [Test]
    public async Task Company_deactivated_not_allows_use_the_token_previous()
    {
        using var client = Browser();
        var userRecord = await client.PostAsJsonAsync("/api/auth/sign-up", new { names = "Ana", paternalSurname = "Torres", maternalSurname = "Prado", email = "desactivacion@ejemplo.pe", password = Password });
        Assert.That(userRecord.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        WithToken(client, await SignIn(client, "desactivacion@ejemplo.pe"));
        var record = await client.PostAsJsonAsync("/api/companies", new { ruc = "20131312955", legalName = "Empresa de prueba", address = "Av. Prueba 123", ubigeo = "150122" });
        Assert.That(record.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var companyId = (await Json(record)).GetProperty("publicId").GetGuid();
        WithToken(client, await Json(await client.PostAsJsonAsync("/api/auth/company", new { publicId = companyId })));
        Assert.That((await client.GetAsync("/api/customers")).StatusCode, Is.EqualTo(HttpStatusCode.OK));

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var company = await db.Companies.SingleAsync(x => x.PublicId == companyId);
            var access = await db.UserCompanies.IgnoreQueryFilters().Include(x => x.Role).ThenInclude(x => x.Permissions).SingleAsync(x => x.CompanyId == company.Id);
            access.Role.IsAdmin = false;
            db.RemoveRange(access.Role.Permissions);
            await db.SaveChangesAsync();
        }

        Assert.That((await client.GetAsync("/api/customers")).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var company = await db.Companies.SingleAsync(x => x.PublicId == companyId);
            company.Active = false;
            await db.SaveChangesAsync();
        }

        Assert.That((await client.GetAsync("/api/customers")).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var company = await db.Companies.Include(x => x.Account).SingleAsync(x => x.PublicId == companyId);
            company.Active = true;
            company.Account.Active = false;
            var access = await db.UserCompanies.IgnoreQueryFilters().Include(x => x.Role).SingleAsync(x => x.CompanyId == company.Id);
            access.Role.IsAdmin = true;
            await db.SaveChangesAsync();
        }

        Assert.That((await client.GetAsync("/api/customers")).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Company_customers_roles_and_users()
    {
        // 1. La dueña se registra y registra su empresa.
        using var owner = Browser();
        await owner.PostAsJsonAsync("/api/auth/sign-up",
            new
            {
                names = "Rosa",
                paternalSurname = "Torres",
                maternalSurname = "Prado",
                email = "rosa@ejemplo.pe",
                password = Password
            });
        var session = await SignIn(owner, "rosa@ejemplo.pe");
        WithToken(owner, session);

        var withoutCompany = await owner.GetAsync("/api/customers");
        Assert.That(withoutCompany.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden), "Sin empresa activa no hay clientes.");

        var invalid = await owner.PostAsJsonAsync("/api/companies", new
        {
            ruc = "20131312956",
            legalName = "",
            address = "",
            ubigeo = "999999"
        });
        Assert.That(invalid.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        var invalidResponse = await Json(invalid);
        var errors = Errors(invalidResponse);
        var codes = invalidResponse.GetProperty("messageCodes");
        using (Assert.EnterMultipleScope())
        {
            Assert.That(CompanyRequiredFields.All(c => errors.TryGetProperty(c, out _)), Is.True);
            Assert.That(codes.GetProperty("ruc")[0].GetString(), Is.EqualTo("CompanyValidation.InvalidRucChecksum"));
            Assert.That(codes.GetProperty("legalName")[0].GetString(), Is.EqualTo("CompanyAndVoucher.RequiredLegalName"));
            Assert.That(codes.GetProperty("address")[0].GetString(), Is.EqualTo("CompanyAndVoucher.RequiredAddress"));
        }

        var record = await owner.PostAsJsonAsync("/api/companies", new
        {
            ruc = "20131312955",
            legalName = "  Pollería   El Buen Sabor S.A.C. ",
            address = "Av. Larco 123",
            ubigeo = "150122"
        });
        var envelope = await record.Content.ReadFromJsonAsync<JsonElement>();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(record.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            Assert.That(envelope.GetProperty("message").GetString(), Is.EqualTo("Empresa registrada correctamente."));
            Assert.That(envelope.GetProperty("messageCode").GetString(), Is.EqualTo("Operations.CompanyCreated"));
        }

        var company = envelope.GetProperty("value");
        using (Assert.EnterMultipleScope())
        {
            Assert.That(company.GetProperty("legalName").GetString(), Is.EqualTo("Pollería El Buen Sabor S.A.C."));
            Assert.That(company.GetProperty("district").GetString(), Is.EqualTo("MIRAFLORES"));
        }

        var duplicate = await owner.PostAsJsonAsync("/api/companies", new
        {
            ruc = "20131312955",
            legalName = "Otra",
            address = "X",
            ubigeo = "150122"
        });
        var duplicateError = await duplicate.Content.ReadFromJsonAsync<JsonElement>();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(duplicate.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
            Assert.That(duplicateError.GetProperty("errorCode").GetString(), Is.EqualTo("409"));
            Assert.That(duplicateError.GetProperty("messageCode").GetString(), Is.EqualTo("BusinessErrors.Conflict016"));
        }

        // 2. Pasa a trabajar con la empresa: el token trae su perfil y todos los permisos.
        session = await Json(await owner.PostAsJsonAsync("/api/auth/company", new
        {
            publicId = company.GetProperty("publicId").GetGuid()
        }));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(session.GetProperty("company").GetProperty("role").GetString(), Is.EqualTo("Administrador"));
            Assert.That(session.GetProperty("company").GetProperty("permissions").EnumerateArray().Select(p => p.GetString()), Does.Contain("security.manage"));
        }
        WithToken(owner, session);

        using (var invalidDocument = await owner.GetAsync("/api/customers/query?documentType=9&number=123"))
        {
            var documentDetail = await Json(invalidDocument);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(invalidDocument.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
                Assert.That(documentDetail.GetProperty("messageCode").GetString(), Is.EqualTo("Error.InvalidData"));
                Assert.That(documentDetail.GetProperty("messageCodes").GetProperty("documentType")[0].GetString(), Is.EqualTo("Customer.ChooseDocumentType"));
            }
        }
        using (var anonymous = Browser())
        {
            Assert.That((await anonymous.GetAsync("/api/settings/plan/payment-methods")).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        }

        using (var methods = await owner.GetAsync("/api/settings/plan/payment-methods"))
        {
            Assert.That(methods.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            var settings = await Json(methods);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(settings.GetProperty("configuredTestCheckout").GetBoolean(), Is.False);
                Assert.That(settings.GetProperty("configuredTestCharge").GetBoolean(), Is.False);
                Assert.That(settings.GetProperty("configuredTransfer").GetBoolean(), Is.False);
            }
        }

        using (var transfer = await owner.GetAsync("/api/settings/plan/transfer"))
        {
            Assert.That(transfer.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            var transferData = await Json(transfer);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(transferData.GetProperty("configured").GetBoolean(), Is.False);
                Assert.That(transferData.GetProperty("accounts").GetArrayLength(), Is.Zero);
            }
        }

        var edited = await owner.PutAsJsonAsync("/api/companies/current", new
        {
            legalName = "Pollería El Buen Sabor S.A.C.",
            tradeName = "El Buen Sabor",
            address = "Av. Larco 456",
            ubigeo = "150122",
            email = "Ventas@BuenSabor.pe"
        });
        using (Assert.EnterMultipleScope())
        {
            Assert.That(edited.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That((await Json(edited)).GetProperty("email").GetString(), Is.EqualTo("ventas@buensabor.pe"));
        }

        // 3. Clientes.
        var client = await owner.PostAsJsonAsync("/api/customers", new
        {
            documentType = "6",
            documentNumber = "20131312955",
            name = "Cliente Uno S.A.C."
        });
        var customerResponse = await client.Content.ReadFromJsonAsync<JsonElement>();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(client.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            Assert.That(customerResponse.GetProperty("message").GetString(), Is.EqualTo(InvoiceSystemPE.Common.AppResponseMessages.Operations.CustomerCreated));
            Assert.That(customerResponse.GetProperty("messageCode").GetString(), Is.EqualTo(InvoiceSystemPE.Common.AppResponseCodes.Messages.Operations.CustomerCreated));
        }
        var repeated = await owner.PostAsJsonAsync("/api/customers", new
        {
            documentType = "6",
            documentNumber = "20131312955",
            name = "Otro"
        });
        Assert.That(repeated.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        var badDni = await owner.PostAsJsonAsync("/api/customers", new
        {
            documentType = "1",
            documentNumber = "123",
            name = "Juan"
        });
        var invalidDni = await Json(badDni);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(Errors(invalidDni).GetProperty("documentNumber")[0].GetString(), Is.EqualTo("El DNI debe tener 8 dígitos."));
            Assert.That(invalidDni.GetProperty("messageCodes").GetProperty("documentNumber")[0].GetString(), Is.EqualTo("CustomerValidation.DniLength"));
        }
        await owner.PostAsJsonAsync("/api/customers", new
        {
            documentType = "1",
            documentNumber = "45678901",
            name = "Ana Quispe"
        });
        var list = await Json(await owner.GetAsync("/api/customers"));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(list.GetProperty("total").GetInt32(), Is.EqualTo(2));
            Assert.That(list.GetProperty("items")[0].GetProperty("name").GetString(), Is.EqualTo("Ana Quispe"));
        }

        // 4. Perfiles: los tres predefinidos y uno nuevo. Crear perfiles y dar accesos es crítico: pide volver a
        // confirmar la contraseña (403 reauthentication-required) y luego funciona con el token nuevo.
        var roles = await Json(await owner.GetAsync("/api/security/roles"));
        var withoutConfirm = await owner.PostAsJsonAsync("/api/security/roles", new { name = "Caja", permissions = BoxPermissions });
        using (Assert.EnterMultipleScope())
        {
            Assert.That(withoutConfirm.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
            var reauthenticationResponse = await Json(withoutConfirm);
            Assert.That(reauthenticationResponse.GetProperty("errorCode").GetString(), Is.EqualTo("reauthentication-required"));
            Assert.That(reauthenticationResponse.GetProperty("metadata").GetProperty("requiresCode").GetBoolean(), Is.False);
        }
        var badPassword = await owner.PostAsJsonAsync("/api/my-profile/security/reauthenticate", new { password = "otra" });
        var badPasswordDetail = await Json(badPassword);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(badPassword.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest), "Una contraseña errada no cierra la sesión (no es 401).");
            Assert.That(badPasswordDetail.GetProperty("messageCode").GetString(), Is.EqualTo("Error.InvalidData"));
            Assert.That(badPasswordDetail.GetProperty("messageCodes").GetProperty("password")[0].GetString(), Is.EqualTo("ControllerValidation.Message004"));
        }
        WithToken(owner, await Json(await owner.PostAsJsonAsync("/api/my-profile/security/reauthenticate", new { password = Password })));
        Assert.That(roles.EnumerateArray().Select(p => p.GetProperty("name").GetString()), Is.EquivalentTo(["Administrador", "Vendedor", "Supervisor", "Contador", "Solo lectura"]));
        var box = await owner.PostAsJsonAsync("/api/security/roles", new
        {
            name = "Caja",
            permissions = BoxPermissions
        });
        Assert.That(box.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var idBox = (await Json(box)).GetProperty("publicId").GetGuid();
        var admin = roles[0].GetProperty("publicId").GetGuid();
        Assert.That((await owner.PutAsJsonAsync($"/api/security/roles/{admin}", new
        {
            name = "Jefe",
            permissions = BoxPermissions
        })).StatusCode,
            Is.EqualTo(HttpStatusCode.Forbidden), "El perfil Administrador no se modifica.");

        // 5. Da acceso a una persona sin cuenta: se crea con contraseña temporal.
        var added = await owner.PostAsJsonAsync("/api/security/users", new
        {
            email = "luis@ejemplo.pe",
            names = "Luis",
            paternalSurname = "Ramos",
            maternalSurname = "Prado",
            publicIdRole = idBox
        });
        Assert.That(added.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var newItem = await Json(added);
        var temporaryPassword = newItem.GetProperty("temporaryPassword").GetString();
        var luisId = newItem.GetProperty("user").GetProperty("publicId").GetGuid();

        var sameYo = (await Json(await owner.GetAsync("/api/security/users"))).EnumerateArray().Single(u => u.GetProperty("isSameYou").GetBoolean());
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await owner.DeleteAsync($"/api/security/users/{sameYo.GetProperty("publicId").GetGuid()}")).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
            Assert.That((await owner.DeleteAsync($"/api/security/roles/{idBox}")).StatusCode, Is.EqualTo(HttpStatusCode.Conflict), "El perfil está en uso.");
        }

        // 6. Luis entra con la temporal: solo puede cambiarla.
        using var luis = Browser();
        var luiSession = await Json(await luis.PostAsJsonAsync("/api/auth/sign-in", new
        {
            email = "luis@ejemplo.pe",
            password = temporaryPassword
        }));
        Assert.That(luiSession.GetProperty("user").GetProperty("mustChangePassword").GetBoolean(), Is.True);
        WithToken(luis, luiSession);
        Assert.That((await luis.GetAsync("/api/customers")).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));

        var change = await luis.PostAsJsonAsync("/api/auth/change-password", new
        {
            currentPassword = temporaryPassword,
            newPassword = "Luis2027Caja"
        });
        Assert.That(change.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        luiSession = await Json(await luis.PostAsync("/api/auth/renew", null));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(luiSession.GetProperty("user").GetProperty("mustChangePassword").GetBoolean(), Is.False);
            Assert.That(luiSession.GetProperty("company").GetProperty("role").GetString(), Is.EqualTo("Caja"));
        }
        WithToken(luis, luiSession);

        using (Assert.EnterMultipleScope())
        {
            // 7. Con el perfil Caja ve clientes, pero no los edita ni administra la seguridad.
            Assert.That((await luis.GetAsync("/api/customers")).StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That((await luis.PostAsJsonAsync("/api/customers", new
            {
                documentType = "1",
                documentNumber = "11111111",
                name = "X"
            })).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
            Assert.That((await luis.GetAsync("/api/security/users")).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        }

        // 8. Mi perfil.
        var role = await luis.PutAsJsonAsync("/api/my-profile", new
        {
            names = "Luis Alberto",
            paternalSurname = "Ramos",
            maternalSurname = "Prado",
            phone = "987 654 321"
        });
        Assert.That((await Json(role)).GetProperty("phone").GetString(), Is.EqualTo("987 654 321"));

        // 9. La dueña restablece el acceso de Luis (perdió su contraseña): contraseña temporal nueva y sesiones cerradas.
        var reset = await owner.PostAsync($"/api/security/users/{luisId}/reset-access", null);
        Assert.That(reset.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var newTemporary = (await Json(reset)).GetProperty("temporaryPassword").GetString();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(newTemporary, Is.Not.EqualTo(temporaryPassword).And.Not.Empty);
            Assert.That((await luis.PostAsync("/api/auth/renew", null)).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized), "Sus sesiones se cerraron.");
        }
        var sameResetYo = await owner.PostAsync($"/api/security/users/{sameYo.GetProperty("publicId").GetGuid()}/reset-access", null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(sameResetYo.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));

            // 10. La dueña le quita el acceso (baja lógica): desaparece de la lista y volver a darle acceso lo reactiva.
            Assert.That((await owner.DeleteAsync($"/api/security/users/{luisId}")).StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        }
        var afterVoiding = (await Json(await owner.GetAsync("/api/security/users"))).EnumerateArray().Select(u => u.GetProperty("publicId").GetGuid()).ToList();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(afterVoiding, Does.Not.Contain(luisId));
            Assert.That((await owner.DeleteAsync($"/api/security/roles/{idBox}")).StatusCode, Is.EqualTo(HttpStatusCode.Conflict),
                "Un perfil con accesos históricos no se elimina para conservar los vínculos.");
        }
        var reactivated = await owner.PostAsJsonAsync("/api/security/users", new
        {
            email = "luis@ejemplo.pe",
            publicIdRole = admin
        });
        using (Assert.EnterMultipleScope())
        {
            Assert.That(reactivated.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            Assert.That((await Json(reactivated)).GetProperty("user").GetProperty("publicId").GetGuid(), Is.EqualTo(luisId));
        }
    }
}