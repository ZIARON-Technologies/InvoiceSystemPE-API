using System.Globalization;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Models;
using InvoiceSystemPE.UnitTests.Seed;

namespace InvoiceSystemPE.UnitTests.TestDoubles;

/// <summary>
/// Catálogo de permisos y perfiles predefinidos leído de los scripts de semilla.
/// </summary>
internal sealed class SeedPermissionCatalog : IPermissionCatalogRepository
{
    /// <summary>
    /// Códigos de todos los permisos, en orden.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Los códigos.</returns>
    public Task<IReadOnlyList<string>> GetCodesAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<string> codes = [.. Ordered().Select(p => p["Code"])];

        return Task.FromResult(codes);
    }

    /// <summary>
    /// Grupos de permisos con sus textos.
    /// </summary>
    /// <param name="language">Código BCP 47 del idioma.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Los grupos.</returns>
    public Task<IReadOnlyList<PermissionGroupOption>> GetGroupsAsync(string language, CancellationToken cancellationToken = default)
    {
        var texts = SeedData.Texts(language);
        IReadOnlyList<PermissionGroupOption> groups = [.. SeedData.PermissionGroups
            .OrderBy(g => Number(g["SortOrder"]))
            .Select(g => new PermissionGroupOption(
                g["Code"],
                texts[$"PermissionGroup.{g["Code"]}"],
                [.. Ordered().Where(p => p["GroupCode"] == g["Code"]).Select(p => new PermissionOption(p["Code"], texts[$"Permission.{p["Code"]}.Name"], texts[$"Permission.{p["Code"]}.Description"]))]))];

        return Task.FromResult(groups);
    }

    /// <summary>
    /// Perfiles predefinidos con sus textos.
    /// </summary>
    /// <param name="language">Código BCP 47 del idioma.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Los perfiles.</returns>
    public Task<IReadOnlyList<RoleTemplateOption>> GetRoleTemplatesAsync(string language, CancellationToken cancellationToken = default)
    {
        var texts = SeedData.Texts(language ?? "es-PE");
        IReadOnlyList<RoleTemplateOption> templates = [.. SeedData.RoleTemplates
            .OrderBy(t => Number(t["SortOrder"]))
            .Select(t => new RoleTemplateOption(
                t["Code"],
                texts[$"RoleTemplate.{t["Code"]}.Name"],
                texts[$"RoleTemplate.{t["Code"]}.Description"],
                t["IsAdmin"] == "1",
                [.. SeedData.RoleTemplatePermissions.Where(p => p["RoleCode"] == t["Code"]).Select(p => p["PermissionCode"])]))];

        return Task.FromResult(templates);
    }

    /// <summary>
    /// Permisos ordenados por grupo y orden.
    /// </summary>
    /// <returns>Las filas de permisos.</returns>
    private static List<IReadOnlyDictionary<string, string>> Ordered()
    {
        var groupOrder = SeedData.PermissionGroups.ToDictionary(g => g["Code"], g => Number(g["SortOrder"]), StringComparer.Ordinal);

        return [.. SeedData.Permissions.OrderBy(p => groupOrder[p["GroupCode"]]).ThenBy(p => Number(p["SortOrder"]))];
    }

    /// <summary>
    /// Número entero del script.
    /// </summary>
    /// <param name="value">Valor de entrada 'value'.</param>
    /// <returns>El número.</returns>
    private static int Number(string value)
    {
        return int.Parse(value, CultureInfo.InvariantCulture);
    }
}