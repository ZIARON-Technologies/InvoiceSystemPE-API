namespace InvoiceSystemPE.Application.Authentication;

/// <summary>Código del segundo factor para completar el inicio de sesión.</summary>
/// <param name="Challenge">Desafío recibido al validar la contraseña.</param>
/// <param name="Code">Seis dígitos de la aplicación autenticadora o un código de recuperación.</param>
public sealed record SecondFactorCommand(Guid Challenge, string Code);