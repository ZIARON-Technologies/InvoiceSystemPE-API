namespace InvoiceSystemPE.Application.Security;

/// <summary>
/// Perfil asignado a un usuario.
/// </summary>
/// <param name="PublicId">Identificador público.</param>
/// <param name="Name">Nombre.</param>
public sealed record RoleSummary(Guid PublicId, string Name);