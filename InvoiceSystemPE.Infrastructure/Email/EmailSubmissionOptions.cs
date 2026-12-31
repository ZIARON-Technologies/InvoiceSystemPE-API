using InvoiceSystemPE.Common;
using Microsoft.Extensions.Configuration;

namespace InvoiceSystemPE.Infrastructure.Email;

/// <summary>
/// Opciones no secretas para armar y enviar correos (sección <c>Correo</c>, la misma que usa la aplicación). Las
/// credenciales del proveedor, cuando exista, van solo en User Secrets o Key Vault.
/// </summary>
public sealed class EmailSubmissionOptions
{
    /// <summary>Medio de envío.</summary>
    public EmailTransport Transport { get; init; }

    /// <summary>Dirección remitente (por ejemplo, no-responder@dominio). Obligatoria con un proveedor real.</summary>
    public string Sender { get; init; } = string.Empty;

    /// <summary>Nombre que ve el destinatario y marca de las plantillas.</summary>
    public string SenderName { get; init; } = string.Empty;

    /// <summary>Dirección de la aplicación web, sin barra final; con ella se arman los enlaces y botones.</summary>
    public string ApplicationUrl { get; init; } = string.Empty;

    /// <summary>Correo de soporte que se muestra en el pie (opcional).</summary>
    public string SupportEmail { get; init; } = string.Empty;

    /// <summary>
    /// Sitio web de la empresa que firma el producto (por ejemplo <c>https://ziaron.com</c>), enlazado al pie de los
    /// correos junto a su nombre. Vacío: el pie muestra solo el nombre.
    /// </summary>
    public string CompanyUrl { get; init; } = string.Empty;

    /// <summary>Ruta de la pantalla que confirma el correo con el token del enlace.</summary>
    public string ConfirmationPath { get; init; } = "/auth/confirm-email";

    /// <summary>Ruta de la pantalla que crea la contraseña nueva con el token del enlace.</summary>
    public string ResetPath { get; init; } = "/auth/reset-password";

    /// <summary>Ruta de la pantalla de seguridad de la cuenta (botón de los avisos).</summary>
    public string SecurityPath { get; init; } = "/my-profile";

    /// <summary>
    /// Carpeta para <see cref="EmailTransport.LocalFolder"/>. Si no se configura, es
    /// <c>%LOCALAPPDATA%/InvoiceSystemPE/correos</c>: fuera del repositorio, porque contiene códigos y enlaces de prueba.
    /// </summary>
    public string LocalFolder { get; init; } = string.Empty;

    /// <summary>Conexión con Azure Communication Services, para <see cref="EmailTransport.Azure"/>.</summary>
    public AzureEmailOptions Azure { get; init; } = new();

    /// <summary>Carpeta efectiva de <see cref="EmailTransport.LocalFolder"/>, con el valor por defecto aplicado.</summary>
    public string EffectiveLocalFolder => string.IsNullOrWhiteSpace(LocalFolder)
        ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "InvoiceSystemPE", "correos")
        : LocalFolder;

    /// <summary>Lee la sección <c>Correo</c> y valida que las opciones sean coherentes con el medio elegido.</summary>
    /// <param name="configuration">Configuración de la aplicación.</param>
    /// <param name="isDevelopment">Si el entorno es Development.</param>
    /// <returns>Las opciones validadas.</returns>
    public static EmailSubmissionOptions Create(IConfiguration configuration, bool isDevelopment)
    {
        var options = configuration.GetSection("Email").Get<EmailSubmissionOptions>() ?? new EmailSubmissionOptions();
        if (options.Transport == EmailTransport.Disabled)
        {
            return options;
        }

        if (options.Transport == EmailTransport.LocalFolder && !isDevelopment)
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message018);
        }

        if (string.IsNullOrWhiteSpace(options.SenderName)
            || (options.Transport != EmailTransport.LocalFolder && string.IsNullOrWhiteSpace(options.Sender)))
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message019);
        }

        if (options.Transport == EmailTransport.Azure
            && string.IsNullOrWhiteSpace(options.Azure.ConnectionString)
            && (!Uri.TryCreate(options.Azure.Endpoint, UriKind.Absolute, out var endpoint) || endpoint.Scheme != Uri.UriSchemeHttps))
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message129);
        }

        if (!Uri.TryCreate(options.ApplicationUrl, UriKind.Absolute, out var url) || url.Scheme is not ("https" or "http") || options.ApplicationUrl.EndsWith('/'))
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message020);
        }

        if (!string.IsNullOrWhiteSpace(options.CompanyUrl)
            && (!Uri.TryCreate(options.CompanyUrl, UriKind.Absolute, out var web) || web.Scheme != Uri.UriSchemeHttps))
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message130);
        }

        return options;
    }
}