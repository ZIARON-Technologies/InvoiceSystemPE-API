namespace InvoiceSystemPE.Application.MyProfile;

/// <summary>
/// Contraseña actual y nueva para cambiarla.
/// </summary>
/// <param name="CurrentPassword">Contraseña actual.</param>
/// <param name="NewPassword">Contraseña nueva.</param>
public sealed record PasswordChange(string CurrentPassword, string NewPassword);