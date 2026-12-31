using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Calculation;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Validation;
using InvoiceSystemPE.Sunat.Ubl;
using System.Xml.Linq;

namespace InvoiceSystemPE.UnitTests.Xml;

/// <summary>
/// Operaciones tributarias de la factura: exportación, detracción, percepción, retención del IGV y anticipos. Cada caso
/// comprueba el cálculo, las reglas y que el XML cumpla el esquema oficial de SUNAT.
/// </summary>
[TestFixture]
public class TaxOperationTests
{
    private static readonly XNamespace Cac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";

    private static readonly XNamespace Cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";

    private static readonly CalculationParameters Igv18 = new(IgvPercentage: 18m, IcbperPerBag: 0.50m);

    /// <summary>Detracción del 12 % de S/ 1,180: S/ 142 redondeado, con cuenta, leyenda 2006 y XML válido.</summary>
    [Test]
    public void Detraction_calculates_the_amount_and_generates_its_structure()
    {
        var invoice = Invoice(1180m);
        invoice.OperationType = OperationType.DetractionSubject;
        TaxOperations.ApplyDetraction(invoice, "037", 12m, "00-123-456789", "001");

        var xml = InvoiceXmlBuilder.Generate(invoice, Company());
        var method = xml.Root.Element(Cac + "PaymentMeans");
        var terms = xml.Root.Elements(Cac + "PaymentTerms").First(t => t.Element(Cbc + "ID")?.Value == "Detraccion");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(invoice.DetractionAmount, Is.EqualTo(142m));
            Assert.That(DocumentValidator.Validate(invoice, Company()), Is.Empty);
            Assert.That(SunatSchemas.ValidateInvoice(xml), Is.Empty);
            Assert.That(method?.Element(Cac + "PayeeFinancialAccount")?.Element(Cbc + "ID")?.Value, Is.EqualTo("00-123-456789"));
            Assert.That(terms.Element(Cbc + "PaymentMeansID")?.Value, Is.EqualTo("037"));
            Assert.That(terms.Element(Cbc + "Amount")?.Value, Is.EqualTo("142.00"));
            Assert.That(Legends(xml), Does.Contain(Legend.DetractionSubjectOperation));
        }
    }

    /// <summary>La detracción exige la cuenta y el tipo de operación 1001.</summary>
    [Test]
    public void Detraction_without_account_or_without_type_of_operation_not_passes()
    {
        var withoutAccount = Invoice(1180m);
        withoutAccount.OperationType = OperationType.DetractionSubject;
        TaxOperations.ApplyDetraction(withoutAccount, "037", 12m, null, "001");
        var withoutType = Invoice(1180m);
        TaxOperations.ApplyDetraction(withoutType, "037", 12m, "00-123-456789", "001");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Fields(withoutAccount), Does.Contain("detraction.account"));
            Assert.That(Fields(withoutType), Does.Contain("detraction"));
        }
    }

    /// <summary>Percepción del 2 %: cargo 51, importe total con percepción, leyenda 2000 y XML válido.</summary>
    [Test]
    public void Perception_calculates_the_charge_and_generates_its_structure()
    {
        var invoice = Invoice(1000m);
        invoice.OperationType = OperationType.PerceptionSubject;
        TaxOperations.ApplyPerception(invoice, DiscountCharge.InternalSalePerception);

        var xml = InvoiceXmlBuilder.Generate(invoice, Company());
        var charge = xml.Root.Elements(Cac + "AllowanceCharge").Single(a => a.Element(Cbc + "AllowanceChargeReasonCode")?.Value == "51");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(invoice.PerceptionAmount, Is.EqualTo(20m));
            Assert.That(invoice.TotalPerception, Is.EqualTo(1020m));
            Assert.That(DocumentValidator.Validate(invoice, Company()), Is.Empty);
            Assert.That(SunatSchemas.ValidateInvoice(xml), Is.Empty);
            Assert.That(charge.Element(Cbc + "ChargeIndicator")?.Value, Is.EqualTo("true"));
            Assert.That(charge.Element(Cbc + "Amount")?.Value, Is.EqualTo("20.00"));
            Assert.That(Legends(xml), Does.Contain(Legend.PerceptionDocument));
        }
    }

    /// <summary>La percepción solo se emite al contado.</summary>
    [Test]
    public void Perception_to_credit_not_passes()
    {
        var invoice = Invoice(1000m);
        invoice.OperationType = OperationType.PerceptionSubject;
        invoice.PaymentTerms = PaymentTerms.Credit;
        invoice.Installments = [new DocumentInstallment { Number = 1, Amount = 1000m, DueDate = new DateOnly(2027, 2, 15) }];
        TaxOperations.ApplyPerception(invoice, DiscountCharge.InternalSalePerception);

        Assert.That(Fields(invoice), Does.Contain("paymentTerms"));
    }

    /// <summary>Retención del 3 %: descuento 62, neto pendiente sin la retención y XML válido.</summary>
    [Test]
    public void Withholding_calculates_the_discount_and_the_net_pending()
    {
        var invoice = Invoice(1180m);
        TaxOperations.ApplyWithholding(invoice);
        invoice.PaymentTerms = PaymentTerms.Credit;
        invoice.Installments = [new DocumentInstallment { Number = 1, Amount = 1144.60m, DueDate = new DateOnly(2027, 2, 15) }];

        var xml = InvoiceXmlBuilder.Generate(invoice, Company());
        var discount = xml.Root.Elements(Cac + "AllowanceCharge").Single(a => a.Element(Cbc + "AllowanceChargeReasonCode")?.Value == "62");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(invoice.WithholdingAmount, Is.EqualTo(35.40m));
            Assert.That(TaxOperations.PendingNet(invoice), Is.EqualTo(1144.60m));
            Assert.That(DocumentValidator.Validate(invoice, Company()), Is.Empty);
            Assert.That(SunatSchemas.ValidateInvoice(xml), Is.Empty);
            Assert.That(discount.Element(Cbc + "ChargeIndicator")?.Value, Is.EqualTo("false"));
            Assert.That(discount.Element(Cbc + "Amount")?.Value, Is.EqualTo("35.40"));
        }
    }

    /// <summary>La retención no se aplica a operaciones de hasta S/ 700.</summary>
    [Test]
    public void Withholding_of_until_700_soles_not_passes()
    {
        var invoice = Invoice(500m);
        TaxOperations.ApplyWithholding(invoice);

        Assert.That(Fields(invoice), Does.Contain("withholding"));
    }

    /// <summary>
    /// Anticipo gravado de S/ 236 sobre una venta de S/ 1,180: IGV sobre S/ 800, importe a pagar S/ 944 y estructura
    /// del anticipo (referencia, pago anticipado y descuento 04).
    /// </summary>
    [Test]
    public void Prepayments_reduce_the_base_and_the_amount_to_pay()
    {
        var invoice = Invoice(1180m);
        invoice.Prepayments =
        [
            new DocumentPrepayment
            {
                Order = 1, DocumentType = DocumentType.Invoice, SeriesNumber = "F001-10", PaymentDate = new DateOnly(2027, 1, 5),
                Total = 236m, Taxable = 200m
            }
        ];
        TaxOperations.ApplyPrepayments(invoice);

        var xml = InvoiceXmlBuilder.Generate(invoice, Company());
        var totals = xml.Root.Element(Cac + "LegalMonetaryTotal");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(invoice.TotalIgv, Is.EqualTo(144m));
            Assert.That(invoice.SalePriceTotal, Is.EqualTo(1180m));
            Assert.That(invoice.Total, Is.EqualTo(944m));
            Assert.That(DocumentValidator.Validate(invoice, Company()), Is.Empty);
            Assert.That(SunatSchemas.ValidateInvoice(xml), Is.Empty);
            Assert.That(totals?.Element(Cbc + "PrepaidAmount")?.Value, Is.EqualTo("236.00"));
            Assert.That(totals?.Element(Cbc + "PayableAmount")?.Value, Is.EqualTo("944.00"));
            Assert.That(xml.Root.Element(Cac + "PrepaidPayment")?.Element(Cbc + "PaidAmount")?.Value, Is.EqualTo("236.00"));
            Assert.That(xml.Root.Elements(Cac + "AllowanceCharge").Any(a => a.Element(Cbc + "AllowanceChargeReasonCode")?.Value == DiscountCharge.TaxablePrepayment));
        }
    }

    /// <summary>Un anticipo mayor que la venta no pasa.</summary>
    [Test]
    public void Prepayment_greater_that_the_sale_not_passes()
    {
        var invoice = Invoice(118m);
        invoice.Prepayments =
        [
            new DocumentPrepayment
            {
                Order = 1, DocumentType = DocumentType.Invoice, SeriesNumber = "F001-10", PaymentDate = new DateOnly(2027, 1, 5),
                Total = 236m, Taxable = 200m
            }
        ];
        TaxOperations.ApplyPrepayments(invoice);

        Assert.That(Fields(invoice), Does.Contain("prepayments"));
    }

    /// <summary>Exportación de bienes: ítems 40, cliente no domiciliado, sin IGV y XML válido.</summary>
    [Test]
    public void Export_not_carries_igv_and_meets_the_schema()
    {
        var invoice = Invoice(500m, IgvAffectationType.Export);
        invoice.OperationType = OperationType.WellExport;
        invoice.CustomerDocumentType = IdentityDocumentType.Passport;
        invoice.CustomerDocumentNumber = "AB123456";
        invoice.CustomerName = "FOREIGN BUYER LLC";
        TaxOperations.ApplyPrepayments(invoice);

        var xml = InvoiceXmlBuilder.Generate(invoice, Company());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(invoice.TotalIgv, Is.Zero);
            Assert.That(invoice.ExportTotal, Is.EqualTo(500m));
            Assert.That(DocumentValidator.Validate(invoice, Company()), Is.Empty);
            Assert.That(SunatSchemas.ValidateInvoice(xml), Is.Empty);
        }
    }

    /// <summary>En una exportación todos los ítems van como exportación, y el cliente no tiene RUC.</summary>
    [Test]
    public void Export_with_item_taxable_or_customer_with_ruc_not_passes()
    {
        var invoice = Invoice(500m);
        invoice.OperationType = OperationType.WellExport;

        Assert.That(Fields(invoice), Has.Some.StartsWith("items["));
    }

    /// <summary>La boleta no admite estas operaciones.</summary>
    [Test]
    public void The_receipt_not_allows_operations_tax()
    {
        var receipt = Invoice(1180m);
        receipt.DocumentType = DocumentType.Receipt;
        receipt.Series = "B001";
        TaxOperations.ApplyWithholding(receipt);

        Assert.That(Fields(receipt), Does.Contain("operationType"));
    }

    private static Company Company()
    {
        return new()
        {
            Ruc = "20123456786",
            LegalName = "EMPRESA DE PRUEBA S.A.C.",
            Address = "AV. LOS OLIVOS 123",
            Department = "LIMA",
            Province = "LIMA",
            District = "MIRAFLORES",
            Ubigeo = "150122",
            DetractionAccount = "00-123-456789"
        };
    }

    private static Document Invoice(decimal price, string affectation = IgvAffectationType.Taxable)
    {
        var document = new Document
        {
            DocumentType = DocumentType.Invoice,
            Series = "F001",
            Number = 50,
            IssueDate = new DateTime(2027, 1, 15, 10, 0, 0, DateTimeKind.Unspecified),
            CustomerDocumentType = IdentityDocumentType.Ruc,
            CustomerDocumentNumber = "20987654326",
            CustomerName = "CLIENTE DE PRUEBA S.A.",
            CustomerAddress = "JR. LA UNIÓN 456"
        };
        CalculatedDocument.Apply(document,
            [new SaleLine(new SaleItem(1, price, affectation), "Producto de prueba", Code: "P001")], Igv18);
        TaxOperations.ApplyPrepayments(document);

        return document;
    }

    private static List<string> Fields(Document document)
    {
        return [.. DocumentValidator.Validate(document, Company()).Select(e => e.Field)];
    }

    private static List<string> Legends(XDocument xml)
    {
        return [.. xml.Root.Elements(Cbc + "Note").Select(n => (string)n.Attribute("languageLocaleID"))];
    }
}