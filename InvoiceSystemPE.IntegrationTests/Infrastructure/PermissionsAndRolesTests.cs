using InvoiceSystemPE.Application.Authentication;
using InvoiceSystemPE.Application.Documents;
using InvoiceSystemPE.Application.Security;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.Domain.Email;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.Email;
using InvoiceSystemPE.WebAPI.Security;
using Microsoft.Extensions.Logging.Abstractions;

namespace InvoiceSystemPE.IntegrationTests.Infrastructure;

/// <summary>
/// Permisos que pide cada emisión e invitación por correo a quien no tiene cuenta.
/// </summary>
[TestFixture]
public sealed class PermissionsAndRolesTests
{
    private static readonly string[] OnlyIssue = [Permissions.DocumentsIssue];

    private static readonly string[] NoteOnly = [Permissions.NotesIssue];

    private static readonly string[] YNotesVoid = [Permissions.NotesIssue, Permissions.DocumentsVoid];

    /// <summary>Facturas y boletas, notas y notas que anulan una venta piden permisos distintos.</summary>
    [Test]
    public void Each_issuance_asks_its_permission()
    {
        static IReadOnlyList<string> Required(string type, string reason = null) =>
            IssuancePermissions.Required(new IssuanceData(type, "X001", null, null, [], 0, null, null, null, null, null, null,
                Note: reason is null ? null : new NoteData(Guid.NewGuid(), reason, "Prueba")));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Required("01"), Is.EqualTo(OnlyIssue));
            Assert.That(Required("03"), Is.EqualTo(OnlyIssue));
            Assert.That(Required("07", "04"), Is.EqualTo(NoteOnly), "Un descuento no anula la venta.");
            Assert.That(Required("07", "01"), Is.EqualTo(YNotesVoid));
            Assert.That(Required("07", "06"), Is.EqualTo(YNotesVoid));
            Assert.That(Required("08", "01"), Is.EqualTo(NoteOnly));
        }
    }

    /// <summary>
    /// La invitación deja en el usuario solo el hash del enlace, con su vencimiento, y el correo lleva el token en el
    /// fragmento, el nombre de la empresa y de quien invita (escapados).
    /// </summary>
    [Test]
    public void The_invitation_carries_a_link_of_a_only_use()
    {
        var user = new AppUser { Email = "luis@ejemplo.pe", Names = "Luis" };
        var invitations = new UserInvitations(new NullEmail(), new EmailOptions { TokenValidityMinutes = 1440 }, TimeProvider.System, NullLogger<UserInvitations>.Instance);

        var token = invitations.Prepare(user);
        var templates = new EmailTemplateRenderer(new EmailSubmissionOptions { SenderName = "InvoiceSystem", ApplicationUrl = "https://app.ejemplo.pe", SupportEmail = "soporte@ejemplo.pe" });
        var email = templates.Build(new InvitationEmail(user.Email, "Luis", "Ferretería <El Martillo>", "Ana Díaz", token, 1440));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(user.PasswordRecoveryTokenHash, Is.EqualTo(SingleUseTokens.Hash(token)));
            Assert.That(user.PasswordRecoveryTokenExpiresAt, Is.GreaterThan(DateTime.UtcNow.AddHours(23)));
            Assert.That(email.Subject, Does.Contain("Ferretería <El Martillo>"));
            Assert.That(email.Text, Does.Contain($"https://app.ejemplo.pe/auth/reset-password#token={token}"));
            Assert.That(email.Html, Does.Contain("&lt;El Martillo&gt;").And.Not.Contain("<El Martillo>"));
            Assert.That(email.Text, Does.Contain("Ana Díaz").And.Contain("Ferretería <El Martillo>"));
            Assert.That(email.Html, Does.Not.Contain("?token="));
        }
    }

    /// <summary>Correo que no envía nada.</summary>
    private sealed class NullEmail : IEmailService
    {
        /// <summary>Hay proveedor de correo para enviar invitaciones.</summary>
        public bool Available => true;

        /// <summary>Arma el mensaje con su plantilla y lo entrega.</summary>
        /// <param name="message">Mensaje a enviar; su tipo decide la plantilla.</param>
        /// <param name="cancellationToken">Cancela la operación.</param>
        /// <returns>Una tarea que termina al entregar el mensaje al medio de envío.</returns>
        public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }
    }
}