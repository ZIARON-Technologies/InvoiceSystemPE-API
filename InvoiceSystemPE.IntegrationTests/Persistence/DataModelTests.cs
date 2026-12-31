using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.IntegrationTests.Persistence;

/// <summary>
/// Valida el modelo de EF Core sin conectarse a una base de datos:
/// que sea coherente, que coincida con las migraciones y que aísle los datos por empresa.
/// </summary>
[TestFixture]
public class DataModelTests
{

    /// <summary>
    /// Crea el recurso solicitado.
    /// </summary>
    /// <param name="currentCompany">Valor de entrada 'currentCompany'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static AppDbContext CreateContext(CurrentCompany currentCompany)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=sin-conexion;Database=InvoiceSystemPE;Trusted_Connection=True")
            .Options;

        return new AppDbContext(options, currentCompany);
    }

    /// <summary>
    /// Comprueba que el modelo incluya entidades esenciales de facturación y pagos.
    /// </summary>
    [Test]
    public void The_model_includes_the_entities_essential()
    {
        using var context = CreateContext(new CurrentCompany());

        var entities = context.Model.GetEntityTypes().Select(x => x.ClrType.Name).ToHashSet();

        Assert.That(entities, Does.Contain("Company").And.Contain("Subscription").And.Contain("SubscriptionOrder").And.Contain("PaymentCard").And.Contain("RenewalAuthorization"));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void The_migrations_are_to_day_with_the_model()
    {
        using var context = CreateContext(new CurrentCompany());

        Assert.That(context.Database.HasPendingModelChanges(), Is.False,
            "El modelo cambió y falta crear una migración (dotnet ef migrations add ...).");
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void All_entity_of_company_has_filter_by_company()
    {
        using var context = CreateContext(new CurrentCompany());

        var withoutFilter = context.Model.GetEntityTypes()
            .Where(t => typeof(ICompanyOwned).IsAssignableFrom(t.ClrType))
            .Where(t => t.GetDeclaredQueryFilters().Count == 0)
            .Select(t => t.ClrType.Name)
            .ToList();

        Assert.That(withoutFilter, Is.Empty);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void The_queries_filter_by_the_company_active()
    {
        var currentCompany = new CurrentCompany();
        currentCompany.Set(7);
        using var context = CreateContext(currentCompany);

        var sql = context.Documents.ToQueryString();

        Assert.That(sql, Does.Contain("[CompanyId] = @"));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void No_table_stores_secrets()
    {
        using var context = CreateContext(new CurrentCompany());
        string[] forbidden = ["SolPassword", "Password", "Contrasena", "CertificadoPfx", "Pfx"];
        string[] allowedItems = ["PasswordHash", "SolPasswordSecret", "MustChangePassword", "PasswordChangedAt", "PasswordRecoveryTokenExpiresAt", "PasswordRecoveryTokenHash"]; // hash y nombre del secreto en Key Vault

        var suspicious = context.Model.GetEntityTypes()
            .SelectMany(t => t.GetProperties().Select(p => p.Name))
            .Where(name => !allowedItems.Contains(name))
            .Where(name => forbidden.Any(p => name.Contains(p, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        Assert.That(suspicious, Is.Empty);
    }
}