using InvoiceSystemPE.Common.Localization;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Models;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>
/// Lee los permisos y perfiles predefinidos de sus tablas (en caché diez minutos) y sus textos de
/// <see cref="ITextRepository"/>.
/// </summary>
public sealed class PermissionCatalogRepository(AppDbContext db, IMemoryCache cache, ITextRepository texts) : IPermissionCatalogRepository
{
    /// <summary>
    /// Tiempo que se guardan en caché las tablas.
    /// </summary>
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(10);

    /// <summary>
    /// Códigos de todos los permisos de empresa, en el orden de la pantalla.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Los códigos de los permisos.</returns>
    public async Task<IReadOnlyList<string>> GetCodesAsync(CancellationToken cancellationToken = default)
    {
        var groups = await LoadGroupsAsync(cancellationToken);

        return [.. groups.SelectMany(g => g.Permissions)];
    }

    /// <summary>
    /// Grupos de permisos con sus nombres en el idioma indicado.
    /// </summary>
    /// <param name="language">Código BCP 47 del idioma.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Los grupos con sus permisos.</returns>
    public async Task<IReadOnlyList<PermissionGroupOption>> GetGroupsAsync(string language, CancellationToken cancellationToken = default)
    {
        var groups = await LoadGroupsAsync(cancellationToken);
        var names = await TextsAsync(language, cancellationToken);

        return [.. groups.Select(g => new PermissionGroupOption(
            g.Code,
            Text(names, $"PermissionGroup.{g.Code}", g.Code),
            [.. g.Permissions.Select(code => new PermissionOption(code, Text(names, $"Permission.{code}.Name", code), Text(names, $"Permission.{code}.Description", string.Empty)))]))];
    }

    /// <summary>
    /// Perfiles predefinidos con sus nombres en el idioma indicado.
    /// </summary>
    /// <param name="language">Código BCP 47 del idioma.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Los perfiles predefinidos, en orden.</returns>
    public async Task<IReadOnlyList<RoleTemplateOption>> GetRoleTemplatesAsync(string language, CancellationToken cancellationToken = default)
    {
        var templates = await cache.GetOrCreateAsync("role-templates", async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheDuration;

            return await db.RoleTemplates.AsNoTracking()
                .OrderBy(t => t.SortOrder)
                .Select(t => new
                {
                    t.Code,
                    t.IsAdmin,
                    Permissions = t.Permissions.OrderBy(p => p.Permission.PermissionGroup.SortOrder).ThenBy(p => p.Permission.SortOrder).Select(p => p.Permission.Code).ToList(),
                })
                .ToListAsync(cancellationToken);
        }) ?? [];
        var names = await TextsAsync(language, cancellationToken);

        return [.. templates.Select(t => new RoleTemplateOption(
            t.Code,
            Text(names, $"RoleTemplate.{t.Code}.Name", t.Code),
            Text(names, $"RoleTemplate.{t.Code}.Description", string.Empty),
            t.IsAdmin,
            t.Permissions))];
    }

    /// <summary>
    /// Grupos con los códigos de sus permisos, en orden; en caché.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Los grupos.</returns>
    private async Task<List<(string Code, List<string> Permissions)>> LoadGroupsAsync(CancellationToken cancellationToken)
    {
        return await cache.GetOrCreateAsync("permission-groups", async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheDuration;

            var groups = await db.PermissionGroups.AsNoTracking()
                .OrderBy(g => g.SortOrder)
                .Select(g => new { g.Code, Permissions = g.Permissions.OrderBy(p => p.SortOrder).Select(p => p.Code).ToList() })
                .ToListAsync(cancellationToken);

            return groups.Select(g => (g.Code, g.Permissions)).ToList();
        }) ?? [];
    }

    /// <summary>
    /// Textos de la API en el idioma indicado (o en el idioma por defecto si no está disponible).
    /// </summary>
    /// <param name="language">Código BCP 47 del idioma.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Los textos por clave.</returns>
    private async Task<IReadOnlyDictionary<string, string>> TextsAsync(string language, CancellationToken cancellationToken)
    {
        var collection = await texts.GetTextsAsync(language ?? LanguageCodes.Default, TextAreas.Api, cancellationToken)
            ?? await texts.GetTextsAsync(LanguageCodes.Default, TextAreas.Api, cancellationToken);

        return collection?.Texts ?? new Dictionary<string, string>();
    }

    /// <summary>
    /// Texto de una clave, o un valor de respaldo si no existe.
    /// </summary>
    /// <param name="names">Textos por clave.</param>
    /// <param name="key">Clave del texto.</param>
    /// <param name="fallback">Valor si la clave no existe.</param>
    /// <returns>El texto.</returns>
    private static string Text(IReadOnlyDictionary<string, string> names, string key, string fallback)
    {
        return names.TryGetValue(key, out var value) ? value : fallback;
    }
}