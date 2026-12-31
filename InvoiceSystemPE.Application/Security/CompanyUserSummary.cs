namespace InvoiceSystemPE.Application.Security;

/// <summary>
/// Usuario con acceso a la empresa, para la pantalla de seguridad.
/// </summary>
public sealed record CompanyUserSummary(
    Guid PublicId,
    string Names,
    string PaternalSurname,
    string MaternalSurname,
    string Email,
    RoleSummary Role,
    bool Active,
    DateTime? LastAccess,
    bool MustChangePassword,
    bool IsSameYou,
    bool CanReset = false);