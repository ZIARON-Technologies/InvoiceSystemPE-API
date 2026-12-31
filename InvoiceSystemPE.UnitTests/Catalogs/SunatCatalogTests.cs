using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.UnitTests.Seed;
using System.Reflection;

namespace InvoiceSystemPE.UnitTests.Catalogs;

/// <summary>
/// Pruebas de sunat catalog.
/// </summary>
[TestFixture]
public class SunatCatalogTests
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Load_the_catalogs_of_annex_8()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(SeedData.Catalogs, Has.Count.GreaterThanOrEqualTo(30));
            Assert.That(SeedScripts.Text(SeedData.CatalogsFile), Does.Contain("Reglas de validación"));
            Assert.That(SeedData.Catalogs.All(c => c.Items.Count > 0), Is.True);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="catalog">Valor de entrada 'catalog'.</param>
    /// <param name="code">Valor de entrada 'code'.</param>
    /// <param name="expected">Valor de entrada 'expected'.</param>
    [TestCase("01", "01", "Factura")]
    [TestCase("01", "03", "Boleta de venta")]
    [TestCase("06", "1", "Documento Nacional de Identidad")]
    [TestCase("07", "10", "Gravado - Operación Onerosa")]
    [TestCase("19", "3", "Anulado")]
    public void Returns_the_description_official(string catalog, string code, string expected)
    {
        Assert.That(SeedData.Item(catalog, code)?.Description, Is.EqualTo(expected));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void A_code_nonexistent_not_is_valid()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(SeedData.Item("07", "99"), Is.Null);
            Assert.That(SeedData.Item("07", null), Is.Null);
            Assert.That(SeedData.Item("XX", "10"), Is.Null);
            Assert.That(() => SeedData.Catalog("XX"), Throws.TypeOf<KeyNotFoundException>());
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Not_has_codes_repeated_inside_of_a_catalog()
    {
        var repeatedItems = SeedData.Catalogs
            .SelectMany(c => c.Items.GroupBy(i => i.Code).Where(g => g.Count() > 1).Select(g => $"{c.Number}/{g.Key}"))
            .ToList();

        Assert.That(repeatedItems, Is.Empty);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Respects_the_dates_of_validity()
    {
        var before = new DateOnly(2026, 12, 31);
        var from = new DateOnly(2027, 1, 1);

        using (Assert.EnterMultipleScope())
        {
            // Nota de débito por penalidades (13): recién desde 2027.
            Assert.That(SeedData.IsValid("10", DebitNoteReason.Penalties, before), Is.False);
            Assert.That(SeedData.IsValid("10", DebitNoteReason.Penalties, from), Is.True);
            // Resumen diario: "05 Gratuitas" se reemplaza por 06-09 en 2027.
            Assert.That(SeedData.IsValid("11", "05", before), Is.True);
            Assert.That(SeedData.IsValid("11", "05", from), Is.False);
            Assert.That(SeedData.IsValid("11", "06", from), Is.True);
            // Un código sin fechas siempre es válido.
            Assert.That(SeedData.IsValid("07", "10", before), Is.True);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void All_constant_of_code_exists_in_its_catalog_official()
    {
        // Monedas y unidades remiten a normas internacionales (ISO 4217, UN/ECE), no al Anexo 8.
        string[] externalItems = [Currency.Catalog, UnitOfMeasure.Catalog];

        var missing = typeof(DocumentType).Assembly.GetTypes()
            .Where(t => t is { IsAbstract: true, IsSealed: true, Namespace: "InvoiceSystemPE.Common.Catalogs" })
            .Select(t => (Type: t, Catalog: t.GetField("Catalog")?.GetRawConstantValue() as string))
            .Where(x => x.Catalog is not null && !externalItems.Contains(x.Catalog))
            .SelectMany(x => x.Type.GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(f => f is { IsLiteral: true, Name: not "Catalog" })
                .Select(f => (x.Catalog, Name: $"{x.Type.Name}.{f.Name}", Code: (string)f.GetRawConstantValue())))
            .Where(x => SeedData.Item(x.Catalog, x.Code) is null)
            .Select(x => $"{x.Name} = \"{x.Code}\" no está en el catálogo {x.Catalog}")
            .ToList();

        Assert.That(missing, Is.Empty);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void The_affectation_of_igv_indicates_its_tax()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(IgvAffectationType.OnerousTax(IgvAffectationType.Taxable), Is.EqualTo(Tax.Igv));
            Assert.That(IgvAffectationType.OnerousTax(IgvAffectationType.Exempt), Is.EqualTo(Tax.Exempt));
            Assert.That(IgvAffectationType.OnerousTax(IgvAffectationType.Nontaxable), Is.EqualTo(Tax.Nontaxable));
            Assert.That(IgvAffectationType.IsFree("11"), Is.True);
            Assert.That(IgvAffectationType.IsFree(IgvAffectationType.Taxable), Is.False);
            Assert.That(IgvAffectationType.IsTaxable("17"), Is.True);
            Assert.That(IgvAffectationType.IsFree("37"), Is.True);
            Assert.That(IgvAffectationType.IsFree("20"), Is.False);
            Assert.That(IgvAffectationType.IsFree("40"), Is.False);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void The_name_and_the_code_international_of_each_tax_match_with_the_catalog_05()
    {
        var differences = SeedData.Catalog(Tax.Catalog).Items
            .Where(i => Tax.Name(i.Code) != i.Extras["Nombre"]
                        || Tax.InternationalCode(i.Code) != i.Extras["Código internacional"])
            .Select(i => i.Code)
            .ToList();

        Assert.That(differences, Is.Empty);
    }
}