using Azure;
using Azure.Communication.Email;
using Azure.Identity;
using InvoiceSystemPE.Common;
using Microsoft.Extensions.Logging;

namespace InvoiceSystemPE.Infrastructure.Email;

/// <summary>
/// Envía los correos con Azure Communication Services (Email). El remitente (<see cref="EmailSubmissionOptions.Sender"/>)
/// debe pertenecer a un dominio verificado en el recurso; el nombre visible se configura en ese remitente.
/// </summary>
/// <remarks>
/// Se espera solo a que el servicio acepte el mensaje (<see cref="WaitUntil.Started"/>), no a la entrega: así crear la
/// cuenta o pedir un código no tarda lo que tarda el correo en llegar. Un rechazo del servicio lanza la excepción.
/// </remarks>
public sealed class AzureEmailSender(EmailClient client, EmailSubmissionOptions options, ILogger<AzureEmailSender> logger) : IEmailSender
{
    /// <summary>Hay proveedor de correo para enviar invitaciones.</summary>
    public bool Available => true;

    /// <summary>Entrega el correo armado.</summary>
    /// <param name="email">Correo a entregar.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Una tarea que termina al entregarlo.</returns>
    public async Task SendAsync(OutgoingEmail email, CancellationToken cancellationToken = default)
    {
        var operation = await client.SendAsync(WaitUntil.Started, CreateMessage(email, options.Sender), cancellationToken);
        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation(AppResponseMessages.TechnicalLogs.Message054, email.Template, operation.Id);
        }
    }

    /// <summary>Convierte el correo armado al mensaje del servicio (HTML, texto plano y adjuntos).</summary>
    /// <param name="email">Correo armado con su plantilla.</param>
    /// <param name="sender">Dirección remitente verificada.</param>
    /// <returns>El mensaje listo para enviar.</returns>
    public static EmailMessage CreateMessage(OutgoingEmail email, string sender)
    {
        var content = new EmailContent(email.Subject) { Html = email.Html, PlainText = email.Text };
        var message = new EmailMessage(sender, email.Recipient, content);
        foreach (var attachment in email.Attachments)
        {
            message.Attachments.Add(new EmailAttachment(Path.GetFileName(attachment.FileName), attachment.ContentType, BinaryData.FromBytes(attachment.Content)));
        }

        return message;
    }

    /// <summary>
    /// Crea el cliente: con la cadena de conexión si está configurada (User Secrets o Key Vault) o, si no, con el
    /// endpoint y la identidad de Azure (identidad administrada en Azure; tu sesión de Azure CLI o Visual Studio en local).
    /// </summary>
    /// <param name="azure">Opciones de Azure Communication Services.</param>
    /// <returns>El cliente de correo.</returns>
    public static EmailClient CreateCustomer(AzureEmailOptions azure)
    {
        ArgumentNullException.ThrowIfNull(azure);
        return string.IsNullOrWhiteSpace(azure.ConnectionString)
            ? new EmailClient(new Uri(azure.Endpoint), new DefaultAzureCredential())
            : new EmailClient(azure.ConnectionString);
    }
}