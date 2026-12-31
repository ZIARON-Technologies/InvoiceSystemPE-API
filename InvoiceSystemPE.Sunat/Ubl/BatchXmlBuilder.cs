using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Entities;
using System.Globalization;
using System.Xml.Linq;

namespace InvoiceSystemPE.Sunat.Ubl;

/// <summary>
/// Genera los XML UBL de resumen diario (RC) y comunicación de baja (RA), antes de su firma.
/// </summary>
public static class BatchXmlBuilder
{
    /// <summary>
    /// Id de la firma XMLDSig de los lotes SUNAT.
    /// </summary>
    public const string IdSignature = "SignatureSP";

    /// <summary>
    /// Almacena el estado asociado a Summary.
    /// </summary>
    private static readonly XNamespace Summary = "urn:sunat:names:specification:ubl:peru:schema:xsd:SummaryDocuments-1";

    /// <summary>
    /// Almacena el estado asociado a Voided.
    /// </summary>
    private static readonly XNamespace Voided = "urn:sunat:names:specification:ubl:peru:schema:xsd:VoidedDocuments-1";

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

    /// <summary>Componentes propios de SUNAT: las líneas del resumen y de la baja van en este espacio de nombres.</summary>
    private static readonly XNamespace Sac = "urn:sunat:names:specification:ubl:peru:schema:xsd:SunatAggregateComponents-1";

    /// <summary>
    /// Nombre de archivo RA o RC sin extensión.
    /// </summary>
    /// <param name="company">Valor de entrada 'company'.</param>
    /// <param name="identifier">Valor de entrada 'identifier'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static string FileName(Company company, string identifier)
    {
        return $"{company.Ruc}-{identifier}";
    }

    /// <summary>Resumen diario RC para boletas anuladas; se firma con <see cref="Signing.XmlSigner"/>.</summary>
    /// <param name="summary">Valor de entrada 'summary'.</param>
    /// <param name="company">Valor de entrada 'company'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static XDocument Generate(DailySummary summary, Company company)
    {
        ArgumentNullException.ThrowIfNull(summary);
        ArgumentNullException.ThrowIfNull(company);
        if (summary.Details.Count == 0)
        {
            throw new ArgumentException(AppResponseMessages.TechnicalErrors.Message120, nameof(summary));
        }

        return new XDocument(new XDeclaration("1.0", "UTF-8", null), new XElement(Summary + "SummaryDocuments",
            Spaces(), Extension(), new XElement(Cbc + "UBLVersionID", "2.0"), new XElement(Cbc + "CustomizationID", "1.1"),
            new XElement(Cbc + "ID", summary.Identifier), Date("ReferenceDate", summary.ReferenceDate), Date("IssueDate", summary.GenerationDate),
            Signature(company), Issuer(company), summary.Details.OrderBy(x => x.Id).Select((x, index) => LineSummary(x, index + 1))));
    }

    /// <summary>
    /// Comunicación de baja RA para facturas o notas anuladas.
    /// </summary>
    /// <param name="voiding">Valor de entrada 'voiding'.</param>
    /// <param name="company">Valor de entrada 'company'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static XDocument Generate(VoidingCommunication voiding, Company company)
    {
        ArgumentNullException.ThrowIfNull(voiding);
        ArgumentNullException.ThrowIfNull(company);
        if (voiding.Details.Count == 0)
        {
            throw new ArgumentException(AppResponseMessages.TechnicalErrors.Message121, nameof(voiding));
        }

        return new XDocument(new XDeclaration("1.0", "UTF-8", null), new XElement(Voided + "VoidedDocuments",
            Spaces(), Extension(), new XElement(Cbc + "UBLVersionID", "2.0"), new XElement(Cbc + "CustomizationID", "1.0"),
            new XElement(Cbc + "ID", voiding.Identifier), Date("ReferenceDate", voiding.ReferenceDate), Date("IssueDate", voiding.GenerationDate),
            Signature(company), Issuer(company), voiding.Details.OrderBy(x => x.Id).Select((x, index) => VoidingLine(x, index + 1))));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    private static object[] Spaces()
    {
        return [new XAttribute(XNamespace.Xmlns + "cac", Cac), new XAttribute(XNamespace.Xmlns + "cbc", Cbc), new XAttribute(XNamespace.Xmlns + "ds", Ds), new XAttribute(XNamespace.Xmlns + "ext", Ext), new XAttribute(XNamespace.Xmlns + "sac", Sac)];
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    private static XElement Extension()
    {
        return new(Ext + "UBLExtensions", new XElement(Ext + "UBLExtension", new XElement(Ext + "ExtensionContent")));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="name">Valor de entrada 'name'.</param>
    /// <param name="date">Valor de entrada 'date'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static XElement Date(string name, DateOnly date)
    {
        return new(Cbc + name, date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="company">Valor de entrada 'company'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static XElement Signature(Company company)
    {
        return new(Cac + "Signature", new XElement(Cbc + "ID", IdSignature), new XElement(Cac + "SignatoryParty", new XElement(Cac + "PartyIdentification", new XElement(Cbc + "ID", company.Ruc)), new XElement(Cac + "PartyName", new XElement(Cbc + "Name", company.LegalName))), new XElement(Cac + "DigitalSignatureAttachment", new XElement(Cac + "ExternalReference", new XElement(Cbc + "URI", $"#{IdSignature}"))));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="company">Valor de entrada 'company'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static XElement Issuer(Company company)
    {
        return new(Cac + "AccountingSupplierParty", new XElement(Cbc + "CustomerAssignedAccountID", company.Ruc), new XElement(Cbc + "AdditionalAccountID", "6"), new XElement(Cac + "Party", new XElement(Cac + "PartyLegalEntity", new XElement(Cbc + "RegistrationName", company.LegalName))));
    }

    /// <summary>
    /// Línea de la comunicación de baja (sac:VoidedDocumentsLine): tipo, serie, número y motivo del comprobante que se anula.
    /// </summary>
    /// <param name="detail">Valor de entrada 'detail'.</param>
    /// <param name="number">Valor de entrada 'number'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static XElement VoidingLine(VoidingCommunicationLine detail, int number)
    {
        var c = detail.Document;
        return new(Sac + "VoidedDocumentsLine",
            new XElement(Cbc + "LineID", number),
            new XElement(Cbc + "DocumentTypeCode", c.DocumentType),
            new XElement(Sac + "DocumentSerialID", c.Series),
            new XElement(Sac + "DocumentNumberID", c.Number.ToString(CultureInfo.InvariantCulture)),
            new XElement(Sac + "VoidReasonDescription", detail.Reason));
    }

    /// <summary>
    /// Línea del resumen diario (sac:SummaryDocumentsLine), en el orden del esquema de SUNAT: documento, cliente,
    /// documento que modifica (notas), estado (1 adicionar, 3 anular), total, importes por tipo de operación e impuestos.
    /// </summary>
    /// <param name="detail">Comprobante del resumen.</param>
    /// <param name="number">Número de línea.</param>
    /// <returns>La línea.</returns>
    private static XElement LineSummary(DailySummaryLine detail, int number)
    {
        var c = detail.Document;
        var line = new XElement(Sac + "SummaryDocumentsLine",
            new XElement(Cbc + "LineID", number),
            new XElement(Cbc + "DocumentTypeCode", c.DocumentType),
            new XElement(Cbc + "ID", $"{c.Series}-{c.Number.ToString(CultureInfo.InvariantCulture)}"));

        // Sin cliente identificado (tipo 0 o número "-") la línea no lleva cliente.
        if (!string.IsNullOrWhiteSpace(c.CustomerDocumentNumber) && c.CustomerDocumentNumber != "-"
            && !string.IsNullOrWhiteSpace(c.CustomerDocumentType) && c.CustomerDocumentType != "0")
        {
            line.Add(new XElement(Cac + "AccountingCustomerParty",
                new XElement(Cbc + "CustomerAssignedAccountID", c.CustomerDocumentNumber),
                new XElement(Cbc + "AdditionalAccountID", c.CustomerDocumentType)));
        }

        if (!string.IsNullOrWhiteSpace(c.ModifiedDocumentSeries) && c.ModifiedDocumentNumber is { } modifiedNumber)
        {
            line.Add(new XElement(Cac + "BillingReference", new XElement(Cac + "InvoiceDocumentReference",
                new XElement(Cbc + "ID", $"{c.ModifiedDocumentSeries}-{modifiedNumber.ToString(CultureInfo.InvariantCulture)}"),
                new XElement(Cbc + "DocumentTypeCode", c.ModifiedDocumentType))));
        }

        line.Add(
            new XElement(Cac + "Status", new XElement(Cbc + "ConditionCode", ((byte)detail.Condition).ToString(CultureInfo.InvariantCulture))),
            Amount(Sac + "TotalAmount", c.Currency, c.Total));
        line.Add(
            Payment(c.Currency, c.TaxableTotal, "01"),
            Payment(c.Currency, c.ExemptTotal, "02"),
            Payment(c.Currency, c.NontaxableTotal, "03"),
            Payment(c.Currency, c.ExportTotal, "04"),
            Payment(c.Currency, c.FreeTotal, "05"));
        line.Add(Tax(c.Currency, c.TotalIgv, "1000", "IGV", "VAT", c.IgvPercentage));
        if (c.TotalIcbper > 0)
        {
            line.Add(Tax(c.Currency, c.TotalIcbper, "7152", "ICBPER", "OTH", null));
        }

        return line;
    }

    /// <summary>Importe por tipo de operación (sac:BillingPayment); solo si es mayor que cero.</summary>
    /// <param name="currency">Moneda.</param>
    /// <param name="amount">Importe.</param>
    /// <param name="code">01 gravado, 02 exonerado, 03 inafecto, 04 exportación, 05 gratuito.</param>
    /// <returns>El elemento o <c>null</c>.</returns>
    private static XElement Payment(string currency, decimal amount, string code)
    {
        return amount > 0
            ? new XElement(Sac + "BillingPayment", Amount(Cbc + "PaidAmount", currency, amount), new XElement(Cbc + "InstructionID", code))
            : null;
    }

    /// <summary>Total de un tributo de la línea (cac:TaxTotal con su subtotal).</summary>
    /// <param name="currency">Moneda.</param>
    /// <param name="amount">Importe del tributo.</param>
    /// <param name="id">Código del tributo (catálogo 05).</param>
    /// <param name="name">Nombre del tributo.</param>
    /// <param name="type">Código internacional del tributo.</param>
    /// <param name="rate">Tasa del tributo (el IGV la exige: error 2992); <c>null</c> si no aplica.</param>
    /// <returns>El elemento.</returns>
    private static XElement Tax(string currency, decimal amount, string id, string name, string type, decimal? rate)
    {
        return new XElement(Cac + "TaxTotal",
            Amount(Cbc + "TaxAmount", currency, amount),
            new XElement(Cac + "TaxSubtotal",
                Amount(Cbc + "TaxAmount", currency, amount),
                new XElement(Cac + "TaxCategory",
                    rate is { } percentage ? new XElement(Cbc + "Percent", percentage.ToString("0.00", CultureInfo.InvariantCulture)) : null,
                    new XElement(Cac + "TaxScheme",
                    new XElement(Cbc + "ID", id), new XElement(Cbc + "Name", name), new XElement(Cbc + "TaxTypeCode", type)))));
    }

    /// <summary>Importe con su moneda y dos decimales.</summary>
    /// <param name="name">Elemento.</param>
    /// <param name="currency">Moneda.</param>
    /// <param name="amount">Importe.</param>
    /// <returns>El elemento.</returns>
    private static XElement Amount(XName name, string currency, decimal amount)
    {
        return new XElement(name, new XAttribute("currencyID", currency), amount.ToString("0.00", CultureInfo.InvariantCulture));
    }
}