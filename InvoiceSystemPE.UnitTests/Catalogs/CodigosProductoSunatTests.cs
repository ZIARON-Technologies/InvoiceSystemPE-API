using InvoiceSystemPE.Common.Catalogs;

namespace InvoiceSystemPE.UnitTests.Catalogs;

[TestFixture]
public class CodigosProductoSunatTests
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Carga_el_catalogo_25()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(CodigosProductoSunat.Cantidad, Is.GreaterThan(45_000));
            Assert.That(CodigosProductoSunat.Descripcion("10101502"), Is.EqualTo("Perros"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="codigo">Valor de entrada 'codigo'.</param>
    /// <param name="esperado">Valor de entrada 'esperado'.</param>
    [TestCase("10101502", true, TestName = "Producto existente")]
    [TestCase("10101500", true, TestName = "Nivel de clase")]
    [TestCase("00000000", true, TestName = "Genérico: sin clasificar")]
    [TestCase("99999999", true, TestName = "Genérico: otros")]
    [TestCase("10100000", false, TestName = "Nivel de familia: muy general")]
    [TestCase("10000000", false, TestName = "Nivel de segmento: muy general")]
    [TestCase("12345678", false, TestName = "No existe en el catálogo")]
    [TestCase("1010150", false, TestName = "Menos de 8 dígitos")]
    [TestCase("1010150A", false, TestName = "No numérico")]
    [TestCase(null, false, TestName = "Nulo")]
    public void Valida_el_codigo_como_SUNAT(string codigo, bool esperado)
    {
        Assert.That(CodigosProductoSunat.EsValido(codigo), Is.EqualTo(esperado));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Busca_por_texto_sin_distinguir_tildes_ni_mayusculas()
    {
        var resultados = CodigosProductoSunat.Buscar("CAFE", 50);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultados, Is.Not.Empty);
            Assert.That(resultados, Has.Count.LessThanOrEqualTo(50));
            Assert.That(resultados.Any(r => r.Value.Contains("afé", StringComparison.OrdinalIgnoreCase)), Is.True);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Busca_por_inicio_de_codigo()
    {
        var resultados = CodigosProductoSunat.Buscar("101015");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultados.All(r => r.Key.StartsWith("101015", StringComparison.Ordinal)), Is.True);
            Assert.That(resultados, Is.Not.Empty);
        }
    }
}