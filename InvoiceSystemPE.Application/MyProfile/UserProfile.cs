namespace InvoiceSystemPE.Application.MyProfile;

/// <summary>
/// Perfil del usuario que inició sesión.
/// </summary>
public sealed record UserProfile(
    Guid PublicId,
    string Names,
    string PaternalSurname,
    string MaternalSurname,
    string Email,
    string Phone,
    bool EmailConfirmed,
    DateTime CreatedAt,
    DateTime? LastAccess,
    string Language);