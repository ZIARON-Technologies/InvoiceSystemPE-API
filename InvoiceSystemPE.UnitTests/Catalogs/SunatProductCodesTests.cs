using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.UnitTests.Seed;

namespace InvoiceSystemPE.UnitTests.Catalogs;

/// <summary>
/// Formato del código de producto SUNAT (catálogo 25) y contenido de su script de semilla.
/// </summary>
[TestFixture]
public class SunatProductCodesTests
{
    /// <summary>
    /// El script trae el catálogo 25 completo, con sus descripciones.
    /// </summary>
    [Test]
    public void The_seed_has_the_catalog_25()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(SeedData.Products, Has.Count.GreaterThan(45_000));
            Assert.That(SeedData.Products["10101502"], Is.EqualTo("Perros"));
            Assert.That(SeedData.Products.Keys.Where(c => !SunatProductCodes.HasValidFormat(c)).ToList(), Is.Empty);
        }
    }

    /// <summary>
    /// Formato que exige SUNAT, sin consultar el catálogo.
    /// </summary>
    /// <param name="code">Valor de entrada 'code'.</param>
    /// <param name="expected">Valor de entrada 'expected'.</param>
    [TestCase("10101502", true, TestName = "Producto")]
    [TestCase("10101500", true, TestName = "Nivel de clase")]
    [TestCase("00000000", true, TestName = "Genérico: sin clasificar")]
    [TestCase("99999999", true, TestName = "Genérico: otros")]
    [TestCase("10100000", false, TestName = "Nivel de familia: muy general")]
    [TestCase("10000000", false, TestName = "Nivel de segmento: muy general")]
    [TestCase("1010150", false, TestName = "Menos de 8 dígitos")]
    [TestCase("1010150A", false, TestName = "No numérico")]
    [TestCase(null, false, TestName = "Nulo")]
    public void Checks_the_sunat_format(string code, bool expected)
    {
        Assert.That(SunatProductCodes.HasValidFormat(code), Is.EqualTo(expected));
    }
}