using InvoiceSystemPE.Application.Authentication;
using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Security;
using InvoiceSystemPE.UnitTests.TestDoubles;

namespace InvoiceSystemPE.UnitTests.Authentication;

/// <summary>
/// Pruebas de authentication service.
/// </summary>
[TestFixture]
public class AuthenticationServiceTests
{

    /// <summary>
    /// Almacena el estado asociado a Navegador.
    /// </summary>
    private static readonly SessionClient Browser = new("127.0.0.1", "Pruebas");

    /// <summary>
    /// Define el valor constante Clave.
    /// </summary>
    private const string Password = "Factura2027";

    /// <summary>
    /// Almacena el estado asociado a _reloj.
    /// </summary>
    private FixedClock _clock;

    /// <summary>
    /// Almacena el estado asociado a _repo.
    /// </summary>
    private InMemoryRepository _repo;

    /// <summary>
    /// Almacena el estado asociado a _emisor.
    /// </summary>
    private FakeTokenIssuer _issuer;

    private FakeEmail _email;

    /// <summary>Desafíos MFA y códigos en memoria.</summary>
    private InMemorySecurity _security;

    /// <summary>
    /// Almacena el estado asociado a _servicio.
    /// </summary>
    private AuthenticationService _service;
    /// <summary>
    /// Perfiles que se crean con una cuenta nueva.
    /// </summary>
    private static readonly string[] InitialRoles = ["Administrador", "Vendedor", "Supervisor", "Contador", "Solo lectura"];

    /// <summary>
    /// Campos obligatorios del registro.
    /// </summary>
    private static readonly string[] RecordRequiredFields = ["names", "paternalSurname", "maternalSurname", "email", "password"];

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [SetUp]
    public void SetUp()
    {
        _clock = new FixedClock(new DateTime(2027, 1, 15, 14, 0, 0, DateTimeKind.Utc));
        _repo = new InMemoryRepository();
        _issuer = new FakeTokenIssuer(_clock);
        _email = new FakeEmail();
        _security = new InMemorySecurity();
        _service = TestFactory.Authentication(_repo, _issuer, _email, _security, new EmailOptions(), Mfa(), AccountSecurity(), new UserSessionOptions { RefreshDays = 7, UniqueSession = true }, _clock);
    }

    /// <summary>El registro utiliza los parámetros configurados y el cupo del catálogo.</summary>
    [Test]
    public async Task Record_uses_plan_and_duration_configured()
    {
        var catalog = new InMemoryTestPlans { Plans = [new SubscriptionPlan { Id = 17, Code = "DEMO", Active = true, MaxMonthlyDocuments = 45 }] };
        var service = TestFactory.Authentication(_repo, _issuer, _email, _security, new EmailOptions(), Mfa(), AccountSecurity(), new UserSessionOptions(), _clock, testOptions: new TestOptions { PlanCode = "DEMO", DurationDays = 12 }, plans: catalog);
        var result = await service.RegisterAsync(new SignUpCommand("Wilmer", "Gomez", "Prado", "demo@ejemplo.pe", Password));
        var test = _repo.Accounts.Single().Subscriptions.Single();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Status, Is.True);
            Assert.That(test.PlanId, Is.EqualTo(17));
            Assert.That(test.DocumentTestLimit, Is.EqualTo(45));
            Assert.That(test.TestEnd, Is.EqualTo(test.StartDate.AddDays(12)));
        }
    }

    /// <summary>Si falta el plan configurado, el registro no crea una cuenta incompleta.</summary>
    [Test]
    public async Task Record_rejects_a_catalog_without_plan_of_test()
    {
        var service = TestFactory.Authentication(_repo, _issuer, _email, _security, new EmailOptions(), Mfa(), AccountSecurity(), new UserSessionOptions(), _clock, testOptions: new TestOptions { PlanCode = "INEXISTENTE", DurationDays = 12 }, plans: new InMemoryTestPlans());
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.RegisterAsync(new SignUpCommand("Wilmer", "Gomez", "Prado", "demo@ejemplo.pe", Password)));
        Assert.That(_repo.Accounts, Is.Empty);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="email">Valor de entrada 'email'.</param>
    /// <returns>El resultado de la operación.</returns>
    private async Task<ApiResponse<Session>> RegisterAsync(string email = "  Wilmer@Ejemplo.PE ")
    {
        var record = await _service.RegisterAsync(new SignUpCommand(" Wilmer ", " Gómez ", " Prado ", email, Password));
        if (!record.Status)
        {
            return ApiResponse<Session>.AuthenticationFailure(record.AuthenticationError.Value);
        }

        return await _service.SignInAsync(new SignInCommand(email, Password), Browser);
    }

    /// <summary>Opciones de MFA usadas por las pruebas.</summary>
    private static MfaOptions Mfa() => new()
    {
        Issuer = "InvoiceSystem",
        ChallengeMinutes = 5,
        ChallengeAttempts = 3,
        SettingsMinutes = 15,
        RecoveryCodeCount = 10
    };

    /// <summary>Política usada por las pruebas; la aplicación obtiene los mismos valores desde configuración.</summary>
    private static AccountSecurityOptions AccountSecurity()
    {
        return new()
        {
            AttemptsBeforeLock = 5,
            InitialLockMinutes = 15,
            IntermediateLockMinutes = 60,
            MaxLockMinutes = 1440,
            LocksBeforeMax = 3,
            FailureFreeHoursToReset = 24
        };
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Register_creates_user_and_account_without_open_one_session()
    {
        var result = await _service.RegisterAsync(new SignUpCommand(" Wilmer ", " Gómez ", " Prado ", "  Wilmer@Ejemplo.PE ", Password));

        Assert.That(result.Status, Is.True);
        var user = _repo.Users.Single();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(user.Email, Is.EqualTo("wilmer@ejemplo.pe"));
            Assert.That(user.Names, Is.EqualTo("Wilmer"));
            Assert.That(user.PaternalSurname, Is.EqualTo("Gómez"));
            Assert.That(user.MaternalSurname, Is.EqualTo("Prado"));
            Assert.That(user.PasswordHash, Is.Not.EqualTo(Password));
            Assert.That(user.EmailConfirmed, Is.False);
            Assert.That(_repo.Accounts.Single().Name, Is.EqualTo("Wilmer Gómez Prado"));
            Assert.That(_repo.Accounts.Single().Roles.Select(p => p.Name), Is.EquivalentTo(InitialRoles));
            Assert.That(result.Value, Is.Null);
            Assert.That(_repo.Tokens, Is.Empty);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Register_rejects_data_invalid_with_errors_by_field()
    {
        var result = await _service.RegisterAsync(new SignUpCommand("", "", "", "not-an-email", "corta"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.AuthenticationError, Is.EqualTo(AuthenticationErrorKind.InvalidData));
            Assert.That(result.FieldErrors.Keys, Is.EquivalentTo(RecordRequiredFields));
            Assert.That(_repo.Users, Is.Empty);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Register_rejects_a_email_already_registered_without_import_uppercase()
    {
        await RegisterAsync("wilmer@ejemplo.pe");

        var result = await RegisterAsync("WILMER@ejemplo.pe");

        Assert.That(result.AuthenticationError, Is.EqualTo(AuthenticationErrorKind.RegisteredEmail));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Start_session_with_one_single_company_enters_with_she()
    {
        await RegisterAsync();
        var unique = new CompanyAccess(1, Guid.NewGuid(), "20601234565", "Unica S.A.C.", "Emisor", ["documents.view"]);
        _repo.Accesses.Add((_repo.Users[0].Id, unique, null));

        var result = await _service.SignInAsync(new SignInCommand("WILMER@ejemplo.pe", Password), Browser);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Value.Company.LegalName, Is.EqualTo("Unica S.A.C."));
            Assert.That(result.Value.CompaniesTotal, Is.EqualTo(1));
            Assert.That(_issuer.LastCompany, Is.EqualTo(unique));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Start_session_with_several_companies_starts_without_company_for_that_the_user_choose()
    {
        await RegisterAsync();
        var userId = _repo.Users[0].Id;
        _repo.Accesses.Add((userId, new CompanyAccess(1, Guid.NewGuid(), "20601234565", "Antigua S.A.C.", "Emisor", ["documents.view"]), _clock.Now.AddDays(-5)));
        _repo.Accesses.Add((userId, new CompanyAccess(2, Guid.NewGuid(), "20512345671", "Reciente S.A.C.", "Administrador", ["documents.view"]), _clock.Now.AddDays(-1)));

        var result = await _service.SignInAsync(new SignInCommand("WILMER@ejemplo.pe", Password), Browser);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Status, Is.True);
            Assert.That(result.Value.Company, Is.Null);
            Assert.That(result.Value.CompaniesTotal, Is.EqualTo(2));
            Assert.That(_issuer.LastCompany, Is.Null);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task The_companies_list_by_pages()
    {
        await RegisterAsync();
        var user = _repo.Users[0];
        for (var i = 1; i <= 3; i++)
        {
            _repo.Accesses.Add((user.Id, new CompanyAccess(i, Guid.NewGuid(), $"2060123456{i}", $"Empresa {i} S.A.C.", "Emisor", []), _clock.Now.AddDays(-i)));
        }

        var first = await _service.SearchCompaniesAsync(user.PublicId, null, 2);
        var second = await _service.SearchCompaniesAsync(user.PublicId, null, 2, page: 2);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(first.Value.Items.Select(e => e.LegalName), Is.EqualTo(["Empresa 1 S.A.C.", "Empresa 2 S.A.C."]));
            Assert.That(second.Value.Items.Select(e => e.LegalName), Is.EqualTo(["Empresa 3 S.A.C."]));
            Assert.That(second.Value.Total, Is.EqualTo(3));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Start_session_in_other_browser_closes_the_session_previous_without_close_the_new()
    {
        var first = (await RegisterAsync()).Value;
        var firstSession = _issuer.LastSession;

        var second = (await _service.SignInAsync(new SignInCommand("wilmer@ejemplo.pe", Password), Browser)).Value;
        var secondSession = _issuer.LastSession;
        var renewFirst = await _service.RenewAsync(first.RefreshToken, Browser);
        var renewSecond = await _service.RenewAsync(second.RefreshToken, Browser);
        var firstCurrent = await _repo.CurrentSessionAsync(firstSession, _clock.Now);
        var secondCurrent = await _repo.CurrentSessionAsync(secondSession, _clock.Now);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(secondSession, Is.Not.EqualTo(firstSession));
            Assert.That(firstCurrent, Is.False);
            // La primera recibe el aviso (no se toma como robo): la segunda sigue abierta.
            Assert.That(renewFirst.AuthenticationError, Is.EqualTo(AuthenticationErrorKind.ReplacedSession));
            Assert.That(renewSecond.Status, Is.True);
            Assert.That(_issuer.LastSession, Is.EqualTo(secondSession));
            Assert.That(secondCurrent, Is.True);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Without_session_unique_can_have_several_sessions()
    {
        var service = TestFactory.Authentication(_repo, _issuer, _email, _security, new EmailOptions(), Mfa(), AccountSecurity(), new UserSessionOptions { UniqueSession = false }, _clock);
        var first = (await RegisterAsync()).Value;

        await service.SignInAsync(new SignInCommand("wilmer@ejemplo.pe", Password), Browser);

        Assert.That((await service.RenewAsync(first.RefreshToken, Browser)).Status, Is.True);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Start_session_with_email_nonexistent_gives_the_same_error_that_one_password_incorrect()
    {
        await RegisterAsync();

        var notExists = await _service.SignInAsync(new SignInCommand("otro@ejemplo.pe", Password), Browser);
        var badPassword = await _service.SignInAsync(new SignInCommand("wilmer@ejemplo.pe", "Otra2027"), Browser);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(notExists.AuthenticationError, Is.EqualTo(AuthenticationErrorKind.InvalidCredentials));
            Assert.That(badPassword.AuthenticationError, Is.EqualTo(AuthenticationErrorKind.InvalidCredentials));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Five_attempts_failed_block_the_account_15_minutes()
    {
        await RegisterAsync();
        var bad = new SignInCommand("wilmer@ejemplo.pe", "Otra2027");
        for (var i = 0; i < 4; i++)
        {
            Assert.That((await _service.SignInAsync(bad, Browser)).AuthenticationError, Is.EqualTo(AuthenticationErrorKind.InvalidCredentials));
        }

        var fifth = await _service.SignInAsync(bad, Browser);
        var withCorrectPassword = await _service.SignInAsync(new SignInCommand("wilmer@ejemplo.pe", Password), Browser);
        _clock.Now = _clock.Now.AddMinutes(16);
        var after = await _service.SignInAsync(new SignInCommand("wilmer@ejemplo.pe", Password), Browser);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(fifth.AuthenticationError, Is.EqualTo(AuthenticationErrorKind.BlockedAccount));
            Assert.That(fifth.LockedUntil, Is.EqualTo(_clock.Now.AddMinutes(-16).AddMinutes(15)));
            Assert.That(withCorrectPassword.AuthenticationError, Is.EqualTo(AuthenticationErrorKind.BlockedAccount));
            Assert.That(after.Status, Is.True);
            Assert.That(_repo.Users[0].FailedAttempts, Is.Zero);
        }
    }

    /// <summary>Escala los bloqueos sostenidos y los reinicia tras un acceso correcto.</summary>
    [Test]
    public async Task Locks_repeated_scale_until_a_day_and_a_access_correct_the_restarts()
    {
        await RegisterAsync();
        var bad = new SignInCommand("wilmer@ejemplo.pe", "Otra2027");

        var firstLock = await FailUntilBlockAsync(bad);
        _clock.Now = firstLock.LockedUntil.Value.AddSeconds(1);
        var secondLock = await FailUntilBlockAsync(bad);
        _clock.Now = secondLock.LockedUntil.Value.AddSeconds(1);
        var thirdLock = await FailUntilBlockAsync(bad);
        _clock.Now = thirdLock.LockedUntil.Value.AddSeconds(1);
        var access = await _service.SignInAsync(new SignInCommand("wilmer@ejemplo.pe", Password), Browser);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(firstLock.LockedUntil, Is.EqualTo(new DateTime(2027, 1, 15, 14, 15, 0, DateTimeKind.Utc)));
            Assert.That(secondLock.LockedUntil, Is.EqualTo(new DateTime(2027, 1, 15, 15, 15, 1, DateTimeKind.Utc)));
            Assert.That(thirdLock.LockedUntil, Is.EqualTo(new DateTime(2027, 1, 16, 15, 15, 2, DateTimeKind.Utc)));
            Assert.That(access.Status, Is.True);
            Assert.That(_repo.Users[0].ConsecutiveLocks, Is.Zero);
            Assert.That(_repo.Users[0].LastFailedAttemptAt, Is.Null);
        }
    }

    /// <summary>Acumula el número configurado de errores y devuelve el bloqueo que se produzca.</summary>
    private async Task<ApiResponse<Session>> FailUntilBlockAsync(SignInCommand request)
    {
        ApiResponse<Session> result = null;
        for (var i = 0; i < 5; i++)
        {
            result = await _service.SignInAsync(request, Browser);
        }

        Assert.That(result.AuthenticationError, Is.EqualTo(AuthenticationErrorKind.BlockedAccount));

        return result;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Renew_changes_the_token_and_revokes_the_previous()
    {
        var session = (await RegisterAsync()).Value;

        var renewed = await _service.RenewAsync(session.RefreshToken, Browser);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(renewed.Status, Is.True);
            Assert.That(renewed.Value.RefreshToken, Is.Not.EqualTo(session.RefreshToken));
            Assert.That(_repo.Tokens.Count(t => t.RevokedAt is null), Is.EqualTo(1));
            // Cambia el token, no la sesión: el token de acceso sigue siendo de la misma sesión.
            Assert.That(_repo.Tokens.Select(t => t.Session).Distinct().Count(), Is.EqualTo(1));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Reuse_a_token_already_renewed_closes_all_the_sessions()
    {
        var session = (await RegisterAsync()).Value;
        var renewed = (await _service.RenewAsync(session.RefreshToken, Browser)).Value;

        var reuse = await _service.RenewAsync(session.RefreshToken, Browser);
        var withNew = await _service.RenewAsync(renewed.RefreshToken, Browser);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(reuse.AuthenticationError, Is.EqualTo(AuthenticationErrorKind.InvalidSession));
            Assert.That(withNew.AuthenticationError, Is.EqualTo(AuthenticationErrorKind.InvalidSession));
            Assert.That(_repo.Tokens.All(t => t.RevokedAt is not null), Is.True);
        }
    }

    /// <summary>Cerrar con una cookie recién rotada también cierra el token nuevo de esa sesión.</summary>
    [Test]
    public async Task Closing_with_token_rotated_revokes_the_session_current()
    {
        var session = (await RegisterAsync()).Value;
        var renewed = (await _service.RenewAsync(session.RefreshToken, Browser)).Value;
        await _service.SignOutAsync(session.RefreshToken);

        Assert.That((await _service.RenewAsync(renewed.RefreshToken, Browser)).Status, Is.False);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Renew_failure_if_the_token_expired_or_not_exists()
    {
        var session = (await RegisterAsync()).Value;
        _clock.Now = _clock.Now.AddDays(8);

        using (Assert.EnterMultipleScope())
        {
            Assert.That((await _service.RenewAsync(session.RefreshToken, Browser)).AuthenticationError, Is.EqualTo(AuthenticationErrorKind.InvalidSession));
            Assert.That((await _service.RenewAsync("inventado", Browser)).AuthenticationError, Is.EqualTo(AuthenticationErrorKind.InvalidSession));
            Assert.That((await _service.RenewAsync(null, Browser)).AuthenticationError, Is.EqualTo(AuthenticationErrorKind.InvalidSession));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Close_session_revokes_the_token()
    {
        var session = (await RegisterAsync()).Value;

        await _service.SignOutAsync(session.RefreshToken);

        Assert.That((await _service.RenewAsync(session.RefreshToken, Browser)).Status, Is.False);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Change_company_only_to_one_of_user_and_the_brand_as_recent()
    {
        var session = (await RegisterAsync()).Value;
        var userId = _repo.Users[0].Id;
        var own = new CompanyAccess(5, Guid.NewGuid(), "20601234565", "Propia S.A.C.", "Administrador", ["security.manage"]);
        _repo.Accesses.Add((userId, own, null));

        var foreign = await _service.ChangeCompanyAsync(session.RefreshToken, Guid.NewGuid(), Browser);
        var change = await _service.ChangeCompanyAsync(session.RefreshToken, own.PublicId, Browser);
        var renewed = await _service.RenewAsync(change.Value.RefreshToken, Browser);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(foreign.AuthenticationError, Is.EqualTo(AuthenticationErrorKind.AllowedNotCompany));
            Assert.That(change.Value.Company.PublicId, Is.EqualTo(own.PublicId));
            Assert.That(_repo.Accesses.Single().LastUsedAt, Is.EqualTo(_clock.Now));
            // La renovación conserva la empresa de la sesión.
            Assert.That(renewed.Value.Company.PublicId, Is.EqualTo(own.PublicId));
        }
    }

    /// <summary>
    /// El enlace de confirmación se guarda solo como hash, se consume una vez y habilita el inicio de sesión cuando
    /// la política lo exige.
    /// </summary>
    [Test]
    public async Task Confirm_email_usage_unique_enables_the_start_of_session()
    {
        var service = TestFactory.Authentication(_repo, _issuer, _email, _security, new EmailOptions { RequiresConfirmation = true, TokenValidityMinutes = 60 }, Mfa(), AccountSecurity(), new UserSessionOptions(), _clock);
        await service.RegisterAsync(new SignUpCommand("Wilmer", "Gómez", "Prado", "confirmar@ejemplo.pe", Password));
        var user = _repo.Users.Single();
        await service.RequestEmailConfirmationAsync(user.Email);

        var before = await service.SignInAsync(new SignInCommand(user.Email, Password), Browser);
        var confirmed = await service.ConfirmEmailAsync(_email.ConfirmationToken);
        var repeated = await service.ConfirmEmailAsync(_email.ConfirmationToken);
        var after = await service.SignInAsync(new SignInCommand(user.Email, Password), Browser);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(_email.ConfirmationToken, Is.Not.Empty);
            Assert.That(user.EmailConfirmationTokenHash, Is.Null);
            Assert.That(before.AuthenticationError, Is.EqualTo(AuthenticationErrorKind.EmailWithoutConfirm));
            Assert.That(confirmed.Status, Is.True);
            Assert.That(repeated.Status, Is.False);
            Assert.That(after.Status, Is.True);
        }
    }

    /// <summary>
    /// Al registrarse llega un código de 6 dígitos (no un enlace) y con él se confirma el correo y se puede entrar.
    /// </summary>
    [Test]
    public async Task Record_sends_code_that_confirms_the_email()
    {
        var service = TestFactory.Authentication(_repo, _issuer, _email, _security, new EmailOptions { RequiresConfirmation = true }, Mfa(), AccountSecurity(), new UserSessionOptions(), _clock);
        await service.RegisterAsync(new SignUpCommand("Wilmer", "Gómez", "Prado", "codigo@ejemplo.pe", Password));
        var code = _email.ConfirmationCode;

        var before = await service.SignInAsync(new SignInCommand("codigo@ejemplo.pe", Password), Browser);
        var confirmed = await service.ConfirmEmailWithCodeAsync("codigo@ejemplo.pe", code);
        var after = await service.SignInAsync(new SignInCommand("codigo@ejemplo.pe", Password), Browser);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(code, Does.Match("^[0-9]{6}$"));
            Assert.That(_email.ConfirmationToken, Is.Null, "El registro no envía el enlace.");
            Assert.That(before.AuthenticationError, Is.EqualTo(AuthenticationErrorKind.EmailWithoutConfirm));
            Assert.That(confirmed.Status, Is.True);
            Assert.That(after.Status, Is.True);
        }
    }

    /// <summary>Un reenvío reemplaza el enlace anterior y este deja de ser válido.</summary>
    [Test]
    public async Task Resend_confirmation_replaces_the_link_previous()
    {
        var service = TestFactory.Authentication(_repo, _issuer, _email, _security, new EmailOptions { RequiresConfirmation = true }, Mfa(), AccountSecurity(), new UserSessionOptions(), _clock);
        await service.RegisterAsync(new SignUpCommand("Wilmer", "Gómez", "Prado", "reenviar@ejemplo.pe", Password));
        await service.RequestEmailConfirmationAsync("reenviar@ejemplo.pe");
        var tokenFirst = _email.ConfirmationToken;

        await service.RequestEmailConfirmationAsync("reenviar@ejemplo.pe");
        var tokenSecond = _email.ConfirmationToken;
        var previous = await service.ConfirmEmailAsync(tokenFirst);
        var current = await service.ConfirmEmailAsync(tokenSecond);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(tokenSecond, Is.Not.EqualTo(tokenFirst));
            Assert.That(previous.Status, Is.False);
            Assert.That(current.Status, Is.True);
        }
    }

    /// <summary>
    /// Restablecer una clave exige un enlace vigente, no conserva el token y revoca las sesiones existentes.
    /// </summary>
    [Test]
    public async Task Reset_password_usage_unique_revokes_the_sessions()
    {
        var session = (await RegisterAsync("recuperar@ejemplo.pe")).Value;
        await _service.RequestRecoveryAsync("recuperar@ejemplo.pe");
        var user = _repo.Users.Single();

        var reset = await _service.ResetPasswordAsync(_email.RecoveryToken, "NuevaClave2027");
        var repeated = await _service.ResetPasswordAsync(_email.RecoveryToken, "OtraClave2027");
        var previous = await _service.SignInAsync(new SignInCommand(user.Email, Password), Browser);
        var newItem = await _service.SignInAsync(new SignInCommand(user.Email, "NuevaClave2027"), Browser);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(_email.RecoveryToken, Is.Not.Empty);
            Assert.That(user.PasswordRecoveryTokenHash, Is.Null);
            Assert.That(reset.Status, Is.True);
            Assert.That(repeated.Status, Is.False);
            Assert.That(_repo.Tokens.Single(t => t.Id == 1).RevokedAt, Is.Not.Null);
            Assert.That(session.RefreshToken, Is.Not.Empty);
            Assert.That(previous.AuthenticationError, Is.EqualTo(AuthenticationErrorKind.InvalidCredentials));
            Assert.That(newItem.Status, Is.True);
        }
    }

    /// <summary>
    /// La contraseña nueva no puede ser la actual ni una anterior; el rechazo no gasta el enlace, que sirve para elegir
    /// otra.
    /// </summary>
    [Test]
    public async Task Reset_password_not_allows_repeat_one_password_used()
    {
        await RegisterAsync("repetir@ejemplo.pe");
        await _service.RequestRecoveryAsync("repetir@ejemplo.pe");
        var link = _email.RecoveryToken;

        var currentAEqual = await _service.ResetPasswordAsync(link, Password);
        var newItem = await _service.ResetPasswordAsync(link, "NuevaClave2027");
        await _service.RequestRecoveryAsync("repetir@ejemplo.pe");
        var previousAEqual = await _service.ResetPasswordAsync(_email.RecoveryToken, Password);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(currentAEqual.MessageCodes["newPassword"], Is.EqualTo([AppResponseCodes.Messages.BusinessErrors.Validation141]));
            Assert.That(newItem.Status, Is.True, "El mismo enlace sirve después del rechazo.");
            Assert.That(previousAEqual.MessageCodes["newPassword"], Is.EqualTo([AppResponseCodes.Messages.BusinessErrors.Validation141]));
            Assert.That(_repo.PreviousPasswords, Has.Count.EqualTo(1), "Se guarda solo el hash de la contraseña reemplazada.");
        }
    }

    /// <summary>Pasado el plazo se recomienda cambiar la contraseña, sin obligar; con una contraseña reciente, no.</summary>
    [Test]
    public async Task Recommends_change_the_password_past_the_deadline()
    {
        await RegisterAsync("plazo@ejemplo.pe");
        var user = _repo.Users.Single();
        var now = _clock.GetUtcNow().UtcDateTime;

        user.PasswordChangedAt = now.AddDays(-181);
        var old = await _service.SignInAsync(new SignInCommand("plazo@ejemplo.pe", Password), Browser);
        user.PasswordChangedAt = now.AddDays(-10);
        var recent = await _service.SignInAsync(new SignInCommand("plazo@ejemplo.pe", Password), Browser);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(old.Value.User.RecommendPasswordChange, Is.True);
            Assert.That(old.Value.User.MustChangePassword, Is.False, "Solo se recomienda; no se obliga.");
            Assert.That(recent.Value.User.RecommendPasswordChange, Is.False);
        }
    }

    /// <summary>
    /// El enlace de recuperación dura poco (15 minutos) y deja de servir apenas se cambia la contraseña, aunque no haya
    /// vencido.
    /// </summary>
    [Test]
    public async Task The_link_of_recovery_lasts_little_and_voids_to_change_the_password()
    {
        await RegisterAsync("corto@ejemplo.pe");
        await _service.RequestRecoveryAsync("corto@ejemplo.pe");
        var link = _email.RecoveryToken;
        var user = _repo.Users.Single();
        var expires = user.PasswordRecoveryTokenExpiresAt;

        var first = await _service.ResetPasswordAsync(link, "NuevaClave2027");
        var second = await _service.ResetPasswordAsync(link, "OtraClave2028");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(expires, Is.EqualTo(_clock.GetUtcNow().UtcDateTime.AddMinutes(15)));
            Assert.That(first.Status, Is.True);
            Assert.That(second.Status, Is.False, "Ya usado, el enlace no sirve aunque no haya vencido.");
            Assert.That(user.PasswordHash, Is.EqualTo("hash:NuevaClave2027"));
        }
    }

    /// <summary>Un enlace vencido no confirma ni permite cambiar la contraseña.</summary>
    [Test]
    public async Task The_links_expire_in_the_time_configured()
    {
        await RegisterAsync("vence@ejemplo.pe");
        await _service.RequestRecoveryAsync("vence@ejemplo.pe");
        _clock.Now = _clock.Now.AddMinutes(16);

        var result = await _service.ResetPasswordAsync(_email.RecoveryToken, "NuevaClave2027");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Status, Is.False);
            Assert.That(_repo.Users.Single().PasswordHash, Is.EqualTo("hash:" + Password));
        }
    }
}