using System.Globalization;
using System.Text.Json;
using InvoiceSystemPE.Common.Catalogs;

namespace InvoiceSystemPE.UnitTests.Seed;

/// <summary>
/// Datos de los scripts de semilla ya interpretados, para las pruebas y los dobles de repositorio.
/// </summary>
internal static class SeedData
{
    /// <summary>
    /// Script de los catálogos del Anexo 8.
    /// </summary>
    public const string CatalogsFile = "01-sunat-catalogs.sql";

    /// <summary>
    /// Script de los códigos de producto (catálogo 25).
    /// </summary>
    public const string ProductsFile = "02-sunat-products.sql";

    /// <summary>
    /// Script del ubigeo.
    /// </summary>
    public const string UbigeoFile = "03-ubigeo.sql";

    /// <summary>
    /// Script de los códigos de retorno de SUNAT.
    /// </summary>
    public const string ResponseCodesFile = "04-sunat-response-codes.sql";

    /// <summary>
    /// Script de los idiomas y textos.
    /// </summary>
    public const string LocalizationFile = "05-localization.sql";

    /// <summary>
    /// Script de los grupos de permisos, permisos y perfiles predefinidos.
    /// </summary>
    public const string SecurityFile = "06-security.sql";

    /// <summary>
    /// Script de los planes de suscripción y sus beneficios.
    /// </summary>
    public const string PlansFile = "07-subscription-plans.sql";

    /// <summary>
    /// Catálogos por número, leídos una vez.
    /// </summary>
    private static readonly Lazy<Dictionary<string, SunatCatalogData>> LoadedCatalogs = new(LoadCatalogs);

    /// <summary>
    /// Códigos de producto con su descripción, leídos una vez.
    /// </summary>
    private static readonly Lazy<Dictionary<string, string>> LoadedProducts = new(() =>
        SeedScripts.Rows(ProductsFile, "[Catalog].[SunatProduct]").ToDictionary(r => r["Code"], r => r["Description"], StringComparer.Ordinal));

    /// <summary>
    /// Códigos de retorno de SUNAT con su descripción, leídos una vez.
    /// </summary>
    private static readonly Lazy<Dictionary<string, string>> LoadedResponseCodes = new(() =>
        SeedScripts.Rows(ResponseCodesFile, "[Catalog].[SunatResponseCode]").ToDictionary(r => r["Code"], r => r["Description"], StringComparer.Ordinal));

    /// <summary>
    /// Catálogos del Anexo 8.
    /// </summary>
    public static IReadOnlyCollection<SunatCatalogData> Catalogs => LoadedCatalogs.Value.Values;

    /// <summary>
    /// Códigos de producto (catálogo 25) con su descripción.
    /// </summary>
    public static IReadOnlyDictionary<string, string> Products => LoadedProducts.Value;

    /// <summary>
    /// Códigos de retorno de SUNAT con su descripción.
    /// </summary>
    public static IReadOnlyDictionary<string, string> ResponseCodes => LoadedResponseCodes.Value;

    /// <summary>
    /// Ubigeos del INEI.
    /// </summary>
    public static IReadOnlyList<IReadOnlyDictionary<string, string>> Ubigeos => SeedScripts.Rows(UbigeoFile, "[Catalog].[Ubigeo]");

    /// <summary>
    /// Idiomas de la carga inicial.
    /// </summary>
    public static IReadOnlyList<IReadOnlyDictionary<string, string>> Languages => SeedScripts.Rows(LocalizationFile, "[Localization].[Language]");

    /// <summary>
    /// Claves de texto con su área.
    /// </summary>
    public static IReadOnlyList<IReadOnlyDictionary<string, string>> TextEntries => SeedScripts.Rows(LocalizationFile, "[Localization].[TextEntry]");

    /// <summary>
    /// Traducciones (clave, idioma y valor).
    /// </summary>
    public static IReadOnlyList<IReadOnlyDictionary<string, string>> Translations => SeedScripts.Rows(LocalizationFile, "[Localization].[TextTranslation]");

    /// <summary>
    /// Grupos de permisos (código y orden).
    /// </summary>
    public static IReadOnlyList<IReadOnlyDictionary<string, string>> PermissionGroups => SeedScripts.Rows(SecurityFile, "[Security].[PermissionGroup]");

    /// <summary>
    /// Permisos (código, grupo y orden).
    /// </summary>
    public static IReadOnlyList<IReadOnlyDictionary<string, string>> Permissions => SeedScripts.Rows(SecurityFile, "[Security].[Permission]");

    /// <summary>
    /// Perfiles predefinidos (código, administrador y orden).
    /// </summary>
    public static IReadOnlyList<IReadOnlyDictionary<string, string>> RoleTemplates => SeedScripts.Rows(SecurityFile, "[Security].[RoleTemplate]");

    /// <summary>
    /// Permisos de cada perfil predefinido.
    /// </summary>
    public static IReadOnlyList<IReadOnlyDictionary<string, string>> RoleTemplatePermissions => SeedScripts.Rows(SecurityFile, "[Security].[RoleTemplatePermission]");

    /// <summary>
    /// Planes de suscripción.
    /// </summary>
    public static IReadOnlyList<IReadOnlyDictionary<string, string>> Plans => SeedScripts.Rows(PlansFile, "[Platform].[SubscriptionPlan]");

    /// <summary>
    /// Beneficios de cada plan.
    /// </summary>
    public static IReadOnlyList<IReadOnlyDictionary<string, string>> PlanBenefits => SeedScripts.Rows(PlansFile, "[Platform].[PlanBenefit]");

    /// <summary>
    /// Traducciones de los planes (plan, idioma, nombre y descripción).
    /// </summary>
    public static IReadOnlyList<IReadOnlyDictionary<string, string>> PlanTranslations => SeedScripts.Rows(PlansFile, "[Platform].[PlanTranslation]");

    /// <summary>
    /// Beneficios traducidos (plan, idioma, orden y texto).
    /// </summary>
    public static IReadOnlyList<IReadOnlyDictionary<string, string>> PlanTranslationBenefits => SeedScripts.Rows(PlansFile, "[Platform].[PlanTranslationBenefit]");

    /// <summary>
    /// Textos de un idioma por clave.
    /// </summary>
    /// <param name="language">Código BCP 47 del idioma.</param>
    /// <returns>Los textos por clave.</returns>
    public static IReadOnlyDictionary<string, string> Texts(string language)
    {
        return Translations.Where(t => t["Language"] == language).ToDictionary(t => t["Key"], t => t["Value"], StringComparer.Ordinal);
    }

    /// <summary>
    /// Un catálogo por su número.
    /// </summary>
    /// <param name="number">Número del catálogo ("07").</param>
    /// <returns>El catálogo.</returns>
    public static SunatCatalogData Catalog(string number)
    {
        return LoadedCatalogs.Value.TryGetValue(number, out var catalog)
            ? catalog
            : throw new KeyNotFoundException($"No existe el catálogo SUNAT N.° {number}.");
    }

    /// <summary>
    /// Un código de un catálogo.
    /// </summary>
    /// <param name="number">Número del catálogo.</param>
    /// <param name="code">Código buscado.</param>
    /// <returns>El código, o <c>null</c> si no existe.</returns>
    public static SunatCatalogDataItem Item(string number, string code)
    {
        return code is not null && LoadedCatalogs.Value.TryGetValue(number, out var catalog)
            ? catalog.Items.FirstOrDefault(i => i.Code == code)
            : null;
    }

    /// <summary>
    /// Indica si el código existe y está vigente en la fecha.
    /// </summary>
    /// <param name="number">Número del catálogo.</param>
    /// <param name="code">Código buscado.</param>
    /// <param name="date">Fecha de referencia.</param>
    /// <returns><c>true</c> si es válido en esa fecha.</returns>
    public static bool IsValid(string number, string code, DateOnly date)
    {
        return Item(number, code)?.IsCurrent(date) ?? false;
    }

    /// <summary>
    /// Arma los catálogos con sus códigos en el orden del script.
    /// </summary>
    /// <returns>Los catálogos por número.</returns>
    private static Dictionary<string, SunatCatalogData> LoadCatalogs()
    {
        var items = SeedScripts.Rows(CatalogsFile, "[Catalog].[SunatCatalogItem]")
            .GroupBy(r => r["CatalogNumber"], StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.OrderBy(r => int.Parse(r["Order"], CultureInfo.InvariantCulture)).Select(ToItem).ToList(), StringComparer.Ordinal);

        return SeedScripts.Rows(CatalogsFile, "[Catalog].[SunatCatalog]")
            .ToDictionary(
                r => r["Number"],
                r => new SunatCatalogData(r["Number"], r["Name"], items.TryGetValue(r["Number"], out var list) ? list : []),
                StringComparer.Ordinal);
    }

    /// <summary>
    /// Convierte una fila del script en un código de catálogo.
    /// </summary>
    /// <param name="row">Valor de entrada 'row'.</param>
    /// <returns>El código.</returns>
    private static SunatCatalogDataItem ToItem(IReadOnlyDictionary<string, string> row)
    {
        Dictionary<string, string> extras = [with(StringComparer.OrdinalIgnoreCase)];
        if (row["Extras"] is { } json)
        {
            foreach (var (key, value) in JsonSerializer.Deserialize<Dictionary<string, string>>(json))
            {
                extras[key] = value;
            }
        }

        return new SunatCatalogDataItem(row["Code"], row["Description"], extras, Date(row["ValidFrom"]), Date(row["ValidUntil"]));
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