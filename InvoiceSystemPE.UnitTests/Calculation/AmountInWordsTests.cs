using InvoiceSystemPE.Domain.Calculation;

namespace InvoiceSystemPE.UnitTests.Calculation;

/// <summary>
/// Pruebas de amount in words.
/// </summary>
[TestFixture]
public class AmountInWordsTests
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="amount">Valor de entrada 'amount'.</param>
    /// <param name="expected">Valor de entrada 'expected'.</param>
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
    public void Converts_soles(string amount, string expected)
    {
        Assert.That(AmountInWords.Convert(decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture), "PEN"), Is.EqualTo(expected));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Uses_the_name_of_the_currency()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(AmountInWords.Convert(250.75m, "USD"), Is.EqualTo("DOSCIENTOS CINCUENTA CON 75/100 DÓLARES AMERICANOS"));
            Assert.That(AmountInWords.Convert(1m, "USD"), Is.EqualTo("UNO CON 00/100 DÓLARES AMERICANOS"));
            Assert.That(AmountInWords.Convert(80m, "EUR"), Is.EqualTo("OCHENTA CON 00/100 EUROS"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Rounds_to_two_decimals_without_lose_cents()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(AmountInWords.Convert(10.999m, "PEN"), Is.EqualTo("ONCE CON 00/100 SOLES"));
            Assert.That(AmountInWords.Convert(0.29m, "PEN"), Is.EqualTo("CERO CON 29/100 SOLES"));
            Assert.That(AmountInWords.Convert(1.57m, "PEN"), Is.EqualTo("UNO CON 57/100 SOLES"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Rejects_amounts_outside_of_range_and_currencies_unknown()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(() => AmountInWords.Convert(-1m, "PEN"), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => AmountInWords.Convert(1_000_000_000_000m, "PEN"), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => AmountInWords.Convert(10m, "XYZ"), Throws.ArgumentException);
        }
    }
}