using InvoiceSystemPE.Application.Documents;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;
using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.IntegrationTests.Infrastructure;

/// <summary>Atajos de emisión: última venta a un cliente e ítems frecuentes de la empresa activa.</summary>
[TestFixture]
public sealed class IssuanceShortcutsTests
{
    /// <summary>La última venta ignora rechazos, anulaciones, anticipos y otras empresas.</summary>
    [Test]
    public async Task Last_sale_takes_the_more_recent_issued_to_customer()
    {
        await using var db = CreateContext();
#pragma warning disable S6562
        Add(db, 1, 1, "20100070970", new DateTime(2026, 12, 1), DocumentStatus.Accepted, ("Pollo a la brasa", 1, 64));
        Add(db, 2, 1, "20100070970", new DateTime(2026, 12, 10), DocumentStatus.Accepted, ("1/4 de pollo", 2, 18), ("Gaseosa 1 L", 1, 7));
        Add(db, 3, 1, "20100070970", new DateTime(2026, 12, 12), DocumentStatus.Rejected, ("Rejected", 1, 1));
        Add(db, 4, 2, "20100070970", new DateTime(2026, 12, 15), DocumentStatus.Accepted, ("Otra empresa", 1, 1));
#pragma warning restore S6562
        await db.SaveChangesAsync();
        var service = new IssuanceShortcutsService(new DocumentRepository(db), TimeProvider.System);

        var sale = await service.LastSaleAsync(" 20100070970 ");
        var withoutSales = await service.LastSaleAsync("10456789012");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(sale.Value.SeriesNumber, Is.EqualTo("F001-00000002"));
            Assert.That(sale.Value.Items.Select(i => i.Description), Is.EqualTo(["1/4 de pollo", "Gaseosa 1 L"]));
            Assert.That(sale.Value.Items[0].Quantity, Is.EqualTo(2));
            Assert.That(withoutSales.Status, Is.True);
            Assert.That(withoutSales.Value, Is.Null);
        }
    }

    /// <summary>Los frecuentes se ordenan por veces vendidas y traen el precio de la última venta.</summary>
    [Test]
    public async Task Frequent_sorts_by_times_and_uses_the_last_price()
    {
        await using var db = CreateContext();
        var today = DateTime.UtcNow.AddHours(-5).Date;
        Add(db, 1, 1, "20100070970", today.AddDays(-3), DocumentStatus.Accepted, ("Gaseosa 1 L", 1, 6), ("Pollo a la brasa", 1, 60));
        Add(db, 2, 1, "10456789012", today.AddDays(-1), DocumentStatus.Accepted, ("Gaseosa 1 L", 2, 7));
        Add(db, 3, 1, "10456789012", today.AddDays(-200), DocumentStatus.Accepted, ("Antiguo", 1, 1), ("Antiguo", 1, 1), ("Antiguo", 1, 1));
        Add(db, 4, 1, "10456789012", today.AddDays(-1), DocumentStatus.Voided, ("Voided", 1, 1), ("Voided", 1, 1), ("Voided", 1, 1));
        await db.SaveChangesAsync();
        var service = new IssuanceShortcutsService(new DocumentRepository(db), TimeProvider.System);

        var frequent = (await service.FrequentAsync("pen")).Value;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(frequent.Select(i => i.Description), Is.EqualTo(["Gaseosa 1 L", "Pollo a la brasa"]));
            Assert.That(frequent[0].Times, Is.EqualTo(2));
            Assert.That(frequent[0].UnitPrice, Is.EqualTo(7));
        }
    }

    private static AppDbContext CreateContext()
    {
        var company = new CurrentCompany();
        company.Set(1);
        var options = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        return new AppDbContext(options, company);
    }

    private static void Add(AppDbContext db, int number, int companyId, string customer, DateTime date, DocumentStatus status, params (string Description, decimal Quantity, decimal Price)[] items)
    {
        db.Documents.Add(new Document
        {
            Id = number,
            CompanyId = companyId,
            DocumentType = "01",
            Series = "F001",
            Number = number,
            IssueDate = date,
            CustomerDocumentType = "6",
            CustomerDocumentNumber = customer,
            CustomerName = "Customer",
            AmountInWords = "SON CERO",
            Status = status,
            Items = [.. items.Select((i, index) => new DocumentLine { CompanyId = companyId, Order = index + 1, Description = i.Description, Quantity = i.Quantity, UnitPrice = i.Price })]
        });
    }
}