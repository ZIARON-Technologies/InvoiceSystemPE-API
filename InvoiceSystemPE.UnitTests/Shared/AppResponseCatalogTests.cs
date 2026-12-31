using InvoiceSystemPE.Common;
using System.Reflection;

namespace InvoiceSystemPE.UnitTests.Shared;

/// <summary>
/// Estructura de los catálogos de mensajes y códigos, que están repartidos en un archivo por categoría
/// (<c>InvoiceSystemPE.Common/AppResponseMessages</c> y <c>AppResponseCodes</c>).
/// </summary>
[TestFixture]
public sealed class AppResponseCatalogTests
{
    private const BindingFlags Constants = BindingFlags.Public | BindingFlags.Static;

    /// <summary>Cada categoría de mensajes tiene su categoría de códigos con el mismo nombre, y al revés.</summary>
    [Test]
    public void Categories_of_messages_and_codes_match()
    {
        var messages = Names(typeof(AppResponseMessages));
        var codes = Names(typeof(AppResponseCodes.Messages));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(messages, Is.Not.Empty);
            Assert.That(codes, Is.EquivalentTo(messages));
        }
    }

    /// <summary>Las categorías siguen siendo clases estáticas públicas (la búsqueda por reflexión depende de ello).</summary>
    [Test]
    public void Categories_are_classes_static_public()
    {
        var categories = typeof(AppResponseMessages).GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic)
            .Concat(typeof(AppResponseCodes.Messages).GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic))
            .Where(type => !(type.IsNestedPublic && type.IsAbstract && type.IsSealed))
            .Select(type => type.FullName)
            .ToList();

        Assert.That(categories, Is.Empty);
    }

    /// <summary>Cada código vale "Categoría.Constante" y no se repite.</summary>
    [Test]
    public void Codes_follow_the_format_and_not_repeat()
    {
        var codes = typeof(AppResponseCodes.Messages).GetNestedTypes(BindingFlags.Public)
            .SelectMany(category => category.GetFields(Constants)
                .Where(field => field.IsLiteral)
                .Select(field => (Expected: $"{category.Name}.{field.Name}", Value: (string)field.GetRawConstantValue())))
            .ToList();
        var formedBad = codes.Where(x => x.Value != x.Expected).Select(x => x.Expected).ToList();
        var repeatedItems = codes.GroupBy(x => x.Value).Where(g => g.Count() > 1).Select(g => g.Key).ToList();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(codes, Is.Not.Empty);
            Assert.That(formedBad, Is.Empty);
            Assert.That(repeatedItems, Is.Empty);
        }
    }

    /// <summary>
    /// <see cref="AppResponseCodes.FindMessageCode"/> devuelve el código de cada texto único, y null para los textos
    /// repetidos en el catálogo (ambiguos), los vacíos y los que no están catalogados.
    /// </summary>
    [Test]
    public void Find_message_code_resolves_texts_unique_and_discards_ambiguous()
    {
        var texts = typeof(AppResponseMessages).GetNestedTypes(BindingFlags.Public)
            .SelectMany(category => category.GetFields(Constants)
                .Where(field => field.IsLiteral && field.FieldType == typeof(string))
                .Select(field => (Code: $"{category.Name}.{field.Name}", Text: (string)field.GetRawConstantValue())))
            .ToList();
        var times = texts.GroupBy(x => x.Text, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Count(), StringComparer.Ordinal);
        var errors = texts
            .Where(x => AppResponseCodes.FindMessageCode(x.Text) != (times[x.Text] == 1 ? x.Code : null))
            .Select(x => x.Code)
            .ToList();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(errors, Is.Empty);
            Assert.That(AppResponseCodes.FindMessageCode(AppResponseMessages.Webhook.NotFound), Is.EqualTo(AppResponseCodes.Messages.Webhook.NotFound));
            Assert.That(AppResponseCodes.FindMessageCode(AppResponseMessages.SharedErrors.OperatorUnavailable), Is.Null);
            Assert.That(AppResponseCodes.FindMessageCode(null), Is.Null);
            Assert.That(AppResponseCodes.FindMessageCode(string.Empty), Is.Null);
            Assert.That(AppResponseCodes.FindMessageCode("Texto que no está en el catálogo."), Is.Null);
        }
    }

    private static List<string> Names(Type catalog) => [.. catalog.GetNestedTypes(BindingFlags.Public).Select(type => type.Name)];
}