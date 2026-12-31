using InvoiceSystemPE.Application.Documents;
using InvoiceSystemPE.Application.Series;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Sunat;
using InvoiceSystemPE.UnitTests.TestDoubles;

namespace InvoiceSystemPE.UnitTests.Documents;

/// <summary>
/// Pruebas de issuance rules.
/// </summary>
[TestFixture]
public class IssuanceRulesTests
{
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="type">Valor de entrada 'type'.</param>
    /// <param name="code">Valor de entrada 'code'.</param>
    /// <param name="clean">Valor de entrada 'clean'.</param>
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
    public void Valid_the_code_of_the_series(string type, string code, string clean, string error)
    {
        Assert.That(DocumentSeriesRules.ValidateCode(type, code), Is.EqualTo((clean, error)));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void The_retries_expect_each_time_more()
    {
        var options = new IssuanceOptions();

        var waits = Enumerable.Range(1, 8).Select(i => options.WaitBeforeOf(i).TotalMinutes);

        Assert.That(waits, Is.EqualTo(new double[] { 1, 2, 5, 10, 30, 60, 60, 60 }));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void The_waits_can_configure()
    {
        var options = new IssuanceOptions { MinutesBetweenAttempts = [3, 7] };

        Assert.That(new[] { options.WaitBeforeOf(1), options.WaitBeforeOf(5) }, Is.EqualTo([TimeSpan.FromMinutes(3), TimeSpan.FromMinutes(7)]));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void The_hour_of_peru_is_utc_less_5()
    {
        var clock = new FixedClock(new DateTime(2027, 1, 1, 3, 30, 0, DateTimeKind.Utc));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(PeruTime.Now(clock), Is.EqualTo(new DateTime(2026, 12, 31, 22, 30, 0, DateTimeKind.Unspecified)));
            Assert.That(PeruTime.Today(clock), Is.EqualTo(new DateOnly(2026, 12, 31)));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void The_files_sort_by_ruc_year_and_month()
    {
        var document = new Document { DocumentType = "01", Series = "F001", Number = 25, IssueDate = new DateTime(2027, 3, 9, 10, 0, 0, DateTimeKind.Unspecified) };

        using (Assert.EnterMultipleScope())
        {
            Assert.That(DocumentFiles.XmlPath(document, "20123456789"), Is.EqualTo("20123456789/2027/03/20123456789-01-F001-25.xml"));
            Assert.That(DocumentFiles.CdrPath(document, "20123456789"), Is.EqualTo("20123456789/2027/03/R-20123456789-01-F001-25.zip"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="series">Valor de entrada 'series'.</param>
    /// <param name="number">Valor de entrada 'number'.</param>
    /// <param name="expected">Valor de entrada 'expected'.</param>
    [TestCase("F001", 1, "F001-00000001")]
    [TestCase("B001", 99_999_999, "B001-99999999")]
    public void The_series_and_number_show_with_8_digits(string series, int number, string expected)
    {
        Assert.That(DocumentFiles.SeriesNumber(series, number), Is.EqualTo(expected));
    }
}