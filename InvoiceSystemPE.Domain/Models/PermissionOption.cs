namespace InvoiceSystemPE.Domain.Models;

/// <summary>
/// Permiso con su nombre y descripción en el idioma pedido.
/// </summary>
/// <param name="Code">Código estable del permiso ("documents.issue").</param>
/// <param name="Name">Nombre para mostrar.</param>
/// <param name="Description">Qué permite hacer.</param>
public sealed record PermissionOption(string Code, string Name, string Description);