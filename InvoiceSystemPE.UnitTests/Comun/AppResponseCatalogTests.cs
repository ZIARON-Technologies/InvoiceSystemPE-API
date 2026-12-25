using System.Reflection;

using InvoiceSystemPE.Common;

namespace InvoiceSystemPE.UnitTests.Comun;

/// <summary>
/// Estructura de los catálogos de mensajes y códigos, que están repartidos en un archivo por categoría
/// (<c>InvoiceSystemPE.Common/AppResponseMessages</c> y <c>AppResponseCodes</c>).
/// </summary>
[TestFixture]
public sealed class AppResponseCatalogTests
{
    private const BindingFlags Constantes = BindingFlags.Public | BindingFlags.Static;

    /// <summary>Cada categoría de mensajes tiene su categoría de códigos con el mismo nombre, y al revés.</summary>
    [Test]
    public void Categorias_de_mensajes_y_codigos_coinciden()
    {
        var mensajes = Nombres(typeof(AppResponseMessages));
        var codigos = Nombres(typeof(AppResponseCodes.Messages));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(mensajes, Is.Not.Empty);
            Assert.That(codigos, Is.EquivalentTo(mensajes));
        }
    }

    /// <summary>Las categorías siguen siendo clases estáticas públicas (la búsqueda por reflexión depende de ello).</summary>
    [Test]
    public void Categorias_son_clases_estaticas_publicas()
    {
        var categorias = typeof(AppResponseMessages).GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic)
            .Concat(typeof(AppResponseCodes.Messages).GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic))
            .Where(tipo => !(tipo.IsNestedPublic && tipo.IsAbstract && tipo.IsSealed))
            .Select(tipo => tipo.FullName)
            .ToList();

        Assert.That(categorias, Is.Empty);
    }

    /// <summary>Cada código vale "Categoría.Constante" y no se repite.</summary>
    [Test]
    public void Codigos_siguen_el_formato_y_no_se_repiten()
    {
        var codigos = typeof(AppResponseCodes.Messages).GetNestedTypes(BindingFlags.Public)
            .SelectMany(categoria => categoria.GetFields(Constantes)
                .Where(campo => campo.IsLiteral)
                .Select(campo => (Esperado: $"{categoria.Name}.{campo.Name}", Valor: (string)campo.GetRawConstantValue())))
            .ToList();
        var malFormados = codigos.Where(x => x.Valor != x.Esperado).Select(x => x.Esperado).ToList();
        var repetidos = codigos.GroupBy(x => x.Valor).Where(g => g.Count() > 1).Select(g => g.Key).ToList();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(codigos, Is.Not.Empty);
            Assert.That(malFormados, Is.Empty);
            Assert.That(repetidos, Is.Empty);
        }
    }

    /// <summary>
    /// <see cref="AppResponseCodes.FindMessageCode"/> devuelve el código de cada texto único, y null para los textos
    /// repetidos en el catálogo (ambiguos), los vacíos y los que no están catalogados.
    /// </summary>
    [Test]
    public void FindMessageCode_resuelve_textos_unicos_y_descarta_ambiguos()
    {
        var textos = typeof(AppResponseMessages).GetNestedTypes(BindingFlags.Public)
            .SelectMany(categoria => categoria.GetFields(Constantes)
                .Where(campo => campo.IsLiteral && campo.FieldType == typeof(string))
                .Select(campo => (Codigo: $"{categoria.Name}.{campo.Name}", Texto: (string)campo.GetRawConstantValue())))
            .ToList();
        var veces = textos.GroupBy(x => x.Texto, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Count(), StringComparer.Ordinal);
        var errores = textos
            .Where(x => AppResponseCodes.FindMessageCode(x.Texto) != (veces[x.Texto] == 1 ? x.Codigo : null))
            .Select(x => x.Codigo)
            .ToList();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(errores, Is.Empty);
            Assert.That(AppResponseCodes.FindMessageCode(AppResponseMessages.Webhook.NotFound), Is.EqualTo(AppResponseCodes.Messages.Webhook.NotFound));
            Assert.That(AppResponseCodes.FindMessageCode(AppResponseMessages.SharedErrors.OperatorUnavailable), Is.Null);
            Assert.That(AppResponseCodes.FindMessageCode(null), Is.Null);
            Assert.That(AppResponseCodes.FindMessageCode(string.Empty), Is.Null);
            Assert.That(AppResponseCodes.FindMessageCode("Texto que no está en el catálogo."), Is.Null);
        }
    }

    private static List<string> Nombres(Type catalogo) => [.. catalogo.GetNestedTypes(BindingFlags.Public).Select(tipo => tipo.Name)];
}