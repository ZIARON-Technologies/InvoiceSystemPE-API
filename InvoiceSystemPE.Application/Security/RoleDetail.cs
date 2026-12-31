namespace InvoiceSystemPE.Application.Security;

/// <summary>
/// Perfil de la cuenta con sus permisos y cuántos usuarios lo tienen.
/// </summary>
public sealed record RoleDetail(
    Guid PublicId,
    string Name,
    string Description,
    bool IsAdmin,
    bool IsPredefined,
    IReadOnlyList<string> Permissions,
    int Users);