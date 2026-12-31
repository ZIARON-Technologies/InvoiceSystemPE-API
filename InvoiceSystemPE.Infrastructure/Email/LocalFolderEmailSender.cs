using InvoiceSystemPE.Common;
using Microsoft.Extensions.Logging;
using System.Text;

namespace InvoiceSystemPE.Infrastructure.Email;

/// <summary>
/// Solo desarrollo: guarda cada correo como archivos en una carpeta local (HTML para abrirlo en el navegador, texto y
/// adjuntos) para revisar plantillas y probar los flujos completos sin proveedor. La carpeta puede contener códigos y
/// enlaces de prueba: no se usa fuera de Development (<see cref="EmailSubmissionOptions.Create"/> lo impide).
/// </summary>
public sealed class LocalFolderEmailSender(EmailSubmissionOptions options, TimeProvider clock, ILogger<LocalFolderEmailSender> logger) : IEmailSender
{
    /// <summary>Hay proveedor de correo para enviar invitaciones.</summary>
    public bool Available => true;

    /// <summary>Entrega el correo armado.</summary>
    /// <param name="email">Correo a entregar.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Una tarea que termina al entregarlo.</returns>
    public async Task SendAsync(OutgoingEmail email, CancellationToken cancellationToken = default)
    {
        var folder = Path.GetFullPath(options.EffectiveLocalFolder);
        var name = $"{clock.GetUtcNow():yyyyMMdd-HHmmss-fff}-{email.Template}";
        var destination = Path.Combine(folder, name);
        Directory.CreateDirectory(destination);

        var sender = string.IsNullOrWhiteSpace(options.Sender) ? options.SenderName : $"{options.SenderName} <{options.Sender}>";
        var header = $"De: {sender}\r\nPara: {email.Recipient}\r\nAsunto: {email.Subject}\r\n\r\n";
        await File.WriteAllTextAsync(Path.Combine(destination, "message.html"), email.Html, Encoding.UTF8, cancellationToken);
        await File.WriteAllTextAsync(Path.Combine(destination, "message.txt"), header + email.Text, Encoding.UTF8, cancellationToken);
        foreach (var attachment in email.Attachments)
        {
            await File.WriteAllBytesAsync(Path.Combine(destination, Path.GetFileName(attachment.FileName)), attachment.Content, cancellationToken);
        }

        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation(AppResponseMessages.TechnicalLogs.Message021, email.Template, destination);
        }
    }
}