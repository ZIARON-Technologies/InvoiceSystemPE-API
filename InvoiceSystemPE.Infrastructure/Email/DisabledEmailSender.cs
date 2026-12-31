using InvoiceSystemPE.Common;
using Microsoft.Extensions.Logging;

namespace InvoiceSystemPE.Infrastructure.Email;

/// <summary>Sin proveedor: no entrega nada y no registra destinatarios, enlaces ni códigos.</summary>
public sealed class DisabledEmailSender(ILogger<DisabledEmailSender> logger) : IEmailSender
{
    /// <summary>Hay proveedor de correo para enviar invitaciones.</summary>
    public bool Available => false;

    /// <summary>Entrega el correo armado.</summary>
    /// <param name="email">Correo a entregar.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Una tarea que termina al entregarlo.</returns>
    public Task SendAsync(OutgoingEmail email, CancellationToken cancellationToken = default)
    {
        logger.LogWarning(AppResponseMessages.TechnicalLogs.Message022, email.Template);
        return Task.CompletedTask;
    }
}