using InvoiceSystemPE.Application.Authentication;

namespace InvoiceSystemPE.UnitTests.Authentication;

/// <summary>
/// Pruebas de account rules.
/// </summary>
[TestFixture]
public class AccountRulesTests
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="password">Valor de entrada 'password'.</param>
    /// <param name="valid">Valor de entrada 'valid'.</param>
    [TestCase("Factura2027", true)]
    [TestCase("abcdefg1", true)]
    [TestCase("corta1", false)]
    [TestCase("sololetras", false)]
    [TestCase("12345678", false)]
    [TestCase("", false)]
    public void The_password_asks_8_characters_with_letter_and_number(string password, bool valid)
    {
        Assert.That(AccountRules.ValidatePassword(password) is null, Is.EqualTo(valid));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="email">Valor de entrada 'email'.</param>
    /// <param name="valid">Valor de entrada 'valid'.</param>
    [TestCase("nombre@empresa.pe", true)]
    [TestCase("a.b+factura@sub.empresa.com", true)]
    [TestCase("nombre@empresa", false)]
    [TestCase("nombre empresa@x.pe", false)]
    [TestCase("Nombre <nombre@empresa.pe>", false)]
    [TestCase("", false)]
    public void Valid_the_format_of_email(string email, bool valid)
    {
        Assert.That(AccountRules.IsValidEmail(email), Is.EqualTo(valid));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Normalizes_the_email_to_lowercase_and_without_spaces()
    {
        Assert.That(AccountRules.NormalizeEmail("  Wilmer@Ejemplo.PE "), Is.EqualTo("wilmer@ejemplo.pe"));
    }

    /// <summary>
    /// El apellido paterno y el materno son obligatorios.
    /// </summary>
    /// <param name="paternal">Apellido paterno.</param>
    /// <param name="maternal">Apellido materno.</param>
    /// <param name="expectedItems">Campos con error, separados por coma.</param>
    [TestCase("Gómez", "Prado", "")]
    [TestCase("Gómez", null, "maternalSurname")]
    [TestCase("Gómez", "  ", "maternalSurname")]
    [TestCase("", "Prado", "paternalSurname")]
    [TestCase("  ", null, "paternalSurname,maternalSurname")]
    public void Asks_the_two_surnames(string paternal, string maternal, string expectedItems)
    {
        var errors = new Dictionary<string, string>();

        AccountRules.ValidateSurnames(errors, paternal, maternal, "tu");

        Assert.That(errors.Keys, Is.EquivalentTo(expectedItems.Split(',', StringSplitOptions.RemoveEmptyEntries)));
    }

    /// <summary>
    /// Campos de los apellidos, ambos obligatorios.
    /// </summary>
    private static readonly string[] RequiredSurnames = ["paternalSurname", "maternalSurname"];

    /// <summary>
    /// Ningún apellido pasa de 80 caracteres.
    /// </summary>
    [Test]
    public void Limits_the_long_of_both_surnames()
    {
        var errors = new Dictionary<string, string>();
        var longValue = new string('a', AccountRules.MaxName + 1);

        AccountRules.ValidateSurnames(errors, longValue, longValue, "su");

        Assert.That(errors.Keys, Is.EquivalentTo(RequiredSurnames));
    }
}