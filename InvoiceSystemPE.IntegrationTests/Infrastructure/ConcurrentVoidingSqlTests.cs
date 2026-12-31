using InvoiceSystemPE.Application.Batches;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Sunat;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;
using InvoiceSystemPE.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.IntegrationTests.Infrastructure;

/// <summary>
/// Pedidos de baja simultáneos con SQL Server LocalDB: el bloqueo de la cuenta hace que el segundo espere al primero y
/// no se creen dos comunicaciones de baja para el mismo comprobante (doble clic, reintento o dos usuarios a la vez).
/// </summary>
[TestFixture]
public sealed class ConcurrentVoidingSqlTests
{
    /// <summary>Dos pedidos de baja a la vez del mismo comprobante crean una sola comunicación de baja.</summary>
    /// <returns>Tarea de la prueba.</returns>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Two_orders_of_voiding_simultaneous_create_a_only_batch_in_sql()
    {
        var name = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var text = $"Server=(localdb)\\MSSQLLocalDB;Database={name};Integrated Security=true;TrustServerCertificate=true";
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(text).Options;
        await using var db = new AppDbContext(options, Company(null));
        try
        {
            await db.Database.MigrateAsync();
            var account = new Account { Name = "Cuenta", ContactEmail = "titular@example.invalid", Active = true };
            var company = new Company { Account = account, Ruc = "20131312955", LegalName = "Empresa", Address = "Dirección", Department = "Lima", Province = "Lima", District = "Lima", Ubigeo = "150101" };
            db.Companies.Add(company);
            await db.SaveChangesAsync();
            var invoice = new Document
            {
                CompanyId = company.Id,
                DocumentType = DocumentType.Invoice,
                Series = "F001",
                Number = 1,
                Status = DocumentStatus.Accepted,
                IssueDate = PeruTime.Now(TimeProvider.System),
                CustomerDocumentType = "6",
                CustomerDocumentNumber = "20100070970",
                CustomerName = "Customer",
                AmountInWords = "CIENTO DIECIOCHO CON 00/100 SOLES",
                Total = 118m
            };
            db.Documents.Add(invoice);
            await db.SaveChangesAsync();

            await using var first = new AppDbContext(options, Company(company.Id));
            await using var second = new AppDbContext(options, Company(company.Id));
            var results = await Task.WhenAll(
                Service(first).VoidAsync(invoice.PublicId, new VoidingRequest("ERROR EN LA EMISION")),
                Service(second).VoidAsync(invoice.PublicId, new VoidingRequest("ERROR EN LA EMISION")));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(results.Count(r => r.Status), Is.EqualTo(1), "Solo un pedido de baja procede.");
                Assert.That(results.Single(r => !r.Status).MessageCode, Is.EqualTo(AppResponseCodes.Messages.BusinessErrors.Conflict179));
                Assert.That(await db.VoidingCommunications.IgnoreQueryFilters().CountAsync(), Is.EqualTo(1));
            }
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    /// <summary>Servicio de lotes sobre su propio contexto (cada pedido llega en su propia solicitud).</summary>
    /// <param name="db">Contexto del pedido.</param>
    /// <returns>El servicio.</returns>
    private static SunatBatchService Service(AppDbContext db)
    {
        return new SunatBatchService(new SunatBatchRepository(db), new DocumentRepository(db),
            new AuditLogRepository(db, new CustomerWithoutRequest(), TimeProvider.System), TimeProvider.System);
    }

    /// <summary>Empresa activa del contexto; sin empresa, el contexto se usa solo para preparar y limpiar la base.</summary>
    /// <param name="companyId">Empresa activa o <c>null</c>.</param>
    /// <returns>La empresa activa.</returns>
    private static CurrentCompany Company(int? companyId)
    {
        var currentCompany = new CurrentCompany();
        if (companyId is null)
        {
            currentCompany.RemoveFilter();
        }
        else
        {
            currentCompany.Set(companyId.Value);
        }

        return currentCompany;
    }
}