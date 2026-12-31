using InvoiceSystemPE.Application.Authentication;
using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Domain.Entities;
using System.Text;
using InvoiceSystemPE.UnitTests.TestDoubles;

namespace InvoiceSystemPE.UnitTests.Authentication;

/// <summary>
/// Verificación en dos pasos: TOTP (RFC 6238), códigos de recuperación, configuración, inicio de sesión con desafío y
/// recuperación de la contraseña con código por correo.
/// </summary>
[TestFixture]
public class MfaTests
{
    private const string Password = "Factura2027";
    private const string Email = "mfa@ejemplo.pe";
    private static readonly SessionClient Browser = new("127.0.0.1", "Pruebas");

    /// <summary>Semilla del RFC 6238 (SHA1, "12345678901234567890") en Base32.</summary>
    private const string RfcSeed = "GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ";

    private FixedClock _clock;
    private InMemoryRepository _repo;
    private InMemorySecurity _security;
    private FakeEmail _email;
    private AuthenticationService _authentication;
    private AccountSecurityService _mfa;
    private InMemoryAudit _audit;
    private SimulatedVerification _verification;
    private AppUser _user;
    /// <summary>
    /// Campo que falla cuando falta la contraseña actual.
    /// </summary>
    private static readonly string[] CurrentPasswordError = ["currentPassword"];

    /// <summary>
    /// Campo que falla cuando el código falta o es incorrecto.
    /// </summary>
    private static readonly string[] CodeError = ["code"];

    /// <summary>Prepara una cuenta registrada, sin MFA.</summary>
    [SetUp]
    public async Task SetUp()
    {
        _clock = new FixedClock(new DateTime(2027, 1, 15, 14, 0, 0, DateTimeKind.Utc));
        _repo = new InMemoryRepository();
        _security = new InMemorySecurity();
        _email = new FakeEmail();
        _audit = new InMemoryAudit();
        _verification = new SimulatedVerification();
        var mfaOptions = new MfaOptions { Issuer = "InvoiceSystem", ChallengeMinutes = 5, ChallengeAttempts = 3, SettingsMinutes = 15, RecoveryCodeCount = 10 };
        var accountSecurity = new AccountSecurityOptions
        {
            AttemptsBeforeLock = 5,
            InitialLockMinutes = 15,
            IntermediateLockMinutes = 60,
            MaxLockMinutes = 1440,
            LocksBeforeMax = 3,
            FailureFreeHoursToReset = 24
        };
        _authentication = TestFactory.Authentication(_repo, new FakeTokenIssuer(_clock), _email, _security,
            new EmailOptions { CodeValidityMinutes = 15, CodeAttempts = 3 }, mfaOptions, accountSecurity, new UserSessionOptions { UniqueSession = true }, _clock, _audit, _verification);
        _mfa = TestFactory.AccountSecurity(_repo, _security, _email, mfaOptions, _clock, _audit, _verification);
        await _authentication.RegisterAsync(new SignUpCommand("Wilmer", "Gómez", "Prado", Email, Password));
        _user = _repo.Users.Single();
        // El registro envía el código de confirmación del correo; estas pruebas parten sin códigos ni envíos.
        _security.Codes.Clear();
        _email.Sent.Clear();
        _user.EmailSubmissions = 0;
        _user.EmailSubmissionsSince = null;
    }

    /// <summary>Vectores oficiales del RFC 6238 (SHA1), recortados a los 6 dígitos que usan las aplicaciones.</summary>
    [TestCase(59L, "287082")]
    [TestCase(1111111109L, "081804")]
    [TestCase(1234567890L, "005924")]
    [TestCase(2000000000L, "279037")]
    public void Totp_meets_the_vectors_of_rfc_6238(long seconds, string expected)
    {
        var instant = DateTimeOffset.FromUnixTimeSeconds(seconds).UtcDateTime;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Totp.CalculateCode(RfcSeed, instant), Is.EqualTo(expected));
            Assert.That(Totp.TryValidate(RfcSeed, expected, instant, null, out _), Is.True);
        }
    }

    /// <summary>Acepta un intervalo de desfase, pero no dos, y nunca el mismo intervalo dos veces.</summary>
    [Test]
    public void Totp_tolerates_a_interval_and_not_accepts_reuse_the_same()
    {
        var now = _clock.Now;
        var code = Totp.CalculateCode(RfcSeed, now);
        var previous = Totp.CalculateCode(RfcSeed, now.AddSeconds(-30));
        var oldVery = Totp.CalculateCode(RfcSeed, now.AddSeconds(-90));

        var first = Totp.TryValidate(RfcSeed, code, now, null, out var interval);
        var repeated = Totp.TryValidate(RfcSeed, code, now, interval, out _);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(first, Is.True);
            Assert.That(repeated, Is.False, "El mismo código no se acepta dos veces.");
            Assert.That(Totp.TryValidate(RfcSeed, previous, now, null, out _), Is.True);
            Assert.That(Totp.TryValidate(RfcSeed, oldVery, now, null, out _), Is.False);
            Assert.That(Totp.TryValidate(RfcSeed, "12345", now, null, out _), Is.False);
            Assert.That(Totp.TryValidate(RfcSeed, "abcdef", now, null, out _), Is.False);
        }
    }

    /// <summary>La semilla es Base32 de 160 bits y la URI la entienden Microsoft y Google Authenticator.</summary>
    [Test]
    public void Totp_creates_seed_random_and_uri_standard()
    {
        var secret = Totp.CreateSecret();
        var uri = Totp.CreateProvisioningUri("InvoiceSystem", "mfa@ejemplo.pe", secret);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(secret, Has.Length.EqualTo(32).And.Match("^[A-Z2-7]+$"));
            Assert.That(Totp.CreateSecret(), Is.Not.EqualTo(secret));
            Assert.That(uri, Does.StartWith("otpauth://totp/InvoiceSystem%3Amfa%40ejemplo.pe?"));
            Assert.That(uri, Does.Contain($"secret={secret}").And.Contain("issuer=InvoiceSystem").And.Contain("digits=6").And.Contain("period=30"));
        }
    }

    /// <summary>Los códigos de recuperación son únicos, legibles y se guardan solo como hash normalizado.</summary>
    [Test]
    public void Codes_of_recovery_unique_with_format_and_hash_normalized()
    {
        var codes = RecoveryCodes.Generate(10);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(codes, Has.Count.EqualTo(10).And.Unique);
            Assert.That(codes, Has.All.Match("^[A-HJ-NP-Z2-9]{5}-[A-HJ-NP-Z2-9]{5}$"));
            Assert.That(codes.All(RecoveryCodes.HasFormat), Is.True);
            Assert.That(RecoveryCodes.Hash(codes[0]), Has.Length.EqualTo(64).And.Not.Contain(codes[0]));
            Assert.That(RecoveryCodes.Hash(codes[0].ToLowerInvariant().Replace("-", " ")), Is.EqualTo(RecoveryCodes.Hash(codes[0])));
            Assert.That(RecoveryCodes.HasFormat("123456"), Is.False);
        }
    }

    /// <summary>Activar: QR con clave protegida, el primer código confirma y se entregan los códigos una sola vez.</summary>
    [Test]
    public async Task Activate_mfa_requires_a_first_code_valid_and_saves_only_data_protected()
    {
        var settings = (await _mfa.StartSettingsAsync(_user.PublicId)).Value;
        var secret = settings.ManualPassword.Replace(" ", "");
        var incorrect = await _mfa.ConfirmSettingsAsync(_user.PublicId, new MfaCodeRequest("000000"));
        var withoutActivate = _user.MfaEnabled;
        var confirmed = await _mfa.ConfirmSettingsAsync(_user.PublicId, new MfaCodeRequest(Totp.CalculateCode(secret, _clock.Now)));
        var status = (await _mfa.GetStatusAsync(_user.PublicId)).Value;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(settings.UriOtpauth, Does.Contain($"secret={secret}"));
            Assert.That(settings.QrPng, Does.StartWith("data:image/png;base64,"));
            Assert.That(incorrect.FailureType, Is.EqualTo(ErrorType.Invalid));
            Assert.That(withoutActivate, Is.False);
            Assert.That(confirmed.Status, Is.True);
            Assert.That(confirmed.Value.Codes, Has.Count.EqualTo(10));
            Assert.That(_user.MfaEnabled, Is.True);
            Assert.That(_user.ProtectedTotpSecret, Is.Not.Null.And.Not.Contain(secret));
            Assert.That(_user.ProtectedPendingTotpSecret, Is.Null);
            Assert.That(_security.RecoveryCodes.Select(c => c.CodeHash), Is.EquivalentTo(confirmed.Value.Codes.Select(RecoveryCodes.Hash)));
            Assert.That(status.MfaEnabled, Is.True);
            Assert.That(status.AvailableRecoveryCodes, Is.EqualTo(10));
            Assert.That(status.PhoneChannels, Is.Empty);
        }
    }

    /// <summary>El QR vence: confirmar fuera de plazo pide empezar de nuevo.</summary>
    [Test]
    public async Task Confirm_with_the_qr_expired_not_active_mfa()
    {
        var settings = (await _mfa.StartSettingsAsync(_user.PublicId)).Value;
        _clock.Now = _clock.Now.AddMinutes(16);

        var result = await _mfa.ConfirmSettingsAsync(_user.PublicId,
            new MfaCodeRequest(Totp.CalculateCode(settings.ManualPassword.Replace(" ", ""), _clock.Now)));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.FailureType, Is.EqualTo(ErrorType.Conflict));
            Assert.That(_user.MfaEnabled, Is.False);
        }
    }

    /// <summary>Regenerar invalida los códigos anteriores y no acepta el mismo TOTP dos veces.</summary>
    [Test]
    public async Task Regenerate_codes_replaces_the_previous_and_not_reuses_the_totp()
    {
        var (secret, previous) = await ActivateAsync();
        _clock.Now = _clock.Now.AddSeconds(60);
        var code = Totp.CalculateCode(secret, _clock.Now);

        var newItems = await _mfa.RegenerateCodesAsync(_user.PublicId, new MfaCodeRequest(code));
        var repeated = await _mfa.RegenerateCodesAsync(_user.PublicId, new MfaCodeRequest(code));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(newItems.Status, Is.True);
            Assert.That(newItems.Value.Codes, Is.Not.EquivalentTo(previous));
            Assert.That(_security.RecoveryCodes.Select(c => c.CodeHash), Is.EquivalentTo(newItems.Value.Codes.Select(RecoveryCodes.Hash)));
            Assert.That(repeated.FailureType, Is.EqualTo(ErrorType.Invalid));
        }
    }

    /// <summary>Desactivar pide la contraseña y un código; borra la semilla y los códigos.</summary>
    [Test]
    public async Task Deactivate_requires_password_and_code()
    {
        var (_, codes) = await ActivateAsync();

        var withoutPassword = await _mfa.DeactivateAsync(_user.PublicId, new RequestDeactivateMfa("otra", codes[0]));
        var withoutCode = await _mfa.DeactivateAsync(_user.PublicId, new RequestDeactivateMfa(Password, "AAAAA-AAAAA"));
        var deactivated = await _mfa.DeactivateAsync(_user.PublicId, new RequestDeactivateMfa(Password, codes[0]));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(withoutPassword.FieldErrors.Keys, Is.EquivalentTo(CurrentPasswordError));
            Assert.That(withoutCode.FieldErrors.Keys, Is.EquivalentTo(CodeError));
            Assert.That(deactivated.Status, Is.True);
            Assert.That(_user.MfaEnabled, Is.False);
            Assert.That(_user.ProtectedTotpSecret, Is.Null);
            Assert.That(_security.RecoveryCodes, Is.Empty);
        }
    }

    /// <summary>Con MFA, la contraseña correcta solo entrega un desafío: ni sesión ni token.</summary>
    [Test]
    public async Task Start_session_with_mfa_delivery_a_challenge_without_session()
    {
        var (secret, _) = await ActivateAsync();
        _clock.Now = _clock.Now.AddSeconds(60);

        var step1 = await _authentication.SignInAsync(new SignInCommand(Email, Password), Browser);
        var tokensAfterStep1 = _repo.Tokens.Count;
        var step2 = await _authentication.VerifySecondFactorAsync(new SecondFactorCommand(step1.Challenge.Challenge, Totp.CalculateCode(secret, _clock.Now)), Browser);
        var reuse = await _authentication.VerifySecondFactorAsync(new SecondFactorCommand(step1.Challenge.Challenge, Totp.CalculateCode(secret, _clock.Now)), Browser);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(step1.Challenge, Is.Not.Null);
            Assert.That(step1.Value, Is.Null);
            Assert.That(step1.Challenge.Expires, Is.EqualTo(_clock.Now.AddMinutes(5)));
            Assert.That(tokensAfterStep1, Is.Zero);
            Assert.That(step2.Status, Is.True);
            Assert.That(step2.Value.AccessToken, Is.Not.Empty);
            Assert.That(_repo.Tokens, Has.Count.EqualTo(1));
            Assert.That(reuse.AuthenticationError, Is.EqualTo(AuthenticationErrorKind.ExpiredChallenge), "El desafío se consume al usarlo.");
        }
    }

    /// <summary>Un código de recuperación abre la sesión una sola vez.</summary>
    [Test]
    public async Task A_code_of_recovery_serves_one_single_time()
    {
        var (_, codes) = await ActivateAsync();

        var first = await ChallengeAsync();
        var withCode = await _authentication.VerifySecondFactorAsync(new SecondFactorCommand(first, codes[3].ToLowerInvariant()), Browser);
        var second = await ChallengeAsync();
        var repeated = await _authentication.VerifySecondFactorAsync(new SecondFactorCommand(second, codes[3]), Browser);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(withCode.Status, Is.True);
            Assert.That(repeated.AuthenticationError, Is.EqualTo(AuthenticationErrorKind.InvalidSecondFactor));
            Assert.That(_security.RecoveryCodes.Count(c => c.UsedAt == null), Is.EqualTo(9));
        }
    }

    /// <summary>El desafío admite pocos intentos, vence y los fallos cuentan para el bloqueo progresivo.</summary>
    [Test]
    public async Task The_challenge_limits_attempts_expires_and_sum_to_lock()
    {
        var (secret, _) = await ActivateAsync();
        var challenge = await ChallengeAsync();
        var failures = new List<ApiResponse<Session>>();
        for (var i = 0; i < 3; i++)
        {
            failures.Add(await _authentication.VerifySecondFactorAsync(new SecondFactorCommand(challenge, "000000"), Browser));
        }

        _clock.Now = _clock.Now.AddSeconds(60);
        var exhausted = await _authentication.VerifySecondFactorAsync(new SecondFactorCommand(challenge, Totp.CalculateCode(secret, _clock.Now)), Browser);
        var expired = await ChallengeAsync();
        _clock.Now = _clock.Now.AddMinutes(6);
        var late = await _authentication.VerifySecondFactorAsync(new SecondFactorCommand(expired, Totp.CalculateCode(secret, _clock.Now)), Browser);
        var nonexistent = await _authentication.VerifySecondFactorAsync(new SecondFactorCommand(Guid.NewGuid(), "123456"), Browser);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(failures.Select(f => f.AuthenticationError), Has.All.EqualTo(AuthenticationErrorKind.InvalidSecondFactor));
            Assert.That(_user.FailedAttempts, Is.EqualTo(3));
            Assert.That(exhausted.AuthenticationError, Is.EqualTo(AuthenticationErrorKind.ExpiredChallenge));
            Assert.That(late.AuthenticationError, Is.EqualTo(AuthenticationErrorKind.ExpiredChallenge));
            Assert.That(nonexistent.AuthenticationError, Is.EqualTo(AuthenticationErrorKind.ExpiredChallenge));
            Assert.That(_repo.Tokens, Is.Empty);
        }
    }

    /// <summary>Cinco fallos del segundo factor bloquean la cuenta igual que cinco contraseñas incorrectas.</summary>
    [Test]
    public async Task Failures_of_second_factor_block_the_account()
    {
        var (secret, _) = await ActivateAsync();
        ApiResponse<Session> last = null;
        for (var i = 0; i < 5; i++)
        {
            last = await _authentication.VerifySecondFactorAsync(new SecondFactorCommand(await ChallengeAsync(), "000000"), Browser);
        }

        _clock.Now = _clock.Now.AddSeconds(60);
        var withCorrectCode = await _authentication.SignInAsync(new SignInCommand(Email, Password), Browser);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(last.AuthenticationError, Is.EqualTo(AuthenticationErrorKind.BlockedAccount));
            Assert.That(_user.BlockedUntil, Is.Not.Null);
            Assert.That(withCorrectCode.AuthenticationError, Is.EqualTo(AuthenticationErrorKind.BlockedAccount));
            Assert.That(withCorrectCode.Challenge, Is.Null);
            Assert.That(secret, Is.Not.Empty);
        }
    }

    /// <summary>Recuperar con código por correo: solo hash, intentos limitados y cambio de contraseña con MFA intacto.</summary>
    [Test]
    public async Task Recover_with_code_by_email()
    {
        await _authentication.RequestRecoveryCodeAsync(Email);
        var code = _email.RecoveryCode;
        var saved = _security.Codes.Single();

        var incorrect = await _authentication.ResetPasswordWithCodeAsync(Email, Other(code), "NuevaClave2027");
        var correct = await _authentication.ResetPasswordWithCodeAsync(Email, code, "NuevaClave2027");
        var repeated = await _authentication.ResetPasswordWithCodeAsync(Email, code, "OtraClave2027");
        var otherEmail = await _authentication.ResetPasswordWithCodeAsync("nadie@ejemplo.pe", code, "OtraClave2027");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(code, Has.Length.EqualTo(6).And.Match("^[0-9]{6}$"));
            Assert.That(saved.CodeHash, Is.Not.EqualTo(code));
            Assert.That(saved.Expires, Is.EqualTo(_clock.Now.AddMinutes(15)));
            Assert.That(incorrect.FieldErrors.Keys, Is.EquivalentTo(CodeError));
            Assert.That(correct.Status, Is.True);
            Assert.That(_user.PasswordHash, Is.EqualTo("hash:NuevaClave2027"));
            Assert.That(repeated.Status, Is.False);
            Assert.That(otherEmail.Message, Is.EqualTo(repeated.Message), "El mensaje no revela si el correo existe.");
        }
    }

    /// <summary>Tras los intentos permitidos, el código deja de servir aunque luego se escriba bien.</summary>
    [Test]
    public async Task The_code_by_email_voids_after_the_attempts_and_a_new_submission_voids_the_previous()
    {
        await _authentication.RequestRecoveryCodeAsync(Email);
        var first = _email.RecoveryCode;
        for (var i = 0; i < 3; i++)
        {
            await _authentication.ResetPasswordWithCodeAsync(Email, Other(first), "NuevaClave2027");
        }

        var exhausted = await _authentication.ResetPasswordWithCodeAsync(Email, first, "NuevaClave2027");
        await _authentication.RequestRecoveryCodeAsync(Email);
        await _authentication.RequestRecoveryCodeAsync(Email);
        var currentItems = _security.Codes.Count(c => c.ConsumedAt == null);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(exhausted.Status, Is.False);
            Assert.That(currentItems, Is.EqualTo(1));
            Assert.That(_user.PasswordHash, Is.EqualTo("hash:" + Password));
        }
    }

    /// <summary>Sin proveedor de correo no se genera ni guarda código.</summary>
    [Test]
    public async Task Without_provider_of_email_not_generates_code()
    {
        _email.Available = false;

        await _authentication.RequestRecoveryCodeAsync(Email);

        Assert.That(_security.Codes, Is.Empty);
    }

    /// <summary>Activa MFA para el usuario de prueba y devuelve su semilla y los códigos de recuperación.</summary>
    private async Task<(string Secret, IReadOnlyList<string> Codes)> ActivateAsync()
    {
        var settings = (await _mfa.StartSettingsAsync(_user.PublicId)).Value;
        var secret = settings.ManualPassword.Replace(" ", "");
        var codes = (await _mfa.ConfirmSettingsAsync(_user.PublicId, new MfaCodeRequest(Totp.CalculateCode(secret, _clock.Now)))).Value.Codes;

        return (secret, codes);
    }

    /// <summary>Inicia sesión con la contraseña y devuelve el desafío del segundo paso.</summary>
    private async Task<Guid> ChallengeAsync()
    {
        return (await _authentication.SignInAsync(new SignInCommand(Email, Password), Browser)).Challenge.Challenge;
    }

    /// <summary>Un código de 6 dígitos distinto del dado.</summary>
    private static string Other(string code)
    {
        var text = new StringBuilder(code);
        text[0] = code[0] == '9' ? '0' : (char)(code[0] + 1);
        return text.ToString();
    }
}