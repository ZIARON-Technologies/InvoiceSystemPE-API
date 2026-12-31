using InvoiceSystemPE.Domain.Validation;

namespace InvoiceSystemPE.UnitTests.Validation;

/// <summary>
/// Pruebas de ruc.
/// </summary>
[TestFixture]
public class RucTests
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="ruc">Valor de entrada 'ruc'.</param>
    /// <param name="expected">Valor de entrada 'expected'.</param>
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
    public void Valid_the_format_and_the_digit_checker(string ruc, bool expected)
    {
        Assert.That(Ruc.IsValid(ruc), Is.EqualTo(expected));
    }
}