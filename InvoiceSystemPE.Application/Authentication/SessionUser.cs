namespace InvoiceSystemPE.Application.Authentication;

/// <summary>
/// Datos del usuario en la sesión. <see cref="MustChangePassword"/> indica que entró con una contraseña temporal.
/// </summary>
public sealed record SessionUser(Guid PublicId, string Names, string PaternalSurname, string MaternalSurname, string Email, bool EmailConfirmed, bool MustChangePassword)
{
    /// <summary>
    /// Su contraseña tiene más días que el plazo configurado (<c>AccountSecurity:PasswordChangeReminderDays</c>): el
    /// frontend le recomienda cambiarla, sin obligarlo.
    /// </summary>
    public bool RecommendPasswordChange { get; init; }

    /// <summary>
    /// Idioma que eligió en su perfil (BCP 47); el frontend carga sus textos al iniciar la sesión.
    /// </summary>
    public string Language { get; init; } = "es-PE";
}