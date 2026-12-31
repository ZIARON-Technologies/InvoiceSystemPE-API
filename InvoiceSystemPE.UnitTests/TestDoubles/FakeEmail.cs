using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Email;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.UnitTests.TestDoubles;

/// <summary>Proveedor de correo controlable para pruebas de autenticación: guarda los mensajes enviados.</summary>
internal sealed class FakeEmail : IEmailService
{
    /// <summary>Hay proveedor de correo para enviar invitaciones.</summary>
    public bool Available { get; set; } = true;

    /// <summary>Mensajes enviados, en orden.</summary>
    public List<EmailMessage> Sent { get; } = [];

    /// <summary>Último token de confirmación solicitado por el servicio.</summary>
    public string ConfirmationToken => Sent.OfType<ConfirmationEmail>().LastOrDefault()?.Token;

    /// <summary>Último token de recuperación solicitado por el servicio.</summary>
    public string RecoveryToken => Sent.OfType<PasswordResetEmail>().LastOrDefault()?.Token;

    /// <summary>Último código corto de recuperación enviado.</summary>
    public string RecoveryCode => Sent.OfType<CodeEmail>().LastOrDefault(c => c.Purpose == VerificationCodePurpose.PasswordRecovery)?.Code;

    /// <summary>Último código para confirmar el correo.</summary>
    public string ConfirmationCode => Sent.OfType<CodeEmail>().LastOrDefault(c => c.Purpose == VerificationCodePurpose.EmailConfirmation)?.Code;

    /// <summary>Arma el mensaje con su plantilla y lo entrega.</summary>
    /// <param name="message">Mensaje a enviar; su tipo decide la plantilla.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Una tarea que termina al entregar el mensaje al medio de envío.</returns>
    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        Sent.Add(message);
        return Task.CompletedTask;
    }
}