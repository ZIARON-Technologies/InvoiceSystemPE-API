using InvoiceSystemPE.Application.Autenticacion;

namespace InvoiceSystemPE.UnitTests.Autenticacion;

[TestFixture]
public class ReglasCuentaTests
{
    [TestCase("Factura2027", true)]
    [TestCase("abcdefg1", true)]
    [TestCase("corta1", false)]
    [TestCase("sololetras", false)]
    [TestCase("12345678", false)]
    [TestCase("", false)]
    public void La_clave_pide_8_caracteres_con_letra_y_numero(string clave, bool valida)
    {
        Assert.That(ReglasCuenta.ValidarClave(clave) is null, Is.EqualTo(valida));
    }

    [TestCase("nombre@empresa.pe", true)]
    [TestCase("a.b+factura@sub.empresa.com", true)]
    [TestCase("nombre@empresa", false)]
    [TestCase("nombre empresa@x.pe", false)]
    [TestCase("Nombre <nombre@empresa.pe>", false)]
    [TestCase("", false)]
    public void Valida_el_formato_del_correo(string correo, bool valido)
    {
        Assert.That(ReglasCuenta.EsCorreoValido(correo), Is.EqualTo(valido));
    }

    [Test]
    public void Normaliza_el_correo_a_minusculas_y_sin_espacios()
    {
        Assert.That(ReglasCuenta.NormalizarCorreo("  Wilmer@Ejemplo.PE "), Is.EqualTo("wilmer@ejemplo.pe"));
    }
}