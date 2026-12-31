using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Calculation;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Sunat.Ubl;
using System.Xml.Linq;

namespace InvoiceSystemPE.UnitTests.Xml;

/// <summary>
/// Pruebas de invoice xml builder.
/// </summary>
[TestFixture]
public class InvoiceXmlBuilderTests
{

    /// <summary>
    /// Almacena el estado asociado a Cac.
    /// </summary>
    private static readonly XNamespace Cac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";

    /// <summary>
    /// Almacena el estado asociado a Cbc.
    /// </summary>
    private static readonly XNamespace Cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";

    /// <summary>
    /// Almacena el estado asociado a Igv18.
    /// </summary>
    private static readonly CalculationParameters Igv18 = new(IgvPercentage: 18m, IcbperPerBag: 0.50m);

    /// <summary>
    /// Almacena el estado asociado a PaymentMethodsAtCredit.
    /// </summary>
    private static readonly string[] PaymentMethodsAtCredit = ["Credito", "Cuota001", "Cuota002", "Cuota003"];

    /// <summary>
    /// Almacena el estado asociado a DollarsOnly.
    /// </summary>
    private static readonly string[] DollarsOnly = ["USD"];

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    private static Company TestCompany()
    {
        return new()
        {
            Ruc = "20123456789",
            LegalName = "EMPRESA DE PRUEBA S.A.C.",
            TradeName = "Tienda & Prueba",
            Address = "AV. LOS OLIVOS 123",
            Neighborhood = "LOS OLIVOS",
            Department = "LIMA",
            Province = "LIMA",
            District = "MIRAFLORES",
            Ubigeo = "150122"
        }
        ;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="parameters">Valor de entrada 'parameters'.</param>
    /// <param name="lines">Valor de entrada 'lines'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static Document Invoice(CalculationParameters parameters = null, params SaleLine[] lines)
    {
        var document = new Document
        {
            DocumentType = DocumentType.Invoice,
            Series = "F001",
            Number = 123,
            IssueDate = new DateTime(2027, 1, 15, 10, 30, 45, DateTimeKind.Unspecified),
            CustomerDocumentType = IdentityDocumentType.Ruc,
            CustomerDocumentNumber = "20987654321",
            CustomerName = "CLIENTE <PRUEBA> S.A.",
            CustomerAddress = "JR. LA UNIÓN 456"
        };
        CalculatedDocument.Apply(document, lines, parameters ?? Igv18);

        return document;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="quantity">Valor de entrada 'quantity'.</param>
    /// <param name="price">Valor de entrada 'price'.</param>
    /// <param name="affectation">Valor de entrada 'affectation'.</param>
    /// <param name="discount">Valor de entrada 'discount'.</param>
    /// <param name="bag">Valor de entrada 'bag'.</param>
    /// <param name="sunatCode">Valor de entrada 'sunatCode'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static SaleLine Line(decimal quantity, decimal price, string affectation = IgvAffectationType.Taxable,
        decimal discount = 0m, bool bag = false, string sunatCode = null)
    {
        return new(new SaleItem(quantity, price, affectation, discount, bag), "Producto de prueba", Code: "P001", SunatProductCode: sunatCode);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="xml">Valor de entrada 'xml'.</param>
    /// <param name="path">Valor de entrada 'path'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static string Value(XContainer xml, params XName[] path)
    {
        return path.Aggregate<XName, XElement>(xml as XElement ?? ((XDocument)xml).Root, (e, name) => e?.Element(name))?.Value;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void The_invoice_meets_the_schema_official_of_sunat()
    {
        var document = Invoice(null, Line(2, 59.00m, sunatCode: "10101502"), Line(1, 9.90m));

        var xml = InvoiceXmlBuilder.Generate(document, TestCompany());

        Assert.That(SunatSchemas.ValidateInvoice(xml), Is.Empty);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void The_validation_against_the_schema_detects_a_xml_bad_formed()
    {
        var xml = InvoiceXmlBuilder.Generate(Invoice(null, Line(1, 118.00m)), TestCompany());
        xml.Root.Element(Cac + "LegalMonetaryTotal").Add(new XElement(Cbc + "EtiquetaInventada", "x"));

        Assert.That(SunatSchemas.ValidateInvoice(xml), Is.Not.Empty);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Carries_the_header_and_the_totals_of_document()
    {
        var document = Invoice(null, Line(1, 118.00m));

        var xml = InvoiceXmlBuilder.Generate(document, TestCompany());
        var root = xml.Root;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Value(xml, Cbc + "UBLVersionID"), Is.EqualTo("2.1"));
            Assert.That(Value(xml, Cbc + "CustomizationID"), Is.EqualTo("2.0"));
            Assert.That(Value(xml, Cbc + "ID"), Is.EqualTo("F001-123"));
            Assert.That(Value(xml, Cbc + "IssueDate"), Is.EqualTo("2027-01-15"));
            Assert.That(Value(xml, Cbc + "IssueTime"), Is.EqualTo("10:30:45"));
            Assert.That(Value(xml, Cbc + "InvoiceTypeCode"), Is.EqualTo("01"));
            Assert.That(root.Element(Cbc + "InvoiceTypeCode").Attribute("listID").Value, Is.EqualTo("0101"));
            Assert.That(Value(xml, Cbc + "DocumentCurrencyCode"), Is.EqualTo("PEN"));
            Assert.That(root.Element(Cbc + "Note").Attribute("languageLocaleID").Value, Is.EqualTo("1000"));
            Assert.That(Value(xml, Cbc + "Note"), Is.EqualTo("CIENTO DIECIOCHO CON 00/100 SOLES"));
            Assert.That(Value(xml, Cac + "TaxTotal", Cbc + "TaxAmount"), Is.EqualTo("18.00"));
            Assert.That(Value(xml, Cac + "LegalMonetaryTotal", Cbc + "LineExtensionAmount"), Is.EqualTo("100.00"));
            Assert.That(Value(xml, Cac + "LegalMonetaryTotal", Cbc + "TaxInclusiveAmount"), Is.EqualTo("118.00"));
            Assert.That(Value(xml, Cac + "LegalMonetaryTotal", Cbc + "PayableAmount"), Is.EqualTo("118.00"));
            Assert.That(InvoiceXmlBuilder.FileName(document, TestCompany()), Is.EqualTo("20123456789-01-F001-123"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Identifies_to_issuer_and_to_customer_without_alter_characters_special()
    {
        var xml = InvoiceXmlBuilder.Generate(Invoice(null, Line(1, 118.00m)), TestCompany());

        var issuer = xml.Root.Element(Cac + "AccountingSupplierParty").Element(Cac + "Party");
        var customer = xml.Root.Element(Cac + "AccountingCustomerParty").Element(Cac + "Party");
        using (Assert.EnterMultipleScope())
        {
            Assert.That(Value(issuer, Cac + "PartyIdentification", Cbc + "ID"), Is.EqualTo("20123456789"));
            Assert.That(issuer.Element(Cac + "PartyIdentification").Element(Cbc + "ID").Attribute("schemeID").Value, Is.EqualTo("6"));
            Assert.That(Value(issuer, Cac + "PartyName", Cbc + "Name"), Is.EqualTo("Tienda & Prueba"));
            Assert.That(Value(issuer, Cac + "PartyLegalEntity", Cbc + "RegistrationName"), Is.EqualTo("EMPRESA DE PRUEBA S.A.C."));
            Assert.That(Value(issuer, Cac + "PartyLegalEntity", Cac + "RegistrationAddress", Cbc + "AddressTypeCode"), Is.EqualTo("0000"));
            Assert.That(Value(issuer, Cac + "PartyLegalEntity", Cac + "RegistrationAddress", Cbc + "ID"), Is.EqualTo("150122"));
            Assert.That(Value(customer, Cac + "PartyIdentification", Cbc + "ID"), Is.EqualTo("20987654321"));
            Assert.That(Value(customer, Cac + "PartyLegalEntity", Cbc + "RegistrationName"), Is.EqualTo("CLIENTE <PRUEBA> S.A."));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Each_line_carries_quantity_prices_tax_and_code_of_product()
    {
        var xml = InvoiceXmlBuilder.Generate(Invoice(null, Line(2, 59.00m, sunatCode: "10101502")), TestCompany());

        var line = xml.Root.Element(Cac + "InvoiceLine");
        var subtotal = line.Element(Cac + "TaxTotal").Element(Cac + "TaxSubtotal");
        using (Assert.EnterMultipleScope())
        {
            Assert.That(Value(line, Cbc + "ID"), Is.EqualTo("1"));
            Assert.That(Value(line, Cbc + "InvoicedQuantity"), Is.EqualTo("2"));
            Assert.That(line.Element(Cbc + "InvoicedQuantity").Attribute("unitCode").Value, Is.EqualTo("NIU"));
            Assert.That(Value(line, Cbc + "LineExtensionAmount"), Is.EqualTo("100.00"));
            Assert.That(Value(line, Cac + "PricingReference", Cac + "AlternativeConditionPrice", Cbc + "PriceAmount"), Is.EqualTo("59.00"));
            Assert.That(Value(line, Cac + "PricingReference", Cac + "AlternativeConditionPrice", Cbc + "PriceTypeCode"), Is.EqualTo("01"));
            Assert.That(Value(line, Cac + "Price", Cbc + "PriceAmount"), Is.EqualTo("50.00"));
            Assert.That(Value(subtotal, Cbc + "TaxableAmount"), Is.EqualTo("100.00"));
            Assert.That(Value(subtotal, Cbc + "TaxAmount"), Is.EqualTo("18.00"));
            Assert.That(Value(subtotal, Cac + "TaxCategory", Cbc + "Percent"), Is.EqualTo("18.00"));
            Assert.That(Value(subtotal, Cac + "TaxCategory", Cbc + "TaxExemptionReasonCode"), Is.EqualTo("10"));
            Assert.That(Value(subtotal, Cac + "TaxCategory", Cac + "TaxScheme", Cbc + "ID"), Is.EqualTo("1000"));
            Assert.That(Value(subtotal, Cac + "TaxCategory", Cac + "TaxScheme", Cbc + "Name"), Is.EqualTo("IGV"));
            Assert.That(Value(subtotal, Cac + "TaxCategory", Cac + "TaxScheme", Cbc + "TaxTypeCode"), Is.EqualTo("VAT"));
            Assert.That(Value(line, Cac + "Item", Cbc + "Description"), Is.EqualTo("Producto de prueba"));
            Assert.That(Value(line, Cac + "Item", Cac + "SellersItemIdentification", Cbc + "ID"), Is.EqualTo("P001"));
            Assert.That(Value(line, Cac + "Item", Cac + "CommodityClassification", Cbc + "ItemClassificationCode"), Is.EqualTo("10101502"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Without_code_of_product_sunat_not_sends_the_label()
    {
        var xml = InvoiceXmlBuilder.Generate(Invoice(null, Line(1, 10m)), TestCompany());

        Assert.That(xml.Descendants(Cac + "CommodityClassification"), Is.Empty);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Invoice_to_cash_declares_the_form_of_payment()
    {
        var xml = InvoiceXmlBuilder.Generate(Invoice(null, Line(1, 118.00m)), TestCompany());

        var terms = xml.Root.Elements(Cac + "PaymentTerms").ToList();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(terms, Has.Count.EqualTo(1));
            Assert.That(Value(terms[0], Cbc + "ID"), Is.EqualTo("FormaPago"));
            Assert.That(Value(terms[0], Cbc + "PaymentMeansID"), Is.EqualTo("Contado"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Invoice_to_credit_declares_the_amount_pending_and_the_installments()
    {
        var document = Invoice(null, Line(1, 300.00m));
        document.PaymentTerms = PaymentTerms.Credit;
        document.DueDate = new DateOnly(2027, 4, 15);
        document.Installments =
        [
            new DocumentInstallment { Number = 1, Amount = 100.00m, DueDate = new DateOnly(2027, 2, 15) },
            new DocumentInstallment { Number = 2, Amount = 100.00m, DueDate = new DateOnly(2027, 3, 15) },
            new DocumentInstallment { Number = 3, Amount = 100.00m, DueDate = new DateOnly(2027, 4, 15) }
        ];

        var xml = InvoiceXmlBuilder.Generate(document, TestCompany());

        var terms = xml.Root.Elements(Cac + "PaymentTerms").ToList();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(SunatSchemas.ValidateInvoice(xml), Is.Empty);
            Assert.That(Value(xml, Cbc + "DueDate"), Is.EqualTo("2027-04-15"));
            Assert.That(terms.Select(t => Value(t, Cbc + "PaymentMeansID")), Is.EqualTo(PaymentMethodsAtCredit));
            Assert.That(Value(terms[0], Cbc + "Amount"), Is.EqualTo("300.00"));
            Assert.That(Value(terms[2], Cbc + "Amount"), Is.EqualTo("100.00"));
            Assert.That(Value(terms[2], Cbc + "PaymentDueDate"), Is.EqualTo("2027-03-15"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void The_receipt_not_carries_form_of_payment_and_allows_customer_without_document()
    {
        var document = Invoice(null, Line(1, 25.00m));
        document.DocumentType = DocumentType.Receipt;
        document.Series = "B001";
        document.CustomerDocumentType = IdentityDocumentType.WithoutDocument;
        document.CustomerDocumentNumber = "-";
        document.CustomerName = "CLIENTES VARIOS";
        document.CustomerAddress = null;

        var xml = InvoiceXmlBuilder.Generate(document, TestCompany());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(SunatSchemas.ValidateInvoice(xml), Is.Empty);
            Assert.That(Value(xml, Cbc + "InvoiceTypeCode"), Is.EqualTo("03"));
            Assert.That(Value(xml, Cbc + "ID"), Is.EqualTo("B001-123"));
            Assert.That(xml.Root.Elements(Cac + "PaymentTerms"), Is.Empty);
            Assert.That(xml.Root.Element(Cac + "AccountingCustomerParty").Descendants(Cbc + "ID").First().Attribute("schemeID").Value, Is.EqualTo("0"));
            Assert.That(InvoiceXmlBuilder.FileName(document, TestCompany()), Is.EqualTo("20123456789-03-B001-123"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Document_mixed_reports_a_subtotal_by_each_tax()
    {
        var document = Invoice(null,
            Line(1, 118.00m),
            Line(1, 50.00m, IgvAffectationType.Exempt),
            Line(1, 20.00m, IgvAffectationType.Nontaxable),
            Line(2, 10.00m, "15"),
            Line(3, 0.10m, bag: true));

        var xml = InvoiceXmlBuilder.Generate(document, TestCompany());

        var subtotals = xml.Root.Element(Cac + "TaxTotal").Elements(Cac + "TaxSubtotal")
            .ToDictionary(
                s => Value(s, Cac + "TaxCategory", Cac + "TaxScheme", Cbc + "ID"),
                s => (Base: Value(s, Cbc + "TaxableAmount"), Amount: Value(s, Cbc + "TaxAmount")));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(SunatSchemas.ValidateInvoice(xml), Is.Empty);
            Assert.That(subtotals[Tax.Igv], Is.EqualTo(("100.25", "18.05")));
            Assert.That(subtotals[Tax.Exempt], Is.EqualTo(("50.00", "0.00")));
            Assert.That(subtotals[Tax.Nontaxable], Is.EqualTo(("20.00", "0.00")));
            Assert.That(subtotals[Tax.Free], Is.EqualTo(("20.00", "3.60")));
            Assert.That(subtotals[Tax.Icbper], Is.EqualTo(((string)null, "1.50")));
            Assert.That(Value(xml, Cac + "TaxTotal", Cbc + "TaxAmount"), Is.EqualTo("19.55"));
            Assert.That(Value(xml, Cac + "LegalMonetaryTotal", Cbc + "PayableAmount"), Is.EqualTo("189.80"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void The_line_free_goes_with_value_unit_zero_and_value_referential()
    {
        var xml = InvoiceXmlBuilder.Generate(Invoice(null, Line(1, 118.00m), Line(2, 10.00m, "15")), TestCompany());

        var line = xml.Root.Elements(Cac + "InvoiceLine").Last();
        var subtotal = line.Element(Cac + "TaxTotal").Element(Cac + "TaxSubtotal");
        using (Assert.EnterMultipleScope())
        {
            Assert.That(Value(line, Cac + "Price", Cbc + "PriceAmount"), Is.EqualTo("0.00"));
            Assert.That(Value(line, Cac + "PricingReference", Cac + "AlternativeConditionPrice", Cbc + "PriceAmount"), Is.EqualTo("10.00"));
            Assert.That(Value(line, Cac + "PricingReference", Cac + "AlternativeConditionPrice", Cbc + "PriceTypeCode"), Is.EqualTo("02"));
            Assert.That(Value(line, Cbc + "LineExtensionAmount"), Is.EqualTo("20.00"));
            Assert.That(Value(line, Cac + "TaxTotal", Cbc + "TaxAmount"), Is.EqualTo("0.00"));
            Assert.That(Value(subtotal, Cbc + "TaxAmount"), Is.EqualTo("3.60"));
            Assert.That(Value(subtotal, Cac + "TaxCategory", Cbc + "Percent"), Is.EqualTo("18.00"));
            Assert.That(Value(subtotal, Cac + "TaxCategory", Cac + "TaxScheme", Cbc + "ID"), Is.EqualTo("9996"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void The_discounts_report_by_item_and_to_level_global()
    {
        var document = Invoice(Igv18 with
        {
            PercentageGlobalDiscount = 10m
        }, Line(2, 118.00m, discount: 10m));

        var xml = InvoiceXmlBuilder.Generate(document, TestCompany());

        var global = xml.Root.Element(Cac + "AllowanceCharge");
        var byItem = xml.Root.Element(Cac + "InvoiceLine").Element(Cac + "AllowanceCharge");
        using (Assert.EnterMultipleScope())
        {
            Assert.That(SunatSchemas.ValidateInvoice(xml), Is.Empty);
            Assert.That(Value(byItem, Cbc + "ChargeIndicator"), Is.EqualTo("false"));
            Assert.That(Value(byItem, Cbc + "AllowanceChargeReasonCode"), Is.EqualTo("00"));
            Assert.That(Value(byItem, Cbc + "MultiplierFactorNumeric"), Is.EqualTo("0.10000"));
            Assert.That(Value(byItem, Cbc + "Amount"), Is.EqualTo("20.00"));
            Assert.That(Value(byItem, Cbc + "BaseAmount"), Is.EqualTo("200.00"));
            Assert.That(Value(global, Cbc + "AllowanceChargeReasonCode"), Is.EqualTo("02"));
            Assert.That(Value(global, Cbc + "MultiplierFactorNumeric"), Is.EqualTo("0.10000"));
            Assert.That(Value(global, Cbc + "Amount"), Is.EqualTo("18.00"));
            Assert.That(Value(global, Cbc + "BaseAmount"), Is.EqualTo("180.00"));
            Assert.That(Value(xml, Cac + "LegalMonetaryTotal", Cbc + "PayableAmount"), Is.EqualTo("191.16"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void All_the_amounts_carry_the_currency_of_document()
    {
        var document = new Document
        {
            DocumentType = DocumentType.Invoice,
            Series = "F001",
            Number = 7,
            Currency = Currency.Dollars,
            IssueDate = new DateTime(2027, 2, 1, 9, 0, 0, DateTimeKind.Unspecified),
            CustomerDocumentType = IdentityDocumentType.Ruc,
            CustomerDocumentNumber = "20987654321",
            CustomerName = "CLIENTE S.A."
        };
        CalculatedDocument.Apply(document, [Line(1, 250.75m)], Igv18);

        var xml = InvoiceXmlBuilder.Generate(document, TestCompany());

        var currencies = xml.Descendants().Attributes("currencyID").Select(a => a.Value).Distinct().ToList();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(currencies, Is.EqualTo(DollarsOnly));
            Assert.That(Value(xml, Cbc + "Note"), Is.EqualTo("DOSCIENTOS CINCUENTA CON 75/100 DÓLARES AMERICANOS"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void The_notes_generate_its_structure_and_schema_official()
    {
        var creditNote = Note(DocumentType.CreditNote, CreditNoteReason.OperationVoiding);
        var debitNote = Note(DocumentType.DebitNote, DebitNoteReason.ValueIncrease);
        var withoutItems = Invoice(null, Line(1, 10m));
        withoutItems.Items.Clear();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(SunatSchemas.ValidateCreditNote(InvoiceXmlBuilder.Generate(creditNote, TestCompany())), Is.Empty);
            Assert.That(SunatSchemas.ValidateDebitNote(InvoiceXmlBuilder.Generate(debitNote, TestCompany())), Is.Empty);
            Assert.That(() => InvoiceXmlBuilder.Generate(withoutItems, TestCompany()), Throws.ArgumentException);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="type">Valor de entrada 'type'.</param>
    /// <param name="reason">Valor de entrada 'reason'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static Document Note(string type, string reason)
    {
        var note = Invoice(null, Line(1, 118m));
        note.DocumentType = type;
        note.ModifiedDocumentType = DocumentType.Invoice;
        note.ModifiedDocumentSeries = "F001";
        note.ModifiedDocumentNumber = 100;
        note.ReasonCode = reason;
        note.DescriptionReason = "Corrección solicitada por el cliente";

        return note;
    }
}