using InvoiceSystemPE.Application.Autenticacion;

namespace InvoiceSystemPE.UnitTests.Autenticacion;

[TestFixture]
public class ReglasCuentaTests
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="clave">Valor de entrada 'clave'.</param>
    /// <param name="valida">Valor de entrada 'valida'.</param>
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

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="correo">Valor de entrada 'correo'.</param>
    /// <param name="valido">Valor de entrada 'valido'.</param>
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

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Normaliza_el_correo_a_minusculas_y_sin_espacios()
    {
        Assert.That(ReglasCuenta.NormalizarCorreo("  Wilmer@Ejemplo.PE "), Is.EqualTo("wilmer@ejemplo.pe"));
    }

    /// <summary>
    /// El apellido paterno y el materno son obligatorios.
    /// </summary>
    /// <param name="paterno">Apellido paterno.</param>
    /// <param name="materno">Apellido materno.</param>
    /// <param name="esperados">Campos con error, separados por coma.</param>
    [TestCase("Gómez", "Prado", "")]
    [TestCase("Gómez", null, "apellidoMaterno")]
    [TestCase("Gómez", "  ", "apellidoMaterno")]
    [TestCase("", "Prado", "apellidoPaterno")]
    [TestCase("  ", null, "apellidoPaterno,apellidoMaterno")]
    public void Pide_los_dos_apellidos(string paterno, string materno, string esperados)
    {
        var errores = new Dictionary<string, string>();

        ReglasCuenta.ValidarApellidos(errores, paterno, materno, "tu");

        Assert.That(errores.Keys, Is.EquivalentTo(esperados.Split(',', StringSplitOptions.RemoveEmptyEntries)));
    }

    /// <summary>
    /// Campos de los apellidos, ambos obligatorios.
    /// </summary>
    private static readonly string[] ApellidosObligatorios = ["apellidoPaterno", "apellidoMaterno"];

    /// <summary>
    /// Ningún apellido pasa de 80 caracteres.
    /// </summary>
    [Test]
    public void Limita_el_largo_de_ambos_apellidos()
    {
        var errores = new Dictionary<string, string>();
        var largo = new string('a', ReglasCuenta.NombreMaximo + 1);

        ReglasCuenta.ValidarApellidos(errores, largo, largo, "su");

        Assert.That(errores.Keys, Is.EquivalentTo(ApellidosObligatorios));
    }
}