using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Domain.Email;

/// <summary>Código corto de 6 dígitos (confirmar el correo o recuperar la contraseña).</summary>
/// <param name="Recipient">Correo de destino.</param>
/// <param name="Name">Nombre con el que se saluda.</param>
/// <param name="Purpose">Para qué sirve el código.</param>
/// <param name="Code">El código, que se muestra en el correo.</param>
/// <param name="ValidityMinutes">Minutos que vale el código.</param>
public sealed record CodeEmail(string Recipient, string Name, VerificationCodePurpose Purpose, string Code, int ValidityMinutes) : EmailMessage(Recipient, Name);