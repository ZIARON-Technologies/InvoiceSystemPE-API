namespace InvoiceSystemPE.Application.Authentication;

/// <summary>Desactivar MFA exige la contraseña y un código vigente (o un código de recuperación).</summary>
/// <param name="CurrentPassword">Contraseña actual (reautenticación).</param>
/// <param name="Code">Código de la aplicación o un código de recuperación.</param>
public sealed record RequestDeactivateMfa(string CurrentPassword, string Code);