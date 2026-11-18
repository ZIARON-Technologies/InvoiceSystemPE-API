using InvoiceSystemPE.Domain.Validacion;

namespace InvoiceSystemPE.UnitTests.Validacion;

[TestFixture]
public class RucTests
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="ruc">Valor de entrada 'ruc'.</param>
    /// <param name="esperado">Valor de entrada 'esperado'.</param>
    [TestCase("20123456786", true, TestName = "Persona jurídica con dígito verificador correcto")]
    [TestCase("20131312955", true, TestName = "RUC real (SUNAT)")]
    [TestCase("10123456781", true, TestName = "Persona natural con dígito verificador correcto")]
    [TestCase("10123456789", false, TestName = "Persona natural con dígito verificador incorrecto")]
    [TestCase("20123456789", false, TestName = "Dígito verificador incorrecto")]
    [TestCase("30123456786", false, TestName = "Prefijo no permitido")]
    [TestCase("2012345678", false, TestName = "Menos de 11 dígitos")]
    [TestCase("2012345678A", false, TestName = "Con letras")]
    [TestCase("", false, TestName = "Vacío")]
    [TestCase(null, false, TestName = "Nulo")]
    public void Valida_el_formato_y_el_digito_verificador(string ruc, bool esperado)
    {
        Assert.That(Ruc.EsValido(ruc), Is.EqualTo(esperado));
    }
}