namespace InvoiceSystemPE.Domain.Email;

/// <summary>Enlace para confirmar el correo de la cuenta.</summary>
/// <param name="Recipient">Correo de destino.</param>
/// <param name="Name">Nombre con el que se saluda.</param>
/// <param name="Token">Token de un solo uso (viaja en el fragmento del enlace).</param>
/// <param name="ValidityMinutes">Minutos que vale el enlace.</param>
public sealed record ConfirmationEmail(string Recipient, string Name, string Token, int ValidityMinutes) : EmailMessage(Recipient, Name);