using InvoiceSystemPE.Application.Authentication;
using InvoiceSystemPE.Application.Customers;
using InvoiceSystemPE.Application.Security;
using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Common.Security;
using System.Reflection;
using InvoiceSystemPE.UnitTests.Seed;
using InvoiceSystemPE.UnitTests.TestDoubles;

namespace InvoiceSystemPE.UnitTests.Security;

/// <summary>
/// Pruebas de security rules.
/// </summary>
[TestFixture]
public class SecurityRulesTests
{
    /// <summary>
    /// Nombres de los perfiles predefinidos en español, en orden.
    /// </summary>
    private static readonly string[] SpanishRoles = ["Administrador", "Vendedor", "Supervisor", "Contador", "Solo lectura"];

    /// <summary>
    /// Nombres de los perfiles predefinidos en inglés, en orden.
    /// </summary>
    private static readonly string[] EnglishRoles = ["Administrator", "Seller", "Supervisor", "Accountant", "Read only"];

    /// <summary>
    /// Los permisos de la semilla son los mismos que exige el código, sin repetir, y los perfiles predefinidos solo usan
    /// permisos que existen; hay un único administrador.
    /// </summary>
    [Test]
    public void The_seed_permissions_match_the_code_and_the_templates_use_them()
    {
        var seed = SeedData.Permissions.Select(p => p["Code"]).ToList();
        var code = typeof(Permissions).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral)
            .Select(f => (string)f.GetRawConstantValue())
            .ToList();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(seed, Is.Unique);
            Assert.That(seed, Is.EquivalentTo(code));
            Assert.That(SeedData.RoleTemplatePermissions.Select(p => p["PermissionCode"]).Distinct(), Is.SubsetOf(seed));
            Assert.That(SeedData.RoleTemplates.Count(t => t["IsAdmin"] == "1"), Is.EqualTo(1));
        }
    }

    /// <summary>
    /// Cada cuenta nace con los perfiles predefinidos de la base, con los nombres en el idioma del titular.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Each_account_born_with_the_roles_predefined()
    {
        var spanish = PredefinedRoles.Create(await new SeedPermissionCatalog().GetRoleTemplatesAsync("es-PE"));
        var english = PredefinedRoles.Create(await new SeedPermissionCatalog().GetRoleTemplatesAsync("en-US"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(spanish.Select(p => p.Name), Is.EqualTo(SpanishRoles));
            Assert.That(english.Select(p => p.Name), Is.EqualTo(EnglishRoles));
            Assert.That(spanish.Single(p => p.IsAdmin).Permissions, Is.Empty);
            Assert.That(spanish.Single(p => p.Name == "Contador").Permissions.Select(p => p.Permission), Has.None.Contains(".issue"));
            Assert.That(spanish.Single(p => p.Name == "Solo lectura").Permissions.Select(p => p.Permission), Has.None.EndsWith(".edit"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void The_password_temporary_meets_the_rules_and_not_repeats()
    {
        var passwords = Enumerable.Range(0, 50).Select(_ => TemporaryPasswords.Generate()).ToList();

        Assert.That(passwords, Is.Unique);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(passwords.Select(AccountRules.ValidatePassword), Is.All.Null);
            Assert.That(passwords.SelectMany(c => c), Has.None.AnyOf('0', 'O', '1', 'l', 'I'));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="type">Valor de entrada 'type'.</param>
    /// <param name="number">Valor de entrada 'number'.</param>
    /// <param name="clean">Valor de entrada 'clean'.</param>
    /// <param name="error">Valor de entrada 'error'.</param>
    [TestCase(IdentityDocumentType.Dni, " 4567 8901 ", "45678901", null)]
    [TestCase(IdentityDocumentType.Dni, "1234567", "1234567", "El DNI debe tener 8 dígitos.")]
    [TestCase(IdentityDocumentType.Ruc, "20131312955", "20131312955", null)]
    [TestCase(IdentityDocumentType.Ruc, "20131312956", "20131312956", "El RUC no es válido: revisa los dígitos.")]
    [TestCase(IdentityDocumentType.Passport, "ab123456", "AB123456", null)]
    [TestCase(IdentityDocumentType.ForeignerCard, "001-234", "001-234", "Escribe hasta 12 letras o números.")]
    public void Valid_the_document_of_customer(string type, string number, string clean, string error)
    {
        var result = CustomerRules.ValidateDocument(type, number);

        Assert.That(result, Is.EqualTo((clean, error)));
    }
}