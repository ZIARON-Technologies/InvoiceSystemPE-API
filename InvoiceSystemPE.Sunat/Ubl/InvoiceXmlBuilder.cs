using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using System.Globalization;
using System.Xml.Linq;

namespace InvoiceSystemPE.Sunat.Ubl;

/// <summary>
/// Genera el XML UBL 2.1 de una factura, boleta, nota de crédito o nota de débito a partir de un comprobante ya calculado.
/// El XML sale sin firma: la firma digital se agrega después dentro de <c>ext:UBLExtensions</c>.
/// Estructura y reglas: <c>docs/EMISION-SUNAT.md</c> y <c>docs/sunat/REGLAS-FACTURA.md</c>.
/// </summary>
public static class InvoiceXmlBuilder
{
    /// <summary>
    /// Identificador de la firma dentro del XML; la firma digital debe usar este mismo Id.
    /// </summary>
    public const string IdSignature = "SignatureSP";

    /// <summary>
    /// Almacena el estado asociado a NsInvoice.
    /// </summary>
    private static readonly XNamespace NsInvoice = "urn:oasis:names:specification:ubl:schema:xsd:Invoice-2";

    /// <summary>
    /// Almacena el estado asociado a NsCreditNote.
    /// </summary>
    private static readonly XNamespace NsCreditNote = "urn:oasis:names:specification:ubl:schema:xsd:CreditNote-2";

    /// <summary>
    /// Almacena el estado asociado a NsDebitNote.
    /// </summary>
    private static readonly XNamespace NsDebitNote = "urn:oasis:names:specification:ubl:schema:xsd:DebitNote-2";

    /// <summary>
    /// Almacena el estado asociado a Cac.
    /// </summary>
    private static readonly XNamespace Cac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";

    /// <summary>
    /// Almacena el estado asociado a Cbc.
    /// </summary>
    private static readonly XNamespace Cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";

    /// <summary>
    /// Almacena el estado asociado a Ext.
    /// </summary>
    private static readonly XNamespace Ext = "urn:oasis:names:specification:ubl:schema:xsd:CommonExtensionComponents-2";

    /// <summary>
    /// Almacena el estado asociado a Ds.
    /// </summary>
    private static readonly XNamespace Ds = "http://www.w3.org/2000/09/xmldsig#";

    // Nombres de etiquetas UBL que se repiten.
    /// <summary>
    /// Define el valor constante TaxAmount.
    /// </summary>
    private const string TaxAmount = "TaxAmount";

    /// <summary>
    /// Define el valor constante TaxSubtotal.
    /// </summary>
    private const string TaxSubtotal = "TaxSubtotal";

    /// <summary>
    /// Define el valor constante TaxCategory.
    /// </summary>
    private const string TaxCategory = "TaxCategory";

    /// <summary>
    /// Nombre del archivo sin extensión: RUC-tipo-serie-número (p. ej. 20123456789-01-F001-123).
    /// </summary>
    /// <param name="document">Valor de entrada 'document'.</param>
    /// <param name="company">Valor de entrada 'company'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static string FileName(Document document, Company company)
    {
        return $"{company.Ruc}-{document.DocumentType}-{document.Series}-{document.Number.ToString(CultureInfo.InvariantCulture)}";
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="document">Valor de entrada 'document'.</param>
    /// <param name="company">Valor de entrada 'company'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static XDocument Generate(Document document, Company company)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(company);

        if (document.DocumentType is not (DocumentType.Invoice or DocumentType.Receipt or DocumentType.CreditNote or DocumentType.DebitNote))
        {
            throw new ArgumentException(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.TechnicalTemplates.Message019, (object)(document.DocumentType)), nameof(document));
        }

        var items = document.Items.OrderBy(i => i.Order).ToList();
        if (items.Count == 0)
        {
            throw new ArgumentException(AppResponseMessages.TechnicalErrors.Message117, nameof(document));
        }

        var currency = document.Currency;
        var (nameSpace, rootName, typeName, lineName, quantityName) = document.DocumentType switch
        {
            DocumentType.CreditNote => (NsCreditNote, "CreditNote", "CreditNoteTypeCode", "CreditNoteLine", "CreditedQuantity"),
            DocumentType.DebitNote => (NsDebitNote, "DebitNote", (string)null, "DebitNoteLine", "DebitedQuantity"),
            _ => (NsInvoice, "Invoice", "InvoiceTypeCode", "InvoiceLine", "InvoicedQuantity")
        };

#pragma warning disable S1192
        var root = new XElement(nameSpace + rootName,
            new XAttribute(XNamespace.Xmlns + "cac", Cac),
            new XAttribute(XNamespace.Xmlns + "cbc", Cbc),
            new XAttribute(XNamespace.Xmlns + "ds", Ds),
            new XAttribute(XNamespace.Xmlns + "ext", Ext),
            // Aquí se inserta la firma digital (Etapa 2).
            new XElement(Ext + "UBLExtensions", new XElement(Ext + "UBLExtension", new XElement(Ext + "ExtensionContent"))),
            new XElement(Cbc + "UBLVersionID", "2.1"),
            new XElement(Cbc + "CustomizationID", "2.0"),
            new XElement(Cbc + "ID", $"{document.Series}-{document.Number.ToString(CultureInfo.InvariantCulture)}"),
            new XElement(Cbc + "IssueDate", document.IssueDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
            new XElement(Cbc + "IssueTime", document.IssueDate.ToString("HH:mm:ss", CultureInfo.InvariantCulture)),
            document.DueDate is { } expiration && document.DocumentType == DocumentType.Invoice
                ? new XElement(Cbc + "DueDate", expiration.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))
                : null,
            typeName is null ? null : new XElement(Cbc + typeName, new XAttribute("listID", document.OperationType), document.DocumentType),
            Legends(document),
            new XElement(Cbc + "DocumentCurrencyCode", currency),
            NoteReference(document),
            PrepaymentReferences(document, company),
            Signature(company),
            Issuer(company),
            Customer(document),
            DetractionPaymentMethod(document),
            PerceptionDetractionTerms(document),
            PaymentForm(document),
            PrepaidPayments(document),
            GlobalDiscount(document, items),
            PrepaymentDiscounts(document),
            PerceptionCharge(document),
            WithholdingDiscount(document),
            TaxesTotal(document, items),
            new XElement(Cac + (document.DocumentType == DocumentType.DebitNote ? "RequestedMonetaryTotal" : "LegalMonetaryTotal"),
                Amount("LineExtensionAmount", SaleValueTotal(document), currency),
                Amount("TaxInclusiveAmount", SalePrice(document), currency),
                document.PrepaymentsTotal > 0 ? Amount("PrepaidAmount", document.PrepaymentsTotal, currency) : null,
                Amount("PayableAmount", document.Total, currency)),
            items.Select(i => Line(i, currency, lineName, quantityName)));
#pragma warning restore S1192

        return new XDocument(new XDeclaration("1.0", "UTF-8", null), root);
    }

    /// <summary>
    /// Referencia de una nota al comprobante que modifica (motivo y documento). Vacío si no es una nota.
    /// </summary>
    /// <param name="c">Comprobante que se genera.</param>
    /// <returns>Los elementos de la referencia.</returns>
    private static XElement[] NoteReference(Document c)
    {
        if (!DocumentType.IsNote(c.DocumentType))
        {
            return [];
        }

        if (c.ModifiedDocumentType is null || c.ModifiedDocumentSeries is null || c.ModifiedDocumentNumber is null
            || c.ReasonCode is null || c.DescriptionReason is null)
        {
            throw new ArgumentException(AppResponseMessages.TechnicalErrors.Message118, nameof(c));
        }

        var document = $"{c.ModifiedDocumentSeries}-{c.ModifiedDocumentNumber.Value.ToString(CultureInfo.InvariantCulture)}";

        return
        [
            new XElement(Cac + "DiscrepancyResponse",
                new XElement(Cbc + "ReferenceID", document),
                new XElement(Cbc + "ResponseCode", c.ReasonCode),
                new XElement(Cbc + "Description", new XCData(c.DescriptionReason))),
            new XElement(Cac + "BillingReference",
                new XElement(Cac + "InvoiceDocumentReference",
                    new XElement(Cbc + "ID", document),
                    new XElement(Cbc + "DocumentTypeCode", c.ModifiedDocumentType)))
        ];
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="c">Valor de entrada 'c'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static decimal SalePrice(Document c)
    {
        // Con anticipos, el precio de venta lleva el IGV de la base completa (ERR-3279); sin ellos, es el valor de venta
        // más los impuestos.
        return c.PrepaymentsTotal > 0 && c.SalePriceTotal > 0 ? c.SalePriceTotal : SaleValueTotal(c) + c.TaxesTotal;
    }

    private static IEnumerable<XElement> PrepaymentReferences(Document c, Company company)
    {
        foreach (var prepayment in c.Prepayments.OrderBy(a => a.Order))
        {
#pragma warning disable S1192
            yield return new XElement(Cac + "AdditionalDocumentReference",
                new XElement(Cbc + "ID", prepayment.SeriesNumber),
                new XElement(Cbc + "DocumentTypeCode",
                    new XAttribute("listAgencyName", "PE:SUNAT"),
                    new XAttribute("listName", "Documento Relacionado"),
                    new XAttribute("listURI", "urn:pe:gob:sunat:cpe:see:gem:catalogs:catalogo12"),
                    prepayment.DocumentType),
                new XElement(Cbc + "DocumentStatusCode",
                    new XAttribute("listName", "Anticipo"),
                    new XAttribute("listAgencyName", "PE:SUNAT"),
                    prepayment.Order.ToString(CultureInfo.InvariantCulture)),
                new XElement(Cac + "IssuerParty",
                    new XElement(Cac + "PartyIdentification",
                        new XElement(Cbc + "ID", new XAttribute("schemeID", IdentityDocumentType.Ruc), company.Ruc))));
#pragma warning restore S1192
        }
    }

    private static XElement DetractionPaymentMethod(Document c)
    {
        if (string.IsNullOrWhiteSpace(c.DetractionCode))
        {
            return null;
        }

        return new XElement(Cac + "PaymentMeans",
            new XElement(Cbc + "ID", "Detraccion"),
            new XElement(Cbc + "PaymentMeansCode",
                new XAttribute("listAgencyName", "PE:SUNAT"),
                new XAttribute("listName", "Medio de pago"),
                new XAttribute("listURI", "urn:pe:gob:sunat:cpe:see:gem:catalogs:catalogo59"),
                c.DetractionPaymentMethod ?? "001"),
            new XElement(Cac + "PayeeFinancialAccount", new XElement(Cbc + "ID", c.AccountDetraction)));
    }

    private static IEnumerable<XElement> PerceptionDetractionTerms(Document c)
    {
        if (!string.IsNullOrWhiteSpace(c.DetractionCode) && c.DetractionAmount is { } detraction)
        {
#pragma warning disable S1192
            yield return new XElement(Cac + "PaymentTerms",
                new XElement(Cbc + "ID", "Detraccion"),
                new XElement(Cbc + "PaymentMeansID",
                    new XAttribute("schemeName", "Codigo de detraccion"),
                    new XAttribute("schemeAgencyName", "PE:SUNAT"),
                    new XAttribute("schemeURI", "urn:pe:gob:sunat:cpe:see:gem:catalogs:catalogo54"),
                    c.DetractionCode),
                new XElement(Cbc + "PaymentPercent", (c.DetractionPercentage ?? 0m).ToString("0.00###", CultureInfo.InvariantCulture)),
                Amount("Amount", detraction, Currency.Soles));
#pragma warning restore S1192
        }

        if (!string.IsNullOrWhiteSpace(c.PerceptionCode) && c.TotalPerception is { } perceptionTotal)
        {
            yield return new XElement(Cac + "PaymentTerms",
                new XElement(Cbc + "ID", "Percepcion"),
                Amount("Amount", perceptionTotal, Currency.Soles));
        }
    }

    private static IEnumerable<XElement> PrepaidPayments(Document c)
    {
        foreach (var prepayment in c.Prepayments.OrderBy(a => a.Order))
        {
            yield return new XElement(Cac + "PrepaidPayment",
                new XElement(Cbc + "ID", new XAttribute("schemeName", "Anticipo"), new XAttribute("schemeAgencyName", "PE:SUNAT"), prepayment.Order.ToString(CultureInfo.InvariantCulture)),
                Amount("PaidAmount", prepayment.Total, c.Currency),
                new XElement(Cbc + "PaidDate", prepayment.PaymentDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)));
        }
    }

    private static IEnumerable<XElement> PrepaymentDiscounts(Document c)
    {
        foreach (var prepayment in c.Prepayments.OrderBy(a => a.Order))
        {
            foreach (var (code, amount) in new[]
            {
                (DiscountCharge.TaxablePrepayment, prepayment.Taxable),
                (DiscountCharge.ExemptPrepayment, prepayment.Exempt),
                (DiscountCharge.NontaxablePrepayment, prepayment.Nontaxable)
            })
            {
                if (amount > 0)
                {
#pragma warning disable S1192
                    yield return new XElement(Cac + "AllowanceCharge",
                        new XElement(Cbc + "ChargeIndicator", "false"),
                        ChargeCode(code),
                        Amount("Amount", amount, c.Currency));
#pragma warning restore S1192
                }
            }
        }
    }

    private static XElement PerceptionCharge(Document c)
    {
        if (string.IsNullOrWhiteSpace(c.PerceptionCode) || c.PerceptionAmount is not { } amount || c.PerceptionBase is not { } baseSoles)
        {
            return null;
        }

        return new XElement(Cac + "AllowanceCharge",
            new XElement(Cbc + "ChargeIndicator", "true"),
            ChargeCode(c.PerceptionCode),
            new XElement(Cbc + "MultiplierFactorNumeric", ((c.PerceptionPercentage ?? 0m) / 100m).ToString("0.00000", CultureInfo.InvariantCulture)),
            Amount("Amount", amount, Currency.Soles),
            Amount("BaseAmount", baseSoles, Currency.Soles));
    }

    private static XElement WithholdingDiscount(Document c)
    {
        if (c.WithholdingAmount is not { } amount || c.WithholdingBase is not { } withholdingBase)
        {
            return null;
        }

        return new XElement(Cac + "AllowanceCharge",
            new XElement(Cbc + "ChargeIndicator", "false"),
            ChargeCode(DiscountCharge.IgvWithholding),
            new XElement(Cbc + "MultiplierFactorNumeric", ((c.WithholdingPercentage ?? 0m) / 100m).ToString("0.00000", CultureInfo.InvariantCulture)),
            Amount("Amount", amount, c.Currency),
            Amount("BaseAmount", withholdingBase, c.Currency));
    }

    private static XElement ChargeCode(string code)
    {
        return new XElement(Cbc + "AllowanceChargeReasonCode",
            new XAttribute("listAgencyName", "PE:SUNAT"),
            new XAttribute("listName", "Cargo/descuento"),
            new XAttribute("listURI", "urn:pe:gob:sunat:cpe:see:gem:catalogs:catalogo53"),
            code);
    }

    private static decimal SaleValueTotal(Document c)
    {
        return c.TaxableTotal + c.ExemptTotal + c.NontaxableTotal + c.ExportTotal;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="c">Valor de entrada 'c'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static IEnumerable<XElement> Legends(Document c)
    {
        yield return Note(Legend.AmountInWords, c.AmountInWords);

        if (c.FreeTotal > 0 && c.Total == 0 && c.PrepaymentsTotal == 0)
        {
            yield return Note(Legend.FreeTransfer, "TRANSFERENCIA GRATUITA DE UN BIEN Y/O SERVICIO PRESTADO GRATUITAMENTE");
        }

        if (c.DocumentType != DocumentType.Invoice)
        {
            yield break;
        }

        if (!string.IsNullOrWhiteSpace(c.DetractionCode))
        {
            yield return Note(Legend.DetractionSubjectOperation, "Operación sujeta a detracción");
        }

        if (!string.IsNullOrWhiteSpace(c.PerceptionCode))
        {
            yield return Note(Legend.PerceptionDocument, "COMPROBANTE DE PERCEPCIÓN");
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="code">Valor de entrada 'code'.</param>
    /// <param name="text">Texto que se utilizará en la operación.</param>
    /// <returns>El resultado de la operación.</returns>
    private static XElement Note(string code, string text)
    {
        return new(Cbc + "Note", new XAttribute("languageLocaleID", code), new XCData(text));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="e">Valor de entrada 'e'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static XElement Signature(Company e)
    {
        return new(Cac + "Signature",
            new XElement(Cbc + "ID", e.Ruc),
            new XElement(Cac + "SignatoryParty",
                new XElement(Cac + "PartyIdentification", new XElement(Cbc + "ID", e.Ruc)),
                new XElement(Cac + "PartyName", new XElement(Cbc + "Name", new XCData(e.LegalName)))),
            new XElement(Cac + "DigitalSignatureAttachment",
                new XElement(Cac + "ExternalReference", new XElement(Cbc + "URI", $"#{IdSignature}"))));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="e">Valor de entrada 'e'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static XElement Issuer(Company e)
    {
        return new(Cac + "AccountingSupplierParty",
            new XElement(Cac + "Party",
                new XElement(Cac + "PartyIdentification",
                    new XElement(Cbc + "ID", new XAttribute("schemeID", IdentityDocumentType.Ruc), e.Ruc)),
                string.IsNullOrWhiteSpace(e.TradeName)
                    ? null
                    : new XElement(Cac + "PartyName", new XElement(Cbc + "Name", new XCData(e.TradeName))),
                new XElement(Cac + "PartyLegalEntity",
                    new XElement(Cbc + "RegistrationName", new XCData(e.LegalName)),
                    new XElement(Cac + "RegistrationAddress",
                        new XElement(Cbc + "ID", e.Ubigeo),
                        new XElement(Cbc + "AddressTypeCode", e.EstablishmentCode),
                        string.IsNullOrWhiteSpace(e.Neighborhood) ? null : new XElement(Cbc + "CitySubdivisionName", e.Neighborhood),
                        new XElement(Cbc + "CityName", e.Province),
                        new XElement(Cbc + "CountrySubentity", e.Department),
                        new XElement(Cbc + "District", e.District),
                        new XElement(Cac + "AddressLine", new XElement(Cbc + "Line", new XCData(e.Address))),
                        new XElement(Cac + "Country", new XElement(Cbc + "IdentificationCode", "PE"))))));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="c">Valor de entrada 'c'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static XElement Customer(Document c)
    {
        // En una exportación el cliente está en el exterior: no se informa Perú como país.
        var country = OperationType.IsExport(c.OperationType)
            ? null
            : new XElement(Cac + "Country", new XElement(Cbc + "IdentificationCode", "PE"));

        return new(Cac + "AccountingCustomerParty",
            new XElement(Cac + "Party",
                new XElement(Cac + "PartyIdentification",
                    new XElement(Cbc + "ID", new XAttribute("schemeID", c.CustomerDocumentType), c.CustomerDocumentNumber)),
                new XElement(Cac + "PartyLegalEntity",
                    new XElement(Cbc + "RegistrationName", new XCData(c.CustomerName)),
                    string.IsNullOrWhiteSpace(c.CustomerAddress)
                        ? null
                        : new XElement(Cac + "RegistrationAddress",
                            new XElement(Cac + "AddressLine", new XElement(Cbc + "Line", new XCData(c.CustomerAddress))),
                            country))));
    }

    /// <summary>
    /// Forma de pago: solo en factura. Contado, o crédito con el monto pendiente y sus cuotas.
    /// </summary>
    /// <param name="c">Valor de entrada 'c'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static IEnumerable<XElement> PaymentForm(Document c)
    {
        if (c.DocumentType != DocumentType.Invoice)
        {
            yield break;
        }

        if (c.PaymentTerms == PaymentTerms.Cash)
        {
            yield return PaymentTerm("Contado", null, null, c.Currency);
            yield break;
        }

        var installments = c.Installments.OrderBy(q => q.Number).ToList();
        yield return PaymentTerm("Credito", installments.Sum(q => q.Amount), null, c.Currency);

        foreach (var installment in installments)
        {
            yield return PaymentTerm($"Cuota{installment.Number.ToString("000", CultureInfo.InvariantCulture)}", installment.Amount, installment.DueDate, c.Currency);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="method">Valor de entrada 'method'.</param>
    /// <param name="amount">Valor de entrada 'amount'.</param>
    /// <param name="expiration">Valor de entrada 'expiration'.</param>
    /// <param name="currency">Valor de entrada 'currency'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static XElement PaymentTerm(string method, decimal? amount, DateOnly? expiration, string currency)
    {
        return new(Cac + "PaymentTerms",
            new XElement(Cbc + "ID", "FormaPago"),
            new XElement(Cbc + "PaymentMeansID", method),
            amount is null ? null : Amount("Amount", amount.Value, currency),
            expiration is null ? null : new XElement(Cbc + "PaymentDueDate", expiration.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="c">Valor de entrada 'c'.</param>
    /// <param name="items">Valor de entrada 'items'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static XElement GlobalDiscount(Document c, IReadOnlyList<DocumentLine> items)
    {
        if (c.GlobalDiscount <= 0)
        {
            return null;
        }

        var discountBase = items.Where(i => IgvAffectationType.IsOnerous(i.IgvAffectationType)).Sum(i => i.SaleValue);

        return Discount(DiscountCharge.GlobalDiscountAffectsBase, c.GlobalDiscount, discountBase, c.Currency);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="code">Valor de entrada 'code'.</param>
    /// <param name="amount">Valor de entrada 'amount'.</param>
    /// <param name="discountBase">Valor de entrada 'discountBase'.</param>
    /// <param name="currency">Valor de entrada 'currency'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static XElement Discount(string code, decimal amount, decimal discountBase, string currency)
    {
        return new(Cac + "AllowanceCharge",
            new XElement(Cbc + "ChargeIndicator", "false"),
            new XElement(Cbc + "AllowanceChargeReasonCode", code),
            new XElement(Cbc + "MultiplierFactorNumeric", Math.Round(amount / discountBase, 5, MidpointRounding.AwayFromZero).ToString("0.00000", CultureInfo.InvariantCulture)),
            Amount("Amount", amount, currency),
            Amount("BaseAmount", discountBase, currency));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="c">Valor de entrada 'c'.</param>
    /// <param name="items">Valor de entrada 'items'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static XElement TaxesTotal(Document c, IReadOnlyList<DocumentLine> items)
    {
        var currency = c.Currency;
        var total = new XElement(Cac + "TaxTotal", Amount(TaxAmount, c.TaxesTotal, currency));

        // Los anticipos descontados reducen la base de cada tributo (ERR-3277, ERR-3275 y ERR-3274).
        if (c.TaxableTotal > 0)
        {
            total.Add(Subtotal(Tax.Igv, c.TaxableTotal - c.TaxablePrepayments, c.TotalIgv, currency));
        }

        if (c.ExportTotal > 0)
        {
            total.Add(Subtotal(Tax.Export, c.ExportTotal, 0m, currency));
        }

        if (c.NontaxableTotal > 0)
        {
            total.Add(Subtotal(Tax.Nontaxable, c.NontaxableTotal - c.NontaxablePrepayments, 0m, currency));
        }

        if (c.ExemptTotal > 0)
        {
            total.Add(Subtotal(Tax.Exempt, c.ExemptTotal - c.ExemptPrepayments, 0m, currency));
        }

        if (c.FreeTotal > 0)
        {
            var freeIgv = items.Where(i => IgvAffectationType.IsFree(i.IgvAffectationType)).Sum(i => i.Igv);
            total.Add(Subtotal(Tax.Free, c.FreeTotal, freeIgv, currency));
        }

        if (c.TotalIcbper > 0)
        {
            total.Add(new XElement(Cac + TaxSubtotal,
                Amount(TaxAmount, c.TotalIcbper, currency),
                new XElement(Cac + TaxCategory, Schema(Tax.Icbper))));
        }

        return total;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="tax">Valor de entrada 'tax'.</param>
    /// <param name="taxableBase">Valor de entrada 'taxableBase'.</param>
    /// <param name="amount">Valor de entrada 'amount'.</param>
    /// <param name="currency">Valor de entrada 'currency'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static XElement Subtotal(string tax, decimal taxableBase, decimal amount, string currency)
    {
        return new(Cac + TaxSubtotal,
            Amount("TaxableAmount", taxableBase, currency),
            Amount(TaxAmount, amount, currency),
            new XElement(Cac + TaxCategory, Schema(tax)));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="tax">Valor de entrada 'tax'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static XElement Schema(string tax)
    {
        return new(Cac + "TaxScheme",
            new XElement(Cbc + "ID", tax),
            new XElement(Cbc + "Name", Tax.Name(tax)),
            new XElement(Cbc + "TaxTypeCode", Tax.InternationalCode(tax)));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="item">Valor de entrada 'item'.</param>
    /// <param name="currency">Valor de entrada 'currency'.</param>
    /// <param name="lineName">Valor de entrada 'lineName'.</param>
    /// <param name="quantityName">Valor de entrada 'quantityName'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static XElement Line(DocumentLine item, string currency, string lineName, string quantityName)
    {
        var isFree = IgvAffectationType.IsFree(item.IgvAffectationType);
        var tax = IgvAffectationType.OnerousTax(item.IgvAffectationType);

        // En las gratuitas el IGV se informa en su subtotal, pero no suma al total de tributos de la línea.
        var lineTaxes = (isFree ? 0m : item.Igv) + item.Icbper;

        var taxesTotal = new XElement(Cac + "TaxTotal",
            Amount(TaxAmount, lineTaxes, currency),
            new XElement(Cac + TaxSubtotal,
                Amount("TaxableAmount", item.SaleValue, currency),
                Amount(TaxAmount, item.Igv, currency),
                new XElement(Cac + TaxCategory,
                    new XElement(Cbc + "Percent", item.IgvPercentage.ToString("0.00", CultureInfo.InvariantCulture)),
                    new XElement(Cbc + "TaxExemptionReasonCode", item.IgvAffectationType),
                    Schema(tax))));

        if (item.Icbper > 0)
        {
            taxesTotal.Add(new XElement(Cac + TaxSubtotal,
                Amount(TaxAmount, item.Icbper, currency),
                new XElement(Cbc + "BaseUnitMeasure", new XAttribute("unitCode", item.UnitOfMeasure), Quantity(item.Quantity)),
                new XElement(Cac + TaxCategory,
                    Amount("PerUnitAmount", Math.Round(item.Icbper / item.Quantity, 2, MidpointRounding.AwayFromZero), currency),
                    Schema(Tax.Icbper))));
        }

        return new XElement(Cac + lineName,
            new XElement(Cbc + "ID", item.Order.ToString(CultureInfo.InvariantCulture)),
            new XElement(Cbc + quantityName, new XAttribute("unitCode", item.UnitOfMeasure), Quantity(item.Quantity)),
            Amount("LineExtensionAmount", item.SaleValue, currency),
            new XElement(Cac + "PricingReference",
                new XElement(Cac + "AlternativeConditionPrice",
                    Unit("PriceAmount", item.UnitPrice, currency),
                    new XElement(Cbc + "PriceTypeCode", isFree ? PriceType.FreeReferentialValue : PriceType.PriceWithIgv))),
            item.Discount > 0
                ? Discount(DiscountCharge.ItemDiscountAffectsBase, item.Discount, item.SaleValue + item.Discount, currency)
                : null,
            taxesTotal,
            new XElement(Cac + "Item",
                new XElement(Cbc + "Description", new XCData(item.Description)),
                string.IsNullOrWhiteSpace(item.Code)
                    ? null
                    : new XElement(Cac + "SellersItemIdentification", new XElement(Cbc + "ID", item.Code)),
                // Opcional; si se envía debe ser válido (ERR-3496 desde el 01/01/2027). Se valida antes de generar el XML.
                string.IsNullOrWhiteSpace(item.SunatProductCode)
                    ? null
                    : new XElement(Cac + "CommodityClassification", new XElement(Cbc + "ItemClassificationCode", item.SunatProductCode))),
            new XElement(Cac + "Price", Unit("PriceAmount", item.UnitValue, currency)));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="name">Valor de entrada 'name'.</param>
    /// <param name="amount">Valor de entrada 'amount'.</param>
    /// <param name="currency">Valor de entrada 'currency'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static XElement Amount(string name, decimal amount, string currency)
    {
        return new(Cbc + name, new XAttribute("currencyID", currency), amount.ToString("0.00", CultureInfo.InvariantCulture));
    }

    /// <summary>
    /// Valores y precios unitarios: hasta 10 decimales, mínimo 2.
    /// </summary>
    /// <param name="name">Valor de entrada 'name'.</param>
    /// <param name="amount">Valor de entrada 'amount'.</param>
    /// <param name="currency">Valor de entrada 'currency'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static XElement Unit(string name, decimal amount, string currency)
    {
        return new(Cbc + name, new XAttribute("currencyID", currency), amount.ToString("0.00########", CultureInfo.InvariantCulture));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="quantity">Valor de entrada 'quantity'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static string Quantity(decimal quantity)
    {
        return quantity.ToString("0.##########", CultureInfo.InvariantCulture);
    }
}