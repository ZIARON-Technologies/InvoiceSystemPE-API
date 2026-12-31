using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Email;
using InvoiceSystemPE.Infrastructure.Email;

namespace InvoiceSystemPE.IntegrationTests.Infrastructure;

/// <summary>
/// Genera la vista previa de cada correo con datos ficticios en <c>Correo/Plantillas/VistaPrevia</c>, junto a las
/// plantillas: un <c>.html</c> por correo para abrir en el navegador (modo claro u oscuro). Esa subcarpeta no se incrusta
/// en la API. Se ejecuta a pedido después de cambiar una plantilla:
/// <c>dotnet test InvoiceSystemPE.IntegrationTests --filter "Name=Generar_vista_previa"</c>.
/// </summary>
[TestFixture]
public class EmailPreviewTests
{
    /// <summary>Escribe la vista previa de todos los correos.</summary>
    [Test]
    [Explicit("Genera archivos en Correo/Plantillas/VistaPrevia; se ejecuta a pedido.")]
    public void Generate_view_previous()
    {
        var templates = new EmailTemplateRenderer(new EmailSubmissionOptions
        {
            SenderName = "InvoiceSystem",
            ApplicationUrl = "https://facturacion.ziaron.com",
            SupportEmail = "soporte@ziaron.com",
            CompanyUrl = "https://ziaron.com"
        });
        EmailMessage[] messages =
        [
            new CodeEmail("ana@ejemplo.pe", "Ana", VerificationCodePurpose.EmailConfirmation, "482915", 15),
            new ConfirmationEmail("ana@ejemplo.pe", "Ana", "sample-token", 1440),
            new PasswordResetEmail("ana@ejemplo.pe", "Ana", "sample-token", 30),
            new SecurityNoticeEmail("ana@ejemplo.pe", "Ana", SecurityNoticeType.CredentialChanged, new DateTime(2027, 1, 15, 14, 0, 0, DateTimeKind.Utc), "10.0.0.1", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) Chrome/140.0"),
            new DocumentEmail("cliente@ejemplo.pe", "Cliente SAC", "Comercial Andina SAC", "20123456789", "Factura electrónica", "F001-00000122",
                new DateOnly(2027, 1, 15), "PEN", 1180m, []),
            new AlertEmail("ana@ejemplo.pe", "Ana", "Tu certificado digital está por vencer", "Vence en 7 días.", "/settings/certificate")
        ];

        var folder = Path.Combine(RepositoryRoot(), "InvoiceSystemPE.Infrastructure", "Email", "Templates", "Preview");
        Directory.CreateDirectory(folder);
        foreach (var message in messages)
        {
            var email = templates.Build(message);
            File.WriteAllText(Path.Combine(folder, email.Template + ".html"), email.Html);
        }

        Assert.That(Directory.GetFiles(folder, "*.html"), Has.Length.EqualTo(messages.Length));
    }

    private static string RepositoryRoot()
    {
        var folder = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "InvoiceSystemPE.sln")))
        {
            folder = folder.Parent;
        }

        return folder?.FullName ?? throw new DirectoryNotFoundException("No se encontró InvoiceSystemPE.sln.");
    }
}