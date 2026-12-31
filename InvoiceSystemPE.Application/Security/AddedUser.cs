namespace InvoiceSystemPE.Application.Security;

/// <summary>
/// Usuario agregado. <see cref="TemporaryPassword"/> solo viene si se creó la cuenta: se muestra una sola vez y el
/// usuario debe cambiarla al entrar.
/// </summary>
public sealed record AddedUser(CompanyUserSummary User, string TemporaryPassword)
{
    /// <summary>Se le envió una invitación por correo para crear su contraseña (entonces no hay contraseña temporal).</summary>
    public bool SentInvitation { get; init; }
}