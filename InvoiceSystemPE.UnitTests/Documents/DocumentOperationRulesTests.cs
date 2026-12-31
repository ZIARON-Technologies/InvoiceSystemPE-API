using InvoiceSystemPE.Application.Documents;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.UnitTests.Documents;

/// <summary>Qué se puede hacer con un comprobante emitido: baja dentro del plazo y notas según las que ya tiene.</summary>
[TestFixture]
public sealed class DocumentOperationRulesTests
{
    /// <summary>Fecha de hoy en las pruebas.</summary>
    private static readonly DateOnly Today = new(2026, 12, 27);

    /// <summary>Recién emitida y sin notas: admite baja y notas, con el saldo completo.</summary>
    [Test]
    public void Invoice_accepted_without_notes_allows_voiding_and_notes()
    {
        var actions = DocumentOperationRules.Evaluate(Invoice(Today), null, Today);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(actions.CanVoid, Is.True);
            Assert.That(actions.VoidUntil, Is.EqualTo(new DateOnly(2027, 1, 3)));
            Assert.That(actions.CanIssueCreditNote, Is.True);
            Assert.That(actions.CanIssueDebitNote, Is.True);
            Assert.That(actions.CreditNoteBalance, Is.EqualTo(100));
        }
    }

    /// <summary>El séptimo día todavía se puede; el octavo, no (se anula con nota de crédito).</summary>
    [Test]
    public void The_voiding_expires_to_the_7_days_calendar()
    {
        var seventh = DocumentOperationRules.Evaluate(Invoice(Today.AddDays(-7)), null, Today);
        var eighth = DocumentOperationRules.Evaluate(Invoice(Today.AddDays(-8)), null, Today);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(seventh.CanVoid, Is.True);
            Assert.That(eighth.CanVoid, Is.False);
            Assert.That(eighth.NotReasonVoid, Is.EqualTo(AppResponseMessages.BusinessErrors.Conflict180));
            Assert.That(eighth.CanIssueCreditNote, Is.True, "Vencida la baja, se anula con nota de crédito.");
        }
    }

    /// <summary>Con una nota de crédito parcial: no hay baja y el saldo baja; una nota de débito sigue permitida.</summary>
    [Test]
    public void With_note_of_credit_partial_not_has_voiding_and_remains_the_balance()
    {
        var data = new DocumentStateData(1, null, null, null, 1, 0) { CreditNotesTotal = 30 };

        var actions = DocumentOperationRules.Evaluate(Invoice(Today), data, Today);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(actions.CanVoid, Is.False);
            Assert.That(actions.NotReasonVoid, Is.EqualTo(AppResponseMessages.BusinessErrors.Conflict181));
            Assert.That(actions.CreditNoteBalance, Is.EqualTo(70));
            Assert.That(actions.CanIssueCreditNote, Is.True);
            Assert.That(actions.CanIssueDebitNote, Is.True);
        }
    }

    /// <summary>Si las notas de crédito ya cubren el total, no hay saldo para otra.</summary>
    [Test]
    public void Without_balance_not_allows_other_note_of_credit()
    {
        var data = new DocumentStateData(1, null, null, null, 2, 0) { CreditNotesTotal = 100 };

        var actions = DocumentOperationRules.Evaluate(Invoice(Today), data, Today);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(actions.CanIssueCreditNote, Is.False);
            Assert.That(actions.CreditNoteBalance, Is.Zero);
        }
    }

    /// <summary>Anulada con una nota de crédito total: ni baja ni más notas.</summary>
    [Test]
    public void Voided_with_note_of_credit_total_not_allows_nothing()
    {
        var data = new DocumentStateData(1, null, null, null, 1, 0) { CreditNotesTotal = 100, VoidedWithNote = "FC01-00000001" };

        var actions = DocumentOperationRules.Evaluate(Invoice(Today), data, Today);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(actions.CanVoid, Is.False);
            Assert.That(actions.CanIssueCreditNote, Is.False);
            Assert.That(actions.CanIssueDebitNote, Is.False);
            Assert.That(actions.NoteNotReason, Is.EqualTo(AppResponseMessages.BusinessErrors.Conflict182));
        }
    }

    /// <summary>Anulada, rechazada o con la baja en proceso: no se ofrece ninguna acción.</summary>
    [Test]
    public void Voided_rejected_or_in_process_not_offers_actions()
    {
        var voided = Invoice(Today);
        voided.Status = DocumentStatus.Voided;
        var rejected = Invoice(Today);
        rejected.Status = DocumentStatus.Rejected;
        var inProcess = new DocumentStateData(1, BatchSubmissionStatus.Sent, "RA-20261227-1", null, 0, 0);

        var actions = new[]
        {
            DocumentOperationRules.Evaluate(voided, null, Today),
            DocumentOperationRules.Evaluate(rejected, null, Today),
            DocumentOperationRules.Evaluate(Invoice(Today), inProcess, Today)
        };

        Assert.That(actions.Select(a => a.CanVoid || a.CanIssueCreditNote || a.CanIssueDebitNote), Is.All.False);
    }

    /// <summary>Una nota se da de baja dentro del plazo, pero no recibe notas.</summary>
    [Test]
    public void One_note_gives_of_voiding_but_not_receives_notes()
    {
        var note = Invoice(Today);
        note.DocumentType = "07";

        var actions = DocumentOperationRules.Evaluate(note, null, Today);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(actions.CanVoid, Is.True);
            Assert.That(actions.CanIssueCreditNote, Is.False);
            Assert.That(actions.CanIssueDebitNote, Is.False);
        }
    }

    /// <summary>Factura aceptada de 100 soles emitida en la fecha indicada.</summary>
    /// <param name="issuance">Fecha de emisión.</param>
    /// <returns>La factura.</returns>
    private static Document Invoice(DateOnly issuance)
    {
        return new Document
        {
            DocumentType = "01",
            Status = DocumentStatus.Accepted,
            IssueDate = issuance.ToDateTime(new TimeOnly(10, 0), DateTimeKind.Unspecified),
            Total = 100
        };
    }
}