using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Sunat.Ubl;
using System.Xml.Linq;

namespace InvoiceSystemPE.UnitTests.Xml;

/// <summary>
/// Resumen diario (RC) y comunicación de baja (RA): estructura que SUNAT puede leer (error 0306 si no) y XSD oficial.
/// </summary>
[TestFixture]
public class BatchXmlBuilderTests
{
    /// <summary>Componentes propios de SUNAT.</summary>
    private static readonly XNamespace Sac = "urn:sunat:names:specification:ubl:peru:schema:xsd:SunatAggregateComponents-1";

    /// <summary>Componentes básicos UBL.</summary>
    private static readonly XNamespace Cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";

    /// <summary>Componentes agregados UBL.</summary>
    private static readonly XNamespace Cac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";

    /// <summary>Empresa emisora de prueba.</summary>
    private static readonly Company Issuer = new() { Id = 1, Ruc = "20000000001", LegalName = "EMPRESA DE PRUEBA S.A.C." };

    /// <summary>La baja de una factura cumple el XSD y usa las líneas sac:VoidedDocumentsLine.</summary>
    [Test]
    public void Communication_of_voiding_meets_the_schema_of_sunat()
    {
        var invoice = new Document { Id = 10, DocumentType = "01", Series = "F001", Number = 3, Currency = "PEN", Total = 100m };
        var voiding = new VoidingCommunication { Identifier = "RA-20261226-1", ReferenceDate = new DateOnly(2026, 12, 26), GenerationDate = new DateOnly(2026, 12, 26) };
        voiding.Details.Add(new VoidingCommunicationLine { Id = 1, Document = invoice, Reason = "ERROR EN LA EMISION" });

        var xml = BatchXmlBuilder.Generate(voiding, Issuer);
        var line = xml.Root.Element(Sac + "VoidedDocumentsLine");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(SunatSchemas.ValidateVoiding(xml), Is.Empty);
            Assert.That(line, Is.Not.Null);
            Assert.That(line.Element(Sac + "DocumentSerialID")?.Value, Is.EqualTo("F001"));
            Assert.That(line.Element(Sac + "DocumentNumberID")?.Value, Is.EqualTo("3"));
            Assert.That(line.Element(Sac + "VoidReasonDescription")?.Value, Is.EqualTo("ERROR EN LA EMISION"));
        }
    }

    /// <summary>El resumen que anula una boleta sin cliente cumple el XSD, con estado 3, total, importe gravado e IGV.</summary>
    [Test]
    public void Summary_for_void_receipt_without_customer_meets_the_schema_of_sunat()
    {
        var receipt = new Document
        {
            Id = 20,
            DocumentType = "03",
            Series = "B001",
            Number = 1,
            Currency = "PEN",
            CustomerDocumentType = "0",
            CustomerDocumentNumber = "-",
            TaxableTotal = 25.42m,
            TotalIgv = 4.58m,
            IgvPercentage = 18m,
            Total = 30m
        };
        var summary = new DailySummary { Identifier = "RC-20261226-1", ReferenceDate = new DateOnly(2026, 12, 26), GenerationDate = new DateOnly(2026, 12, 26) };
        summary.Details.Add(new DailySummaryLine { Id = 1, Document = receipt, Condition = ConditionSummary.Void });

        var xml = BatchXmlBuilder.Generate(summary, Issuer);
        var line = xml.Root.Element(Sac + "SummaryDocumentsLine");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(SunatSchemas.ValidateSummary(xml), Is.Empty);
            Assert.That(line, Is.Not.Null);
            Assert.That(line.Element(Cbc + "ID")?.Value, Is.EqualTo("B001-1"));
            Assert.That(line.Element(Cac + "AccountingCustomerParty"), Is.Null, "Sin cliente identificado no lleva cliente.");
            Assert.That(line.Element(Cac + "Status")?.Element(Cbc + "ConditionCode")?.Value, Is.EqualTo("3"));
            Assert.That(line.Element(Sac + "TotalAmount")?.Value, Is.EqualTo("30.00"));
            Assert.That(line.Element(Sac + "BillingPayment")?.Element(Cbc + "InstructionID")?.Value, Is.EqualTo("01"));
            Assert.That(line.Element(Cac + "TaxTotal")?.Element(Cbc + "TaxAmount")?.Value, Is.EqualTo("4.58"));
            Assert.That(line.Descendants(Cbc + "Percent").Single().Value, Is.EqualTo("18.00"), "Sin la tasa del IGV, SUNAT rechaza con 2992.");
        }
    }

    /// <summary>Una nota de boleta con cliente lleva el cliente y el documento que modifica, y cumple el XSD.</summary>
    [Test]
    public void Summary_of_note_of_receipt_with_customer_meets_the_schema_of_sunat()
    {
        var note = new Document
        {
            Id = 30,
            DocumentType = "07",
            Series = "BC01",
            Number = 1,
            Currency = "PEN",
            CustomerDocumentType = "1",
            CustomerDocumentNumber = "12345678",
            ModifiedDocumentType = "03",
            ModifiedDocumentSeries = "B001",
            ModifiedDocumentNumber = 2,
            TaxableTotal = 677.97m,
            ExemptTotal = 50m,
            TotalIgv = 122.03m,
            IgvPercentage = 18m,
            Total = 850m
        };
        var summary = new DailySummary { Identifier = "RC-20261226-2", ReferenceDate = new DateOnly(2026, 12, 26), GenerationDate = new DateOnly(2026, 12, 26) };
        summary.Details.Add(new DailySummaryLine { Id = 1, Document = note, Condition = ConditionSummary.Void });

        var xml = BatchXmlBuilder.Generate(summary, Issuer);
        var line = xml.Root.Element(Sac + "SummaryDocumentsLine");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(SunatSchemas.ValidateSummary(xml), Is.Empty);
            Assert.That(line.Element(Cac + "AccountingCustomerParty")?.Element(Cbc + "CustomerAssignedAccountID")?.Value, Is.EqualTo("12345678"));
            Assert.That(line.Element(Cac + "BillingReference")?.Element(Cac + "InvoiceDocumentReference")?.Element(Cbc + "ID")?.Value, Is.EqualTo("B001-2"));
            Assert.That(line.Elements(Sac + "BillingPayment").Select(p => p.Element(Cbc + "InstructionID").Value), Is.EqualTo(["01", "02"]));
        }
    }
}