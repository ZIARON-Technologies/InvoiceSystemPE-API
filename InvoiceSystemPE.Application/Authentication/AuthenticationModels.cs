namespace InvoiceSystemPE.Application.Authentication;

/// <summary>
/// Datos para crear una cuenta.
/// </summary>
/// <param name="Names">Nombres.</param>
/// <param name="PaternalSurname">Apellido paterno.</param>
/// <param name="MaternalSurname">Apellido materno.</param>
/// <param name="Email">Correo electrónico.</param>
/// <param name="Password">Contraseña.</param>
public sealed record SignUpCommand(string Names, string PaternalSurname, string MaternalSurname, string Email, string Password);