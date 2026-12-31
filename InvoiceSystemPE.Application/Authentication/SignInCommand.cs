namespace InvoiceSystemPE.Application.Authentication;

/// <summary>
/// Credenciales para iniciar sesión.
/// </summary>
/// <param name="Email">Correo electrónico.</param>
/// <param name="Password">Contraseña.</param>
public sealed record SignInCommand(string Email, string Password);