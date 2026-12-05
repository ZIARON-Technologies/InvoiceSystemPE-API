using InvoiceSystemPE.Application.Comprobantes;
using InvoiceSystemPE.Application.Series;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Sunat;
using InvoiceSystemPE.UnitTests.Autenticacion;

namespace InvoiceSystemPE.UnitTests.Comprobantes;

[TestFixture]
public class ReglasEmisionTests
{
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="tipo">Valor de entrada 'tipo'.</param>
    /// <param name="codigo">Valor de entrada 'codigo'.</param>
    /// <param name="limpio">Valor de entrada 'limpio'.</param>
    /// <param name="error">Valor de entrada 'error'.</param>
    [TestCase("01", "f001", "F001", null)]
    [TestCase("03", " b002 ", "B002", null)]
    [TestCase("07", "B001", "B001", null)]
    [TestCase("07", "F001", "F001", null)]
    [TestCase("08", "A001", "A001", "La serie tiene 4 caracteres: una letra F o B y 3 letras o números. Ejemplo: F001.")]
    [TestCase("01", "B001", "B001", "La serie de una factura empieza con F. Ejemplo: F001.")]
    [TestCase("03", "F001", "F001", "La serie de una boleta empieza con B. Ejemplo: B001.")]
    [TestCase("01", "0001", "0001", "La serie tiene 4 caracteres: una letra F o B y 3 letras o números. Ejemplo: F001.")]
    [TestCase("01", "F01", "F01", "La serie tiene 4 caracteres: una letra F o B y 3 letras o números. Ejemplo: F001.")]
    public void Valida_el_codigo_de_la_serie(string tipo, string codigo, string limpio, string error)
    {
        Assert.That(ReglasSerie.ValidarCodigo(tipo, codigo), Is.EqualTo((limpio, error)));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Los_reintentos_esperan_cada_vez_mas()
    {
        var opciones = new OpcionesEmision();

        var esperas = Enumerable.Range(1, 8).Select(i => opciones.EsperaAntesDe(i).TotalMinutes);

        Assert.That(esperas, Is.EqualTo(new double[] { 1, 2, 5, 10, 30, 60, 60, 60 }));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Las_esperas_se_pueden_configurar()
    {
        var opciones = new OpcionesEmision { MinutosEntreIntentos = [3, 7] };

        Assert.That(new[] { opciones.EsperaAntesDe(1), opciones.EsperaAntesDe(5) }, Is.EqualTo([TimeSpan.FromMinutes(3), TimeSpan.FromMinutes(7)]));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void La_hora_de_Peru_es_UTC_menos_5()
    {
        var reloj = new RelojFijo(new DateTime(2027, 1, 1, 3, 30, 0, DateTimeKind.Utc));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(HoraPeru.Ahora(reloj), Is.EqualTo(new DateTime(2026, 12, 31, 22, 30, 0, DateTimeKind.Unspecified)));
            Assert.That(HoraPeru.Hoy(reloj), Is.EqualTo(new DateOnly(2026, 12, 31)));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Los_archivos_se_ordenan_por_RUC_anio_y_mes()
    {
        var comprobante = new Comprobante { TipoDocumento = "01", Serie = "F001", Numero = 25, FechaEmision = new DateTime(2027, 3, 9, 10, 0, 0, DateTimeKind.Unspecified) };

        using (Assert.EnterMultipleScope())
        {
            Assert.That(ArchivosComprobante.RutaXml(comprobante, "20123456789"), Is.EqualTo("20123456789/2027/03/20123456789-01-F001-25.xml"));
            Assert.That(ArchivosComprobante.RutaCdr(comprobante, "20123456789"), Is.EqualTo("20123456789/2027/03/R-20123456789-01-F001-25.zip"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="serie">Valor de entrada 'serie'.</param>
    /// <param name="numero">Valor de entrada 'numero'.</param>
    /// <param name="esperado">Valor de entrada 'esperado'.</param>
    [TestCase("F001", 1, "F001-00000001")]
    [TestCase("B001", 99_999_999, "B001-99999999")]
    public void La_serie_y_numero_se_muestran_con_8_digitos(string serie, int numero, string esperado)
    {
        Assert.That(ArchivosComprobante.SerieNumero(serie, numero), Is.EqualTo(esperado));
    }
}