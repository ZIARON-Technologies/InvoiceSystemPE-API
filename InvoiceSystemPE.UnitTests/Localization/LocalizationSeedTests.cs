using InvoiceSystemPE.Common.Localization;
using InvoiceSystemPE.UnitTests.Seed;
using System.Text.RegularExpressions;

namespace InvoiceSystemPE.UnitTests.Localization;

/// <summary>
/// Coherencia entre los mensajes del código y el script de textos (<c>database/seed/05-localization.sql</c>).
/// </summary>
[TestFixture]
public partial class LocalizationSeedTests
{
    /// <summary>
    /// Categorías de claves que nombran datos de tablas, no mensajes del código.
    /// </summary>
    private static readonly string[] DataCategories = ["PermissionGroup", "Permission", "RoleTemplate"];

    /// <summary>
    /// Cada mensaje traducible del código tiene su fila en español, idéntica al código, y su traducción al inglés; y el
    /// script no trae mensajes que ya no existen.
    /// </summary>
    [Test]
    public void Every_code_message_is_in_the_seed_in_both_languages()
    {
        var spanish = SeedData.Texts("es-PE");
        var english = SeedData.Texts("en-US");
        var messages = DefaultMessages.All;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(messages, Has.Count.GreaterThan(1000));
            Assert.That(messages.Keys.Where(k => !spanish.ContainsKey(k)).ToList(), Is.Empty, "Mensajes sin fila es-PE en el script.");
            Assert.That(messages.Where(m => spanish.TryGetValue(m.Key, out var value) && value != m.Value).Select(m => m.Key).ToList(), Is.Empty, "Filas es-PE distintas del texto del código.");
            Assert.That(messages.Keys.Where(k => !english.ContainsKey(k)).ToList(), Is.Empty, "Mensajes sin traducción al inglés.");
            Assert.That(spanish.Keys.Where(k => !messages.ContainsKey(k) && TextAreas.AreaOf(k) != TextAreas.Ui && !IsDataText(k)).ToList(), Is.Empty, "Textos de mensajes que ya no existen.");
        }
    }

    /// <summary>
    /// Las traducciones conservan los marcadores (<c>{0}</c>, <c>{{Name}}</c>).
    /// </summary>
    [Test]
    public void Translations_keep_the_placeholders()
    {
        var spanish = SeedData.Texts("es-PE");
        var mismatches = SeedData.Texts("en-US")
            .Where(t => spanish.TryGetValue(t.Key, out var value) && !Placeholders(value).SequenceEqual(Placeholders(t.Value)))
            .Select(t => t.Key)
            .ToList();

        Assert.That(mismatches, Is.Empty);
    }

    /// <summary>
    /// Los textos fiscales y técnicos no se traducen ni van en el script.
    /// </summary>
    [Test]
    public void Fiscal_and_technical_texts_are_not_in_the_seed()
    {
        var keys = SeedData.TextEntries.Select(e => e["Key"]).ToList();

        Assert.That(keys.Where(k => k.StartsWith("DocumentLabels.", StringComparison.Ordinal) || k.StartsWith("TechnicalLogs.", StringComparison.Ordinal)), Is.Empty);
    }

    /// <summary>
    /// Cada clave del script está en el área que le corresponde.
    /// </summary>
    [Test]
    public void Every_entry_is_in_its_area()
    {
        var wrong = SeedData.TextEntries.Where(e => e["Area"] != TextAreas.AreaOf(e["Key"])).Select(e => e["Key"]).ToList();

        Assert.That(wrong, Is.Empty);
    }

    /// <summary>
    /// El script trae el español de Perú como idioma por defecto.
    /// </summary>
    [Test]
    public void Spanish_is_the_default_language()
    {
        var defaults = SeedData.Languages.Where(l => l["IsDefault"] == "1").Select(l => l["Code"]).ToList();

        Assert.That(defaults, Is.EqualTo(new List<string> { LanguageCodes.Default }));
    }

    /// <summary>
    /// El área se deduce de la categoría de la clave.
    /// </summary>
    /// <param name="key">Valor de entrada 'key'.</param>
    /// <param name="area">Valor de entrada 'area'.</param>
    [TestCase("BusinessErrors.NotFound001", "api")]
    [TestCase("EmailBody.ConfirmationButton", "email")]
    [TestCase("ui.menu.documents", "ui")]
    public void Area_comes_from_the_category(string key, string area)
    {
        Assert.That(TextAreas.AreaOf(key), Is.EqualTo(area));
    }

    /// <summary>
    /// El idioma pedido se busca entre los idiomas activos: exacto o el mismo idioma de otra región.
    /// </summary>
    /// <param name="requested">Valor de entrada 'requested'.</param>
    /// <param name="expected">Valor de entrada 'expected'.</param>
    [TestCase("es-PE", "es-PE")]
    [TestCase("EN-us", "en-US")]
    [TestCase("en-GB", "en-US")]
    [TestCase("es", "es-PE")]
    [TestCase("fr-FR", null)]
    [TestCase("", null)]
    public void Language_codes_match_the_active_ones(string requested, string expected)
    {
        Assert.That(LanguageCodes.Match(requested, ["es-PE", "en-US"]), Is.EqualTo(expected));
    }

    /// <summary>
    /// Indica si la clave nombra un dato de una tabla (grupos de permisos, permisos y perfiles predefinidos) y no un
    /// mensaje del código.
    /// </summary>
    /// <param name="key">Valor de entrada 'key'.</param>
    /// <returns><c>true</c> si es un texto de datos.</returns>
    private static bool IsDataText(string key)
    {
        return DataCategories.Contains(key.Split('.', 2)[0]);
    }

    /// <summary>
    /// Marcadores de un texto, ordenados.
    /// </summary>
    /// <param name="text">Valor de entrada 'text'.</param>
    /// <returns>Los marcadores.</returns>
    private static List<string> Placeholders(string text)
    {
        return [.. Placeholder().Matches(text).Select(m => m.Value).OrderBy(v => v, StringComparer.Ordinal)];
    }

    /// <summary>
    /// Marcador de formato (<c>{0}</c>) o de plantilla (<c>{{Name}}</c>).
    /// </summary>
    /// <returns>La expresión regular.</returns>
    [GeneratedRegex(@"\{\{?[^{}]+\}\}?")]
    private static partial Regex Placeholder();
}