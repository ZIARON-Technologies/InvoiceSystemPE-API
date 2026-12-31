using System.Text.RegularExpressions;

namespace InvoiceSystemPE.UnitTests.Seed;

/// <summary>
/// Reglas de los scripts de semilla (<c>database/seed</c>): se pueden repetir sin duplicar ni pisar datos.
/// </summary>
[TestFixture]
public partial class SeedScriptsTests
{
    /// <summary>
    /// Scripts de semilla.
    /// </summary>
    private static readonly string[] Files =
    [
        SeedData.CatalogsFile, SeedData.ProductsFile, SeedData.UbigeoFile, SeedData.ResponseCodesFile, SeedData.LocalizationFile, SeedData.SecurityFile, SeedData.PlansFile,
    ];

    /// <summary>
    /// Cada inserción solo agrega las filas que faltan (la migración ya los ejecuta dentro de su transacción).
    /// </summary>
    /// <param name="file">Valor de entrada 'file'.</param>
    [TestCaseSource(nameof(Files))]
    public void Every_insert_only_adds_missing_rows(string file)
    {
        var sql = SeedScripts.Text(file);
        var inserts = Insert().Count(sql);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(inserts, Is.GreaterThan(0));
            Assert.That(Guard().Count(sql), Is.EqualTo(inserts));
            Assert.That(sql, Does.Not.Match("(?m)^(DELETE|UPDATE|TRUNCATE|DROP) "));
        }
    }

    /// <summary>
    /// Los códigos tienen el largo de su columna.
    /// </summary>
    [Test]
    public void Codes_have_the_length_of_their_column()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(SeedData.Ubigeos, Has.Count.EqualTo(1893));
            Assert.That(SeedData.Ubigeos.Where(u => u["Code"].Length != 6).ToList(), Is.Empty);
            Assert.That(SeedData.ResponseCodes.Keys.Where(c => c.Length != 4).ToList(), Is.Empty);
            Assert.That(SeedData.ResponseCodes["0100"], Does.StartWith("El sistema no puede responder"));
        }
    }

    /// <summary>
    /// Inicio de una inserción.
    /// </summary>
    /// <returns>La expresión regular.</returns>
    [GeneratedRegex(@"^INSERT INTO ", RegexOptions.Multiline)]
    private static partial Regex Insert();

    /// <summary>
    /// Condición que evita duplicar filas.
    /// </summary>
    /// <returns>La expresión regular.</returns>
    [GeneratedRegex(@"^WHERE NOT EXISTS \(SELECT 1 FROM ", RegexOptions.Multiline)]
    private static partial Regex Guard();
}