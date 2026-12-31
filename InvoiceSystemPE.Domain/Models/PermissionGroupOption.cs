namespace InvoiceSystemPE.Domain.Models;

/// <summary>
/// Grupo de permisos con su nombre en el idioma pedido.
/// </summary>
/// <param name="Code">Código estable del grupo ("sales").</param>
/// <param name="Name">Nombre para mostrar.</param>
/// <param name="Permissions">Permisos del grupo, en orden.</param>
public sealed record PermissionGroupOption(string Code, string Name, IReadOnlyList<PermissionOption> Permissions);