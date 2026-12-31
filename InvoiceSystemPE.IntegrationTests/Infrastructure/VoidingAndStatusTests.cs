using InvoiceSystemPE.Application.Batches;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Sunat;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;
using InvoiceSystemPE.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.IntegrationTests.Infrastructure;

/// <summary>
/// Anulación de comprobantes (sin duplicar solicitudes) y situación que se muestra en el listado y el detalle.
/// </summary>
[TestFixture]
public class VoidingAndStatusTests
{
    /// <summary>Con una anulación en proceso no se puede pedir otra; si SUNAT la rechaza, sí.</summary>
    [Test]
    public async Task Not_can_request_two_times_the_voiding_while_is_in_process()
    {
        await using var db = Context();
        var invoice = await AddAsync(db, new Document { Id = 1, CompanyId = 1, PublicId = Guid.NewGuid(), DocumentType = "01", Series = "F001", Number = 3, Status = DocumentStatus.Accepted, IssueDate = PeruTime.Now(TimeProvider.System) });
        var service = Service(db);

        var first = await service.VoidAsync(invoice.PublicId, new VoidingRequest("ERROR EN LA EMISION"));
        var second = await service.VoidAsync(invoice.PublicId, new VoidingRequest("ERROR EN LA EMISION"));
        (await db.VoidingCommunications.SingleAsync()).Status = BatchSubmissionStatus.Rejected;
        await db.SaveChangesAsync();
        var third = await service.VoidAsync(invoice.PublicId, new VoidingRequest("ERROR EN LA EMISION"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(first.Status, Is.True);
            Assert.That(second.Status, Is.False, "Ya hay una baja sin respuesta de SUNAT.");
            Assert.That(third.Status, Is.True, "Tras un rechazo se puede volver a pedir.");
            Assert.That(await db.VoidingCommunications.CountAsync(), Is.EqualTo(2));
        }
    }

    /// <summary>No se da de baja pasado el plazo de 7 días, con notas vigentes ni si una nota de crédito ya lo anuló.</summary>
    [Test]
    public async Task The_voiding_respects_deadline_notes_current_and_note_of_credit_total()
    {
        await using var db = Context();
        var today = PeruTime.Now(TimeProvider.System);
        var expired = await AddAsync(db, new Document { Id = 1, CompanyId = 1, PublicId = Guid.NewGuid(), DocumentType = "01", Series = "F001", Number = 1, Status = DocumentStatus.Accepted, IssueDate = today.AddDays(-8) });
        var withNote = await AddAsync(db, new Document { Id = 2, CompanyId = 1, PublicId = Guid.NewGuid(), DocumentType = "01", Series = "F001", Number = 2, Status = DocumentStatus.Accepted, IssueDate = today, Total = 100 });
        await AddAsync(db, new Document { Id = 3, CompanyId = 1, PublicId = Guid.NewGuid(), DocumentType = "07", Series = "FC01", Number = 1, Status = DocumentStatus.Accepted, IssueDate = today, ModifiedDocumentId = 2, ReasonCode = "04", Total = 30 });
        var voidedWithNote = await AddAsync(db, new Document { Id = 4, CompanyId = 1, PublicId = Guid.NewGuid(), DocumentType = "01", Series = "F001", Number = 3, Status = DocumentStatus.Accepted, IssueDate = today, Total = 50 });
        await AddAsync(db, new Document { Id = 5, CompanyId = 1, PublicId = Guid.NewGuid(), DocumentType = "07", Series = "FC01", Number = 2, Status = DocumentStatus.Accepted, IssueDate = today, ModifiedDocumentId = 4, ReasonCode = "01", Total = 50 });
        var service = Service(db);

        var expiredResult = await service.VoidAsync(expired.PublicId, new VoidingRequest("ERROR"));
        var resultWithNote = await service.VoidAsync(withNote.PublicId, new VoidingRequest("ERROR"));
        var voidedResult = await service.VoidAsync(voidedWithNote.PublicId, new VoidingRequest("ERROR"));
        var state = await new DocumentRepository(db).GetStatusAsync([withNote.Id, voidedWithNote.Id]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(expiredResult.MessageCode, Is.EqualTo(AppResponseCodes.Messages.BusinessErrors.Conflict180));
            Assert.That(resultWithNote.MessageCode, Is.EqualTo(AppResponseCodes.Messages.BusinessErrors.Conflict181));
            Assert.That(voidedResult.MessageCode, Is.EqualTo(AppResponseCodes.Messages.BusinessErrors.Conflict182));
            Assert.That(await db.VoidingCommunications.CountAsync(), Is.Zero);
            Assert.That(state[withNote.Id].CreditNotesTotal, Is.EqualTo(30));
            Assert.That(state[withNote.Id].VoidedWithNote, Is.Null, "Un descuento global no anula la factura.");
            Assert.That(state[voidedWithNote.Id].VoidedWithNote, Is.EqualTo("FC01-00000002"));
        }
    }

    /// <summary>La situación junta la última anulación y las notas vigentes de cada comprobante.</summary>
    [Test]
    public async Task State_indicates_voiding_and_current_notes()
    {
        await using var db = Context();
        var invoice = await AddAsync(db, new Document { Id = 1, CompanyId = 1, PublicId = Guid.NewGuid(), DocumentType = "01", Series = "F001", Number = 1, Status = DocumentStatus.Accepted });
        var receipt = await AddAsync(db, new Document { Id = 2, CompanyId = 1, PublicId = Guid.NewGuid(), DocumentType = "03", Series = "B001", Number = 1, Status = DocumentStatus.Accepted });
        await AddAsync(db, new Document { Id = 3, CompanyId = 1, PublicId = Guid.NewGuid(), DocumentType = "07", Series = "FC01", Number = 1, Status = DocumentStatus.Accepted, ModifiedDocumentId = 1 });
        await AddAsync(db, new Document { Id = 4, CompanyId = 1, PublicId = Guid.NewGuid(), DocumentType = "08", Series = "FD01", Number = 1, Status = DocumentStatus.Rejected, ModifiedDocumentId = 1 });
        var rejected = new DailySummary { Id = 1, CompanyId = 1, Identifier = "RC-20261226-1", Status = BatchSubmissionStatus.Rejected, SunatMessage = "Rejected" };
        rejected.Details.Add(new DailySummaryLine { CompanyId = 1, DocumentId = receipt.Id, Condition = ConditionSummary.Void });
        var sent = new DailySummary { Id = 2, CompanyId = 1, Identifier = "RC-20261226-2", Status = BatchSubmissionStatus.Sent };
        sent.Details.Add(new DailySummaryLine { CompanyId = 1, DocumentId = receipt.Id, Condition = ConditionSummary.Void });
        db.DailySummaries.AddRange(rejected, sent);
        await db.SaveChangesAsync();

        var state = await new DocumentRepository(db).GetStatusAsync([invoice.Id, receipt.Id]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(state[invoice.Id].CreditNotes, Is.EqualTo(1));
            Assert.That(state[invoice.Id].DebitNotes, Is.Zero, "Una nota rechazada no cuenta.");
            Assert.That(state[invoice.Id].VoidingStatus, Is.Null);
            Assert.That(state[receipt.Id].VoidingStatus, Is.EqualTo(BatchSubmissionStatus.Sent), "Manda el lote más reciente.");
            Assert.That(state[receipt.Id].VoidingBatch, Is.EqualTo("RC-20261226-2"));
        }
    }

    /// <summary>Buscar "F001-1" encuentra la factura y sus notas; buscar la nota encuentra la factura. El filtro de situación también.</summary>
    [Test]
    public async Task Search_by_number_finds_the_documents_related()
    {
        await using var db = Context();
        var invoice = await AddAsync(db, new Document { Id = 1, CompanyId = 1, PublicId = Guid.NewGuid(), DocumentType = "01", Series = "F001", Number = 1, Status = DocumentStatus.Accepted });
        await AddAsync(db, new Document { Id = 2, CompanyId = 1, PublicId = Guid.NewGuid(), DocumentType = "07", Series = "FC01", Number = 1, Status = DocumentStatus.Accepted, ModifiedDocumentId = 1, ModifiedDocumentType = "01", ModifiedDocumentSeries = "F001", ModifiedDocumentNumber = 1 });
        await AddAsync(db, new Document { Id = 3, CompanyId = 1, PublicId = Guid.NewGuid(), DocumentType = "01", Series = "F001", Number = 2, Status = DocumentStatus.Accepted });
        var repository = new DocumentRepository(db);

        var (Items, _) = await repository.SearchAsync(new DocumentFilter("07", Text: "F001-1"), 1, 20);
        var noteInvoice = await repository.SearchAsync(new DocumentFilter("01", Text: "FC01-1"), 1, 20);
        var withCreditNote = await repository.SearchAsync(new DocumentFilter("01", State: DocumentStateFilter.WithCreditNote), 1, 20);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Items.Select(c => c.Series), Is.EqualTo(["FC01"]));
            Assert.That(noteInvoice.Items.Select(c => c.Id), Is.EqualTo([invoice.Id]));
            Assert.That(withCreditNote.Items.Select(c => c.Id), Is.EqualTo([invoice.Id]));
        }
    }

    /// <summary>Servicio de lotes sobre el contexto de prueba.</summary>
    /// <param name="db">Contexto.</param>
    /// <returns>El servicio.</returns>
    private static SunatBatchService Service(AppDbContext db)
    {
        return new SunatBatchService(new SunatBatchRepository(db), new DocumentRepository(db),
            new AuditLogRepository(db, new CustomerWithoutRequest(), TimeProvider.System), TimeProvider.System);
    }

    /// <summary>Contexto en memoria con la empresa 1 activa.</summary>
    /// <returns>El contexto.</returns>
    private static AppDbContext Context()
    {
        var currentCompany = new CurrentCompany();
        currentCompany.Set(1);
        return new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options, currentCompany);
    }

    /// <summary>Guarda un comprobante.</summary>
    /// <param name="db">Contexto.</param>
    /// <param name="document">Comprobante.</param>
    /// <returns>El comprobante guardado.</returns>
    private static async Task<Document> AddAsync(AppDbContext db, Document document)
    {
        document.CustomerDocumentType = "6";
        document.CustomerDocumentNumber = "20100000009";
        document.CustomerName = "COMERCIAL DE PRUEBA DOS S.A.C.";
        document.AmountInWords = "CIEN CON 00/100 SOLES";
        db.Documents.Add(document);
        await db.SaveChangesAsync();
        return document;
    }
}