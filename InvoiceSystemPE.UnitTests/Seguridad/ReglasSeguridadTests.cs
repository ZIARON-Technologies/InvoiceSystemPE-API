using InvoiceSystemPE.Application.Autenticacion;
using InvoiceSystemPE.Application.Clientes;
using InvoiceSystemPE.Application.Seguridad;
using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Common.Seguridad;

namespace InvoiceSystemPE.UnitTests.Seguridad;

[TestFixture]
public class ReglasSeguridadTests
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Los_permisos_no_se_repiten_y_los_predefinidos_existen()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(Permisos.Todos, Is.Unique);
            Assert.That(Permisos.Predefinidos.SelectMany(p => p.Permisos).Distinct(), Is.SubsetOf(Permisos.Todos));
            Assert.That(Permisos.Predefinidos.Count(p => p.EsAdministrador), Is.EqualTo(1));
            Assert.That(Permisos.Predefinidos.Single(p => p.EsAdministrador).Nombre, Is.EqualTo(Permisos.PerfilAdministrador));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Cada_cuenta_nace_con_los_perfiles_predefinidos()
    {
        var perfiles = PerfilesPredefinidos.Crear();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(perfiles.Select(p => p.Nombre), Is.EqualTo(["Administrador", "Vendedor", "Supervisor", "Contador", "Solo lectura"]));
            Assert.That(perfiles.Single(p => p.Nombre == "Contador").Permisos.Select(p => p.Permiso), Has.None.Contains(".emitir"));
            Assert.That(perfiles.Single(p => p.Nombre == "Solo lectura").Permisos.Select(p => p.Permiso), Has.None.EndsWith(".editar"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void La_clave_temporal_cumple_las_reglas_y_no_se_repite()
    {
        var claves = Enumerable.Range(0, 50).Select(_ => ClavesTemporales.Generar()).ToList();

        Assert.That(claves, Is.Unique);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(claves.Select(ReglasCuenta.ValidarClave), Is.All.Null);
            Assert.That(claves.SelectMany(c => c), Has.None.AnyOf('0', 'O', '1', 'l', 'I'));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="tipo">Valor de entrada 'tipo'.</param>
    /// <param name="numero">Valor de entrada 'numero'.</param>
    /// <param name="limpio">Valor de entrada 'limpio'.</param>
    /// <param name="error">Valor de entrada 'error'.</param>
    [TestCase(TipoDocumentoIdentidad.Dni, " 4567 8901 ", "45678901", null)]
    [TestCase(TipoDocumentoIdentidad.Dni, "1234567", "1234567", "El DNI debe tener 8 dígitos.")]
    [TestCase(TipoDocumentoIdentidad.Ruc, "20131312955", "20131312955", null)]
    [TestCase(TipoDocumentoIdentidad.Ruc, "20131312956", "20131312956", "El RUC no es válido: revisa los dígitos.")]
    [TestCase(TipoDocumentoIdentidad.Pasaporte, "ab123456", "AB123456", null)]
    [TestCase(TipoDocumentoIdentidad.CarnetExtranjeria, "001-234", "001-234", "Escribe hasta 12 letras o números.")]
    public void Valida_el_documento_del_cliente(string tipo, string numero, string limpio, string error)
    {
        var resultado = ReglasCliente.ValidarDocumento(tipo, numero);

        Assert.That(resultado, Is.EqualTo((limpio, error)));
    }
}