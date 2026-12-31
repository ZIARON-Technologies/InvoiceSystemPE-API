namespace InvoiceSystemPE.Domain.Email;

/// <summary>Invitación a una persona sin cuenta: enlace para crear su contraseña y entrar a la empresa.</summary>
/// <param name="Recipient">Correo de destino.</param>
/// <param name="Name">Nombre con el que se saluda.</param>
/// <param name="Company">Razón social de la empresa a la que se le da acceso.</param>
/// <param name="Inviter">Nombre de quien la invita.</param>
/// <param name="Token">Token de un solo uso (viaja en el fragmento del enlace).</param>
/// <param name="ValidityMinutes">Minutos que vale el enlace.</param>
public sealed record InvitationEmail(string Recipient, string Name, string Company, string Inviter, string Token, int ValidityMinutes) : EmailMessage(Recipient, Name);