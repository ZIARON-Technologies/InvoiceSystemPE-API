using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Email;
using InvoiceSystemPE.Infrastructure.Email;

namespace InvoiceSystemPE.IntegrationTests.Infrastructure;

/// <summary>
/// Plantillas de correo: cada operación arma su asunto, su HTML y su texto; los datos del usuario van escapados y los
/// enlaces llevan el token en el fragmento.
/// </summary>
[TestFixture]
public class EmailTemplateRendererTests
{
    private static readonly EmailSubmissionOptions Options = new()
    {
        SenderName = "InvoiceSystem",
        ApplicationUrl = "https://app.ejemplo.pe",
        SupportEmail = "soporte@ejemplo.pe"
    };

    private readonly EmailTemplateRenderer _templates = new(Options);

    /// <summary>Todos los mensajes tienen plantilla y sin marcadores sin reemplazar.</summary>
    [Test]
    public void Each_message_has_its_template()
    {
        EmailMessage[] messages =
        [
            new ConfirmationEmail("a@ejemplo.pe", "Ana", "tok1", 1440),
            new PasswordResetEmail("a@ejemplo.pe", "Ana", "tok2", 30),
            new InvitationEmail("a@ejemplo.pe", "Ana", "Comercial Andina SAC", "Luis Pérez Gómez", "tok3", 1440),
            new CodeEmail("a@ejemplo.pe", "Ana", VerificationCodePurpose.EmailConfirmation, "123456", 15),
            new SecurityNoticeEmail("a@ejemplo.pe", "Ana", SecurityNoticeType.CredentialChanged, new DateTime(2027, 1, 15, 14, 0, 0, DateTimeKind.Utc), "10.0.0.1", "Chrome"),
            new DocumentEmail("c@ejemplo.pe", "Cliente SAC", "Comercial Andina SAC", "20123456789", "Factura electrónica", "F001-00000122",
                new DateOnly(2027, 1, 15), "PEN", 1180m, [new EmailAttachment("F001-122.pdf", "application/pdf", [1, 2, 3])]),
            new AlertEmail("a@ejemplo.pe", "Ana", "Tu certificado digital está por vencer", "Vence en 7 días.", "/settings/certificate")
        ];

        foreach (var message in messages)
        {
            var email = _templates.Build(message);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(email.Subject, Is.Not.Empty, message.GetType().Name);
                Assert.That(email.Html, Does.Not.Contain("{{"), message.GetType().Name);
                Assert.That(email.Text, Does.Not.Contain("{{"), message.GetType().Name);
                Assert.That(email.Html, Does.Contain("Ana").Or.Contain("Cliente SAC"), message.GetType().Name);
                Assert.That(email.Text, Does.Contain("soporte@ejemplo.pe"), message.GetType().Name);
            }
        }
    }

    /// <summary>Los correos de cuenta conservan sus textos y sustituyen sus variables en ambos formatos.</summary>
    [Test]
    public void Emails_of_account_keep_the_instructions()
    {
        var confirmation = _templates.Build(new ConfirmationEmail("a@ejemplo.pe", "Ana", "abc", 30));
        var recovery = _templates.Build(new PasswordResetEmail("a@ejemplo.pe", "Ana", "xyz", 15));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(confirmation.Html, Does.Contain("Hola, Ana. Confirma que este correo es tuyo"));
            Assert.That(confirmation.Text, Does.Contain("Abre este enlace para confirmarlo (vence en 30 minutos y sirve una sola vez):"));
            Assert.That(recovery.Html, Does.Contain("Hola, Ana. Recibimos un pedido para recuperar el acceso a tu cuenta."));
            Assert.That(recovery.Text, Does.Contain("Abre este enlace para crear una contraseña nueva (vence en 15 minutos y sirve una sola vez):"));
            Assert.That(recovery.Html, Does.Contain("Si no lo pediste, ignora este correo: tu contraseña no cambia."));
        }
    }
    /// <summary>Los enlaces llevan el token en el fragmento (#token), nunca como parámetro de la URL.</summary>
    [Test]
    public void The_links_carry_the_token_in_the_fragment()
    {
        var confirmation = _templates.Build(new ConfirmationEmail("a@ejemplo.pe", "Ana", "abc123", 1440));
        var reset = _templates.Build(new PasswordResetEmail("a@ejemplo.pe", "Ana", "xyz789", 30));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(confirmation.Text, Does.Contain("https://app.ejemplo.pe/auth/confirm-email#token=abc123"));
            Assert.That(reset.Text, Does.Contain("https://app.ejemplo.pe/auth/reset-password#token=xyz789"));
            Assert.That(confirmation.Html + reset.Html, Does.Not.Contain("?token="));
        }
    }

    /// <summary>El texto que escribe el usuario (nombre, razón social) se escapa en el HTML.</summary>
    [Test]
    public void Escapes_the_data_of_user()
    {
        var email = _templates.Build(new CodeEmail("a@ejemplo.pe", "<script>alert(1)</script>", VerificationCodePurpose.PasswordRecovery, "654321", 15));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(email.Html, Does.Not.Contain("<script>"));
            Assert.That(email.Html, Does.Contain("&lt;script&gt;"));
            Assert.That(email.Html, Does.Contain("654321"));
        }
    }

    /// <summary>Los avisos y comprobantes conservan sus mensajes y escapan los datos visibles.</summary>
    [Test]
    public void Notice_and_document_keep_the_legends()
    {
        var notice = _templates.Build(new SecurityNoticeEmail("a@ejemplo.pe", "Ana", SecurityNoticeType.CredentialChanged, new DateTime(2027, 1, 15, 14, 0, 0, DateTimeKind.Utc), "10.0.0.1", "Chrome/123 Windows"));
        var localNotice = _templates.Build(new SecurityNoticeEmail("a@ejemplo.pe", "Ana", SecurityNoticeType.CredentialChanged, DateTime.UtcNow, "::1", null));
        var ipv4Notice = _templates.Build(new SecurityNoticeEmail("a@ejemplo.pe", "Ana", SecurityNoticeType.CredentialChanged, DateTime.UtcNow, "::ffff:190.12.1.8", null));
        var document = _templates.Build(new DocumentEmail("c@ejemplo.pe", "Ana", "<Empresa>", "20123456789", "Factura electrónica", "F001-1", new DateOnly(2027, 1, 15), "PEN", 118m, []));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(notice.Html, Does.Contain("Si fuiste tú, no tienes que hacer nada."));
            Assert.That(notice.Text, Does.Contain("Chrome en Windows"));
            Assert.That(localNotice.Text, Does.Contain("Este mismo equipo (localhost)"));
            Assert.That(ipv4Notice.Text, Does.Contain("190.12.1.8").And.Not.Contain("::ffff"));
            Assert.That(document.Subject, Is.EqualTo("Factura electrónica F001-1 de <Empresa>"));
            Assert.That(notice.Text, Does.Contain("revisa la seguridad de tu cuenta cuanto antes:"));
            Assert.That(System.Net.WebUtility.HtmlDecode(document.Html), Does.Contain("<Empresa> te envía su factura electrónica"));
            Assert.That(document.Html, Does.Not.Contain("<Empresa>"));
            Assert.That(document.Text, Does.Contain("comunícate con <Empresa>."));
            Assert.That(document.Text, Does.Contain("Mensaje automático de InvoiceSystem; no lo respondas."));
        }
    }
    /// <summary>El comprobante va con sus adjuntos y la alerta con el botón a la aplicación.</summary>
    [Test]
    public void Document_with_attachments_and_alert_with_button()
    {
        var document = _templates.Build(new DocumentEmail("c@ejemplo.pe", "Cliente SAC", "Comercial Andina SAC", "20123456789", "Factura electrónica",
            "F001-00000122", new DateOnly(2027, 1, 15), "PEN", 1180m, [new EmailAttachment("F001-122.pdf", "application/pdf", [1])]));
        var alert = _templates.Build(new AlertEmail("a@ejemplo.pe", "Ana", "Certificado por vencer", "Vence pronto.", "/settings/certificate"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(document.Attachments, Has.Count.EqualTo(1));
            Assert.That(document.Subject, Does.Contain("F001-00000122"));
            Assert.That(alert.Html, Does.Contain("https://app.ejemplo.pe/settings/certificate"));
        }
    }

    /// <summary>El pie firma con la empresa, su sitio web enlazado y el correo de soporte.</summary>
    [Test]
    public void The_footer_carries_the_signature_of_the_company_with_its_web_and_the_support()
    {
        var templates = new EmailTemplateRenderer(new EmailSubmissionOptions
        {
            SenderName = "InvoiceSystem",
            ApplicationUrl = "https://app.ejemplo.pe",
            SupportEmail = "soporte@ziaron.com",
            CompanyUrl = "https://ziaron.com"
        });

        var email = templates.Build(new CodeEmail("a@ejemplo.pe", "Ana", VerificationCodePurpose.EmailConfirmation, "123456", 15));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(email.Html, Does.Contain("InvoiceSystem es un producto de ZIARON Technologies · <a class=\"enlace\" href=\"https://ziaron.com/\""));
            Assert.That(email.Html, Does.Contain(">ziaron.com</a>"));
            Assert.That(email.Html, Does.Contain("mailto:soporte@ziaron.com"));
            Assert.That(email.Text, Does.Contain("InvoiceSystem es un producto de ZIARON Technologies · https://ziaron.com/"));
            Assert.That(email.Html, Does.Not.Contain("{{"));
            Assert.That(email.Text, Does.Not.Contain("{{"));
        }
    }
}