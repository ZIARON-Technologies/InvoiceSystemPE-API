namespace InvoiceSystemPE.Application.Authentication;

/// <summary>Contraseña actual y, si la cuenta tiene verificación en dos pasos, su código.</summary>
/// <param name="Password">Contraseña actual.</param>
/// <param name="Code">Código de la aplicación o de recuperación (solo con verificación en dos pasos).</param>
public sealed record ReauthenticationRequest(string Password, string Code);