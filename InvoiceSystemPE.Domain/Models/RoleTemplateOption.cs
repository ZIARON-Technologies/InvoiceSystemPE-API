namespace InvoiceSystemPE.Domain.Models;

/// <summary>
/// Perfil predefinido con su nombre y descripción en el idioma pedido.
/// </summary>
/// <param name="Code">Código estable del perfil ("seller").</param>
/// <param name="Name">Nombre para mostrar.</param>
/// <param name="Description">Qué hace quien tiene este perfil.</param>
/// <param name="IsAdmin">Indica si es el perfil de administrador (todos los permisos).</param>
/// <param name="Permissions">Códigos de los permisos del perfil.</param>
public sealed record RoleTemplateOption(string Code, string Name, string Description, bool IsAdmin, IReadOnlyList<string> Permissions);