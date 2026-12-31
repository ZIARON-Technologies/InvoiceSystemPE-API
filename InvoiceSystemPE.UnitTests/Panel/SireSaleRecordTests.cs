using InvoiceSystemPE.Application.Panel;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.UnitTests.Panel;

/// <summary>
/// Archivo de reemplazo de la propuesta del RVIE (SIRE): nombre, 33 campos por línea, notas en negativo, anulados en
/// cero y sin los comprobantes que SUNAT no aceptó.
/// </summary>
[TestFixture]
public class SireSaleRecordTests
{
    private const string Ruc = "20123456786";

    private static readonly DateOnly January = new(2027, 1, 1);

    /// <summary>Nombre: LE + RUC + AAAAMM00 + 140400 + 02 + operación, contenido, moneda y generador.</summary>
    [Test]
    public void The_name_follows_the_structure_of_sunat()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(SireSaleRecord.FileName(Ruc, January, true), Is.EqualTo("LE2012345678620270100140400021112.txt"));
            Assert.That(SireSaleRecord.FileName(Ruc, January, false), Is.EqualTo("LE2012345678620270100140400021012.txt"));
        }
    }

    /// <summary>Una factura aceptada lleva 33 campos con sus importes.</summary>
    [Test]
    public void The_invoice_carries_the_33_fields()
    {
        var line = Lines(Row("01", "F001", 5, DocumentStatus.Accepted)).Single();
        var fields = line.Split('|');

        using (Assert.EnterMultipleScope())
        {
            Assert.That(fields, Has.Length.EqualTo(34), "33 campos y la barra final.");
            Assert.That(fields[0..9], Is.EqualTo([Ruc, "EMPRESA DE PRUEBA S.A.C.", "202701", "", "15/01/2027", "", "01", "F001", "5"]));
            Assert.That(fields[10..13], Is.EqualTo(["6", "20987654326", "CLIENTE S.A."]));
            Assert.That(fields[14], Is.EqualTo("100.00"));
            Assert.That(fields[16], Is.EqualTo("18.00"));
            Assert.That(fields[25], Is.EqualTo("118.00"));
            Assert.That(fields[26], Is.EqualTo("PEN"));
            Assert.That(fields[27], Is.Empty);
        }
    }

    /// <summary>La nota de crédito va en negativo y con el comprobante que modifica.</summary>
    [Test]
    public void The_note_of_credit_goes_in_negative_with_its_reference()
    {
        var note = Row("07", "F001", 2, DocumentStatus.Accepted) with
        {
            TypeModified = "01",
            ModifiedSeries = "F001",
            NumberModified = 5,
            DateModified = new DateTime(2027, 1, 10, 0, 0, 0, DateTimeKind.Unspecified)
        };
        var fields = Lines(note).Single().Split('|');

        using (Assert.EnterMultipleScope())
        {
            Assert.That(fields[14], Is.EqualTo("-100.00"));
            Assert.That(fields[25], Is.EqualTo("-118.00"));
            Assert.That(fields[28..32], Is.EqualTo(["10/01/2027", "01", "F001", "5"]));
        }
    }

    /// <summary>El anulado va con importes en cero; el rechazado y el pendiente no se anotan.</summary>
    [Test]
    public void Voided_in_zero_and_without_rejected_nor_pending()
    {
        var lines = Lines(
            Row("01", "F001", 1, DocumentStatus.Voided),
            Row("01", "F001", 2, DocumentStatus.Rejected),
            Row("01", "F001", 3, DocumentStatus.SubmissionPending));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(lines, Has.Length.EqualTo(1));
            Assert.That(lines[0].Split('|')[25], Is.EqualTo("0.00"));
        }
    }

    /// <summary>En dólares se informa el tipo de cambio con tres decimales; la boleta sin cliente deja vacíos sus datos.</summary>
    [Test]
    public void Currency_foreign_and_receipt_without_customer()
    {
        var dollars = Row("01", "F001", 7, DocumentStatus.Accepted) with { Currency = "USD", ExchangeRate = 3.75m };
        var receipt = Row("03", "B001", 9, DocumentStatus.Accepted) with { CustomerDocumentType = "0", CustomerDocumentNumber = "-", CustomerName = "CLIENTES VARIOS" };
        var lines = Lines(dollars, receipt);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(lines[0].Split('|')[27], Is.EqualTo("3.750"));
            Assert.That(lines[1].Split('|')[10..13], Is.EqualTo(["", "", ""]));
        }
    }

    private static string[] Lines(params SaleRecordRow[] rows)
    {
        return SireSaleRecord.Generate(Ruc, "EMPRESA DE PRUEBA S.A.C.", January, rows)
            .Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
    }

    private static SaleRecordRow Row(string type, string series, int number, DocumentStatus status)
    {
        return new SaleRecordRow(type, series, number, new DateTime(2027, 1, 15, 10, 0, 0, DateTimeKind.Unspecified), "6", "20987654326", "CLIENTE S.A.",
            0m, 100m, 18m, 0m, 0m, 0m, 118m, "PEN", null, status, null, null, null, null);
    }
}