using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Catálogo de permisos de empresa y perfiles predefinidos (tablas <c>Security.PermissionGroup</c>,
/// <c>Security.Permission</c> y <c>Security.RoleTemplate</c>), con sus textos en el idioma pedido.
/// </summary>
public interface IPermissionCatalogRepository
{
    /// <summary>
    /// Códigos de todos los permisos de empresa, en el orden de la pantalla.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Los códigos de los permisos.</returns>
    Task<IReadOnlyList<string>> GetCodesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Grupos de permisos con sus nombres en el idioma indicado.
    /// </summary>
    /// <param name="language">Código BCP 47 del idioma.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Los grupos con sus permisos.</returns>
    Task<IReadOnlyList<PermissionGroupOption>> GetGroupsAsync(string language, CancellationToken cancellationToken = default);

    /// <summary>
    /// Perfiles predefinidos con sus nombres en el idioma indicado.
    /// </summary>
    /// <param name="language">Código BCP 47 del idioma.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Los perfiles predefinidos, en orden.</returns>
    Task<IReadOnlyList<RoleTemplateOption>> GetRoleTemplatesAsync(string language, CancellationToken cancellationToken = default);
}