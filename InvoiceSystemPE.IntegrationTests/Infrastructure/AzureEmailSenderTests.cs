using InvoiceSystemPE.Domain.Email;
using InvoiceSystemPE.Infrastructure.Email;
using Microsoft.Extensions.Configuration;

namespace InvoiceSystemPE.IntegrationTests.Infrastructure;

/// <summary>
/// Transporte de correo con Azure Communication Services: validación de la configuración y armado del mensaje (sin
/// conectarse al servicio).
/// </summary>
[TestFixture]
public class AzureEmailSenderTests
{
    private static IConfiguration Settings(params (string Password, string Value)[] values)
    {
        var data = new Dictionary<string, string>
        {
            ["Email:Transport"] = "Azure",
            ["Email:Sender"] = "no-responder@notificaciones.ejemplo.pe",
            ["Email:SenderName"] = "InvoiceSystem",
            ["Email:ApplicationUrl"] = "https://app.ejemplo.pe"
        };
        foreach (var (password, value) in values)
        {
            data[password] = value;
        }

        return new ConfigurationBuilder().AddInMemoryCollection(data).Build();
    }

    /// <summary>Sin endpoint ni cadena de conexión la aplicación no arranca con el transporte Azure.</summary>
    [Test]
    public void Requires_endpoint_https_or_string_of_connection()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.Throws<InvalidOperationException>(() => EmailSubmissionOptions.Create(Settings(), isDevelopment: false));
            Assert.Throws<InvalidOperationException>(() => EmailSubmissionOptions.Create(Settings(("Email:Azure:Endpoint", "http://recurso.communication.azure.com")), isDevelopment: false));
            Assert.That(EmailSubmissionOptions.Create(Settings(("Email:Azure:Endpoint", "https://recurso.communication.azure.com")), isDevelopment: false).Azure.Endpoint, Is.EqualTo("https://recurso.communication.azure.com"));
            Assert.That(EmailSubmissionOptions.Create(Settings(("Email:Azure:ConnectionString", "endpoint=https://recurso.communication.azure.com/;accesskey=eA==")), isDevelopment: false).Transport, Is.EqualTo(EmailTransport.Azure));
        }
    }

    /// <summary>Con el transporte Azure también se exige el remitente del dominio verificado.</summary>
    [Test]
    public void Requires_sender()
    {
        var settings = Settings(("Email:Sender", ""), ("Email:Azure:Endpoint", "https://recurso.communication.azure.com"));

        Assert.Throws<InvalidOperationException>(() => EmailSubmissionOptions.Create(settings, isDevelopment: false));
    }

    /// <summary>El mensaje lleva remitente, destinatario, asunto, HTML, texto plano y adjuntos sin rutas.</summary>
    [Test]
    public void Builds_the_message_with_html_text_and_attachments()
    {
        var email = new OutgoingEmail("cliente@ejemplo.pe", "Confirma tu correo", "<p>123456</p>", "123456",
            [new EmailAttachment("carpeta/F001-122.pdf", "application/pdf", [1, 2, 3])], "code");

        var message = AzureEmailSender.CreateMessage(email, "no-responder@notificaciones.ejemplo.pe");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(message.SenderAddress, Is.EqualTo("no-responder@notificaciones.ejemplo.pe"));
            Assert.That(message.Recipients.To.Single().Address, Is.EqualTo("cliente@ejemplo.pe"));
            Assert.That(message.Content.Subject, Is.EqualTo("Confirma tu correo"));
            Assert.That(message.Content.Html, Is.EqualTo("<p>123456</p>"));
            Assert.That(message.Content.PlainText, Is.EqualTo("123456"));
            Assert.That(message.Attachments.Single().Name, Is.EqualTo("F001-122.pdf"));
            Assert.That(message.Attachments.Single().ContentType, Is.EqualTo("application/pdf"));
            Assert.That(message.Attachments.Single().Content.ToArray(), Is.EqualTo(new byte[] { 1, 2, 3 }));
        }
    }
}