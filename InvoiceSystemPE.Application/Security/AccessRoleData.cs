namespace InvoiceSystemPE.Application.Security;

/// <summary>
/// Datos para crear o editar un perfil.
/// </summary>
/// <param name="Name">Nombre.</param>
/// <param name="Description">Descripción.</param>
/// <param name="Permissions">Códigos de los permisos.</param>
public sealed record AccessRoleData(string Name, string Description, IReadOnlyList<string> Permissions);