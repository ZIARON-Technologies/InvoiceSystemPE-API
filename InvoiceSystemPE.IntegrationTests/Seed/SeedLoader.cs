using System.Globalization;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.UnitTests.Seed;
using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.IntegrationTests.Seed;

/// <summary>
/// Carga en una base en memoria las filas de los scripts de semilla (<c>database/seed</c>). La base en memoria no
/// ejecuta SQL; en SQL Server los scripts se ejecutan tal cual (ver <c>CatalogTablesSqlTests</c>).
/// </summary>
internal static class SeedLoader
{
    /// <summary>
    /// Carga los catálogos, los productos, el ubigeo y los códigos de retorno de SUNAT.
    /// </summary>
    /// <param name="db">Contexto de la base en memoria.</param>
    /// <returns>Una tarea que termina al guardar.</returns>
    public static async Task LoadCatalogsAsync(AppDbContext db)
    {
        var items = SeedScripts.Rows(SeedData.CatalogsFile, "[Catalog].[SunatCatalogItem]").ToLookup(r => r["CatalogNumber"], StringComparer.Ordinal);
        foreach (var row in SeedScripts.Rows(SeedData.CatalogsFile, "[Catalog].[SunatCatalog]"))
        {
            db.Catalogs.Add(new SunatCatalog
            {
                Number = row["Number"],
                Name = row["Name"],
                Items = items[row["Number"]].Select(i => new SunatCatalogItem
                {
                    Code = i["Code"],
                    Description = i["Description"],
                    Extras = i["Extras"],
                    ValidFrom = Date(i["ValidFrom"]),
                    ValidUntil = Date(i["ValidUntil"]),
                    Order = int.Parse(i["Order"], CultureInfo.InvariantCulture),
                }).ToList(),
            });
        }

        db.SunatProducts.AddRange(SeedData.Products.Select(p => new SunatProduct { Code = p.Key, Description = p.Value }));
        db.Ubigeos.AddRange(SeedData.Ubigeos.Select(u => new Ubigeo { Code = u["Code"], Department = u["Department"], Province = u["Province"], District = u["District"] }));
        db.SunatResponseCodes.AddRange(SeedData.ResponseCodes.Select(c => new SunatResponseCode { Code = c.Key, Description = c.Value }));

        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
    }

    /// <summary>
    /// Carga los idiomas, las claves de texto y sus traducciones.
    /// </summary>
    /// <param name="db">Contexto de la base en memoria.</param>
    /// <returns>Una tarea que termina al guardar.</returns>
    public static async Task LoadTextsAsync(AppDbContext db)
    {
        if (await db.Languages.AnyAsync())
        {
            return;
        }

        var languages = SeedData.Languages.ToDictionary(
            l => l["Code"],
            l => new Language { Code = l["Code"], Name = l["Name"], IsDefault = l["IsDefault"] == "1" },
            StringComparer.Ordinal);
        var entries = SeedData.TextEntries.ToDictionary(e => e["Key"], e => new TextEntry { Key = e["Key"], Area = e["Area"] }, StringComparer.Ordinal);

        foreach (var translation in SeedData.Translations)
        {
            entries[translation["Key"]].Translations.Add(new TextTranslation { Language = languages[translation["Language"]], Value = translation["Value"] });
        }

        db.Languages.AddRange(languages.Values);
        db.TextEntries.AddRange(entries.Values);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
    }

    /// <summary>
    /// Carga los grupos de permisos, los permisos y los perfiles predefinidos, junto con los textos que los nombran.
    /// </summary>
    /// <param name="db">Contexto de la base en memoria.</param>
    /// <returns>Una tarea que termina al guardar.</returns>
    public static async Task LoadSecurityAsync(AppDbContext db)
    {
        await LoadTextsAsync(db);
        if (await db.PermissionGroups.AnyAsync())
        {
            return;
        }

        var groups = SeedData.PermissionGroups.ToDictionary(
            g => g["Code"],
            g => new PermissionGroup { Code = g["Code"], SortOrder = int.Parse(g["SortOrder"], CultureInfo.InvariantCulture) },
            StringComparer.Ordinal);
        var permissions = SeedData.Permissions.ToDictionary(
            p => p["Code"],
            p => new Permission { Code = p["Code"], PermissionGroup = groups[p["GroupCode"]], SortOrder = int.Parse(p["SortOrder"], CultureInfo.InvariantCulture) },
            StringComparer.Ordinal);
        var templates = SeedData.RoleTemplates.ToDictionary(
            t => t["Code"],
            t => new RoleTemplate { Code = t["Code"], IsAdmin = t["IsAdmin"] == "1", SortOrder = int.Parse(t["SortOrder"], CultureInfo.InvariantCulture) },
            StringComparer.Ordinal);
        foreach (var row in SeedData.RoleTemplatePermissions)
        {
            templates[row["RoleCode"]].Permissions.Add(new RoleTemplatePermission { Permission = permissions[row["PermissionCode"]] });
        }

        db.PermissionGroups.AddRange(groups.Values);
        db.Permissions.AddRange(permissions.Values);
        db.RoleTemplates.AddRange(templates.Values);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
    }

    /// <summary>
    /// Carga los planes de suscripción y sus beneficios.
    /// </summary>
    /// <param name="db">Contexto de la base en memoria.</param>
    /// <returns>Una tarea que termina al guardar.</returns>
    public static async Task LoadPlansAsync(AppDbContext db)
    {
        if (await db.Plans.AnyAsync())
        {
            return;
        }

        await LoadTextsAsync(db);
        var languages = await db.Languages.ToDictionaryAsync(l => l.Code, StringComparer.Ordinal);
        var translatedBenefits = SeedData.PlanTranslationBenefits.ToLookup(b => (b["PlanCode"], b["Language"]));
        var translations = SeedData.PlanTranslations.ToLookup(t => t["PlanCode"], StringComparer.Ordinal);

        var benefits = SeedData.PlanBenefits.ToLookup(b => b["PlanCode"], StringComparer.Ordinal);
        foreach (var row in SeedData.Plans)
        {
            db.Plans.Add(new SubscriptionPlan
            {
                Code = row["Code"],
                Name = row["Name"],
                Description = row["Description"],
                MonthlyPrice = decimal.Parse(row["MonthlyPrice"], CultureInfo.InvariantCulture),
                AnnualPrice = decimal.Parse(row["AnnualPrice"], CultureInfo.InvariantCulture),
                Order = short.Parse(row["Order"], CultureInfo.InvariantCulture),
                Recommended = row["Recommended"] == "1",
                MaxCompanies = int.Parse(row["MaxCompanies"], CultureInfo.InvariantCulture),
                MaxUsers = int.Parse(row["MaxUsers"], CultureInfo.InvariantCulture),
                MaxMonthlyDocuments = int.Parse(row["MaxMonthlyDocuments"], CultureInfo.InvariantCulture),
                AllowsApi = row["AllowsApi"] == "1",
                Benefits = benefits[row["Code"]].Select(b => new PlanBenefit { Order = short.Parse(b["Order"], CultureInfo.InvariantCulture), Text = b["Text"] }).ToList(),
                Translations = translations[row["Code"]].Select(t => new PlanTranslation
                {
                    LanguageId = languages[t["Language"]].Id,
                    Name = t["Name"],
                    Description = t["Description"],
                    Benefits = translatedBenefits[(row["Code"], t["Language"])].Select(b => new PlanTranslationBenefit { Order = short.Parse(b["Order"], CultureInfo.InvariantCulture), Text = b["Text"] }).ToList(),
                }).ToList(),
            });
        }

        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
    }

    /// <summary>
    /// Fecha ISO del script, o <c>null</c>.
    /// </summary>
    /// <param name="value">Valor de entrada 'value'.</param>
    /// <returns>La fecha.</returns>
    private static DateOnly? Date(string value)
    {
        return value is null ? null : DateOnly.ParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture);
    }
}