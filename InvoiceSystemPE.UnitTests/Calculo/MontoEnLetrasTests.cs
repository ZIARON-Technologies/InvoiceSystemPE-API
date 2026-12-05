using InvoiceSystemPE.Domain.Calculo;

namespace InvoiceSystemPE.UnitTests.Calculo;

[TestFixture]
public class MontoEnLetrasTests
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="importe">Valor de entrada 'importe'.</param>
    /// <param name="esperado">Valor de entrada 'esperado'.</param>
    [TestCase("0.00", "CERO CON 00/100 SOLES")]
    [TestCase("0.50", "CERO CON 50/100 SOLES")]
    [TestCase("1.00", "UNO CON 00/100 SOLES")]
    [TestCase("15.05", "QUINCE CON 05/100 SOLES")]
    [TestCase("21.00", "VEINTIUNO CON 00/100 SOLES")]
    [TestCase("31.90", "TREINTA Y UNO CON 90/100 SOLES")]
    [TestCase("100.00", "CIEN CON 00/100 SOLES")]
    [TestCase("101.00", "CIENTO UNO CON 00/100 SOLES")]
    [TestCase("118.00", "CIENTO DIECIOCHO CON 00/100 SOLES")]
    [TestCase("999.99", "NOVECIENTOS NOVENTA Y NUEVE CON 99/100 SOLES")]
    [TestCase("1000.00", "MIL CON 00/100 SOLES")]
    [TestCase("1001.00", "MIL UNO CON 00/100 SOLES")]
    [TestCase("2500.10", "DOS MIL QUINIENTOS CON 10/100 SOLES")]
    [TestCase("21000.00", "VEINTIÚN MIL CON 00/100 SOLES")]
    [TestCase("31000.00", "TREINTA Y UN MIL CON 00/100 SOLES")]
    [TestCase("100000.00", "CIEN MIL CON 00/100 SOLES")]
    [TestCase("101101.00", "CIENTO UN MIL CIENTO UNO CON 00/100 SOLES")]
    [TestCase("1000000.00", "UN MILLÓN CON 00/100 SOLES")]
    [TestCase("2000000.00", "DOS MILLONES CON 00/100 SOLES")]
    [TestCase("21000000.00", "VEINTIÚN MILLONES CON 00/100 SOLES")]
    [TestCase("1234567.89", "UN MILLÓN DOSCIENTOS TREINTA Y CUATRO MIL QUINIENTOS SESENTA Y SIETE CON 89/100 SOLES")]
    [TestCase("1000000000.00", "MIL MILLONES CON 00/100 SOLES")]
    public void Convierte_soles(string importe, string esperado)
    {
        Assert.That(MontoEnLetras.Convertir(decimal.Parse(importe, System.Globalization.CultureInfo.InvariantCulture), "PEN"), Is.EqualTo(esperado));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Usa_el_nombre_de_la_moneda()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(MontoEnLetras.Convertir(250.75m, "USD"), Is.EqualTo("DOSCIENTOS CINCUENTA CON 75/100 DÓLARES AMERICANOS"));
            Assert.That(MontoEnLetras.Convertir(1m, "USD"), Is.EqualTo("UNO CON 00/100 DÓLARES AMERICANOS"));
            Assert.That(MontoEnLetras.Convertir(80m, "EUR"), Is.EqualTo("OCHENTA CON 00/100 EUROS"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Redondea_a_dos_decimales_sin_perder_centimos()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(MontoEnLetras.Convertir(10.999m, "PEN"), Is.EqualTo("ONCE CON 00/100 SOLES"));
            Assert.That(MontoEnLetras.Convertir(0.29m, "PEN"), Is.EqualTo("CERO CON 29/100 SOLES"));
            Assert.That(MontoEnLetras.Convertir(1.57m, "PEN"), Is.EqualTo("UNO CON 57/100 SOLES"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Rechaza_importes_fuera_de_rango_y_monedas_desconocidas()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(() => MontoEnLetras.Convertir(-1m, "PEN"), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => MontoEnLetras.Convertir(1_000_000_000_000m, "PEN"), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => MontoEnLetras.Convertir(10m, "XYZ"), Throws.ArgumentException);
        }
    }
}