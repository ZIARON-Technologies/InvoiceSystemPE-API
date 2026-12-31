using InvoiceSystemPE.Application.Authentication;
using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.Domain.Email;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Models;
using InvoiceSystemPE.UnitTests.TestDoubles;

namespace InvoiceSystemPE.UnitTests.Authentication;

/// <summary>
/// Etapa 6: confirmación del correo con código, límite de correos por cuenta, reautenticación para acciones críticas,
/// avisos y actividad de seguridad, y verificación del celular como respaldo.
/// </summary>
[TestFixture]
public class AccountSecurityTests
{
    /// <summary>
    /// Acciones de la actividad reciente que se marcan como alerta.
    /// </summary>
    private static readonly string[] ActionsWithAlert = [AuditActions.FailedAttempt, AuditActions.NewTeamSession];

    private const string Password = "Factura2027";
    private const string Email = "cuenta@ejemplo.pe";
    private static readonly SessionClient Chrome = new("127.0.0.1", "Mozilla/5.0 (Windows NT 10.0) Chrome/130.0");
    private static readonly SessionClient Firefox = new("10.0.0.9", "Mozilla/5.0 (X11; Linux) Firefox/131.0");

    private FixedClock _clock;
    private InMemoryRepository _repo;
    private InMemorySecurity _security;
    private FakeEmail _email;
    private InMemoryAudit _audit;
    private SimulatedVerification _verification;
    private FakeTokenIssuer _issuer;
    private AuthenticationService _authentication;
    private AccountSecurityService _account;
    private AppUser _user;

    /// <summary>Cuenta registrada con un celular en el perfil.</summary>
    [SetUp]
    public async Task SetUp()
    {
        _clock = new FixedClock(new DateTime(2027, 1, 15, 14, 0, 0, DateTimeKind.Utc));
        _repo = new InMemoryRepository();
        _security = new InMemorySecurity();
        _email = new FakeEmail();
        _audit = new InMemoryAudit();
        _verification = new SimulatedVerification();
        _issuer = new FakeTokenIssuer(_clock);
        var mfa = new MfaOptions { Issuer = "InvoiceSystem", ChallengeMinutes = 5, ChallengeAttempts = 3, SettingsMinutes = 15, RecoveryCodeCount = 10 };
        var lockItem = new AccountSecurityOptions
        {
            AttemptsBeforeLock = 5,
            InitialLockMinutes = 15,
            IntermediateLockMinutes = 60,
            MaxLockMinutes = 1440,
            LocksBeforeMax = 3,
            FailureFreeHoursToReset = 24
        };
        _authentication = TestFactory.Authentication(_repo, _issuer, _email, _security,
            new EmailOptions { CodeValidityMinutes = 15, CodeAttempts = 3, SubmissionsPerHour = 3 }, mfa, lockItem, new UserSessionOptions { UniqueSession = true }, _clock, _audit, _verification);
        _account = TestFactory.AccountSecurity(_repo, _security, _email, mfa, _clock, _audit, _verification);
        await _authentication.RegisterAsync(new SignUpCommand("Ana", "Torres", "Ramos", Email, Password));
        _user = _repo.Users.Single();
        _user.Phone = "987 654 321";
        _email.Sent.Clear();
        _user.EmailSubmissions = 0;
        _user.EmailSubmissionsSince = null;
    }

    /// <summary>El correo se confirma con el código; uno equivocado no confirma y el mensaje es neutro.</summary>
    [Test]
    public async Task Confirms_the_email_with_code()
    {
        await _authentication.RequestConfirmationCodeAsync(Email);
        var code = _email.ConfirmationCode;

        var wrong = await _authentication.ConfirmEmailWithCodeAsync(Email, code == "000000" ? "111111" : "000000");
        var nonexistent = await _authentication.ConfirmEmailWithCodeAsync("nadie@ejemplo.pe", code);
        var correct = await _authentication.ConfirmEmailWithCodeAsync(Email, code);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(code, Does.Match("^[0-9]{6}$"));
            Assert.That(wrong.FieldErrors["code"], Is.EqualTo(nonexistent.FieldErrors["code"]), "No revela si el correo existe.");
            Assert.That(correct.Status, Is.True);
            Assert.That(_user.EmailConfirmed, Is.True);
            Assert.That(_security.Codes.All(c => c.ConsumedAt != null), Is.True);
            Assert.That(_audit.Records.Select(a => a.Action), Does.Contain(AuditActions.EmailConfirmed));
        }
    }

    /// <summary>Una cuenta confirmada no recibe más códigos de confirmación.</summary>
    [Test]
    public async Task Not_sends_code_of_confirmation_if_already_is_confirmed()
    {
        _user.EmailConfirmed = true;

        await _authentication.RequestConfirmationCodeAsync(Email);

        Assert.That(_email.Sent, Is.Empty);
    }

    /// <summary>Cada cuenta tiene un máximo de correos por hora (enlaces y códigos); la ventana se renueva.</summary>
    [Test]
    public async Task Limits_the_emails_by_account_and_hour()
    {
        await _authentication.RequestRecoveryCodeAsync(Email);
        await _authentication.RequestRecoveryAsync(Email);
        await _authentication.RequestConfirmationCodeAsync(Email);
        await _authentication.RequestRecoveryCodeAsync(Email);
        var hourInside = _email.Sent.Count;

        _clock.Now = _clock.Now.AddMinutes(61);
        await _authentication.RequestRecoveryCodeAsync(Email);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(hourInside, Is.EqualTo(3));
            Assert.That(_email.Sent, Has.Count.EqualTo(4));
        }
    }

    /// <summary>Reautenticarse entrega un token marcado; una contraseña errada no, y suma al bloqueo.</summary>
    [Test]
    public async Task Reauthenticates_with_the_password()
    {
        var session = Guid.NewGuid();

        var wrong = await _authentication.ReauthenticateAsync(_user.PublicId, session, null, new ReauthenticationRequest("otra", null));
        var correct = await _authentication.ReauthenticateAsync(_user.PublicId, session, null, new ReauthenticationRequest(Password, null));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(wrong.AuthenticationError, Is.EqualTo(AuthenticationErrorKind.InvalidCredentials));
            Assert.That(correct.Status, Is.True);
            Assert.That(_issuer.LastSession, Is.EqualTo(session));
            Assert.That(_issuer.LastReauthentication, Is.EqualTo(_clock.Now));
            Assert.That(_user.FailedAttempts, Is.Zero, "Al acertar se limpian los intentos.");
            Assert.That(_audit.Records.Select(a => a.Action), Does.Contain(AuditActions.Reauthentication));
        }
    }

    /// <summary>Con verificación en dos pasos, la reautenticación también pide el código.</summary>
    [Test]
    public async Task Reauthenticate_with_verification_asks_the_code()
    {
        var settings = (await _account.StartSettingsAsync(_user.PublicId)).Value;
        var secret = settings.ManualPassword.Replace(" ", "");
        var codes = (await _account.ConfirmSettingsAsync(_user.PublicId, new MfaCodeRequest(Totp.CalculateCode(secret, _clock.Now)))).Value.Codes;

        var withoutCode = await _authentication.ReauthenticateAsync(_user.PublicId, Guid.NewGuid(), null, new ReauthenticationRequest(Password, null));
        var withRecovery = await _authentication.ReauthenticateAsync(_user.PublicId, Guid.NewGuid(), null, new ReauthenticationRequest(Password, codes[0]));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(withoutCode.AuthenticationError, Is.EqualTo(AuthenticationErrorKind.InvalidSecondFactor));
            Assert.That(withRecovery.Status, Is.True);
        }
    }

    /// <summary>Los cambios de seguridad se avisan por correo y quedan en la actividad de la cuenta.</summary>
    [Test]
    public async Task Notifies_the_changes_and_records_the_activity()
    {
        await _authentication.SignInAsync(new SignInCommand(Email, Password), Chrome);
        await _authentication.SignInAsync(new SignInCommand(Email, "errada"), Firefox);
        await _authentication.SignInAsync(new SignInCommand(Email, Password), Firefox);
        _clock.Now = _clock.Now.AddMinutes(1);
        var settings = (await _account.StartSettingsAsync(_user.PublicId)).Value;
        await _account.ConfirmSettingsAsync(_user.PublicId, new MfaCodeRequest(Totp.CalculateCode(settings.ManualPassword.Replace(" ", ""), _clock.Now)));

        var notices = _email.Sent.OfType<SecurityNoticeEmail>().Select(a => a.Type).ToList();
        var activity = (await _account.ActivityAsync(_user.PublicId)).Value;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(notices, Is.EqualTo([SecurityNoticeType.SessionNewStart, SecurityNoticeType.ActivatedStepTwoVerification]),
                "El primer inicio no avisa; el de un navegador nuevo y la activación, sí.");
            Assert.That(activity.Select(e => e.Description), Does.Contain("Contraseña incorrecta al iniciar sesión"));
            Assert.That(activity[0].Action, Is.EqualTo(AuditActions.ActivatedVerification));
            Assert.That(activity.Where(e => e.Alert).Select(e => e.Action), Is.EquivalentTo(ActionsWithAlert));
        }
    }

    /// <summary>El bloqueo por intentos fallidos se avisa por correo.</summary>
    [Test]
    public async Task Notifies_the_lock_of_the_account()
    {
        for (var i = 0; i < 5; i++)
        {
            await _authentication.SignInAsync(new SignInCommand(Email, "errada"), Chrome);
        }

        Assert.That(_email.Sent.OfType<SecurityNoticeEmail>().Select(a => a.Type), Is.EqualTo([SecurityNoticeType.BlockedAccount]));
    }

    /// <summary>Sin proveedor, verificar el celular no está disponible y no se envía nada.</summary>
    [Test]
    public async Task Without_provider_not_verifies_the_mobile()
    {
        var status = (await _account.GetStatusAsync(_user.PublicId)).Value;
        var submission = await _account.SendPhoneCodeAsync(_user.PublicId, new PhoneCodeRequest(VerificationChannel.Sms));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(status.PhoneChannels, Is.Empty);
            Assert.That(status.MaskedPhone, Is.EqualTo("••• ••• 321"));
            Assert.That(submission.FailureType, Is.EqualTo(ErrorType.Conflict));
            Assert.That(_verification.Submissions, Is.Empty);
        }
    }

    /// <summary>Con proveedor, el celular se verifica con el código y queda como respaldo del segundo paso.</summary>
    [Test]
    public async Task Verifies_the_mobile_and_serves_of_backup_to_start_session()
    {
        _verification.Enabled = true;
        var channels = (await _account.GetStatusAsync(_user.PublicId)).Value.PhoneChannels;
        var byAppWhats = await _account.SendPhoneCodeAsync(_user.PublicId, new PhoneCodeRequest(VerificationChannel.WhatsApp));
        var submission = await _account.SendPhoneCodeAsync(_user.PublicId, new PhoneCodeRequest(VerificationChannel.Call));
        var wrong = await _account.VerifyPhoneAsync(_user.PublicId, new MfaCodeRequest("111111"));
        var verified = await _account.VerifyPhoneAsync(_user.PublicId, new MfaCodeRequest(SimulatedVerification.ValidCode));

        var settings = (await _account.StartSettingsAsync(_user.PublicId)).Value;
        await _account.ConfirmSettingsAsync(_user.PublicId, new MfaCodeRequest(Totp.CalculateCode(settings.ManualPassword.Replace(" ", ""), _clock.Now)));
        var step1 = await _authentication.SignInAsync(new SignInCommand(Email, Password), Chrome);
        var withoutRequest = await _authentication.VerifySecondFactorAsync(new SecondFactorCommand(step1.Challenge.Challenge, SimulatedVerification.ValidCode), Chrome);
        var step1b = await _authentication.SignInAsync(new SignInCommand(Email, Password), Chrome);
        var order = await _authentication.SendChallengePhoneCodeAsync(new ChallengePhoneCodeCommand(step1b.Challenge.Challenge, VerificationChannel.Sms));
        var secondOrder = await _authentication.SendChallengePhoneCodeAsync(new ChallengePhoneCodeCommand(step1b.Challenge.Challenge, VerificationChannel.Sms));
        var withMobile = await _authentication.VerifySecondFactorAsync(new SecondFactorCommand(step1b.Challenge.Challenge, SimulatedVerification.ValidCode), Chrome);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(channels, Is.EqualTo([VerificationChannel.Sms, VerificationChannel.Call]));
            Assert.That(byAppWhats.FailureType, Is.EqualTo(ErrorType.Conflict));
            Assert.That(submission.Value.Destination, Is.EqualTo("••• ••• 321"));
            Assert.That(_verification.Submissions[0], Is.EqualTo(("+51987654321", VerificationChannel.Call)));
            Assert.That(wrong.Status, Is.False);
            Assert.That(verified.Status, Is.True);
            Assert.That(_user.PhoneVerified, Is.True);
            Assert.That(step1.Challenge.MaskedPhone, Is.EqualTo("••• ••• 321"));
            Assert.That(withoutRequest.AuthenticationError, Is.EqualTo(AuthenticationErrorKind.InvalidSecondFactor), "Sin pedir el código al celular, ese código no sirve.");
            Assert.That(order.Status, Is.True);
            Assert.That(secondOrder.AuthenticationError, Is.EqualTo(AuthenticationErrorKind.ExpiredChallenge), "Un solo envío por desafío.");
            Assert.That(withMobile.Status, Is.True);
        }
    }

    /// <summary>Formato E.164 de los celulares y versión enmascarada.</summary>
    [TestCase("987 654 321", "+51987654321")]
    [TestCase("51987654321", "+51987654321")]
    [TestCase("+51 987-654-321", "+51987654321")]
    [TestCase("+1 (415) 555-2671", "+14155552671")]
    [TestCase("01 4567890", null)]
    [TestCase("12345", null)]
    [TestCase(null, null)]
    public void Converts_the_mobile_to_and_164(string phone, string expected)
    {
        Assert.That(PhoneHelper.ToE164(phone), Is.EqualTo(expected));
    }
}