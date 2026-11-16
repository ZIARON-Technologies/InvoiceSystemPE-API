using System.Globalization;
using System.Xml.Linq;

using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Sunat.Ubl;

/// <summary>Genera los XML UBL de resumen diario (RC) y comunicación de baja (RA), antes de su firma.</summary>
public static class LotesXmlBuilder
{
    /// <summary>Id de la firma XMLDSig de los lotes SUNAT.</summary>
    public const string IdFirma = "SignatureSP";

    private static readonly XNamespace Summary = "urn:sunat:names:specification:ubl:peru:schema:xsd:SummaryDocuments-1";
    private static readonly XNamespace Voided = "urn:sunat:names:specification:ubl:peru:schema:xsd:VoidedDocuments-1";
    private static readonly XNamespace Cac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";
    private static readonly XNamespace Cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";
    private static readonly XNamespace Ext = "urn:oasis:names:specification:ubl:schema:xsd:CommonExtensionComponents-2";
    private static readonly XNamespace Ds = "http://www.w3.org/2000/09/xmldsig#";

    /// <summary>Nombre de archivo RA o RC sin extensión.</summary>
    public static string NombreArchivo(Empresa empresa, string identificador) => $"{empresa.Ruc}-{identificador}";

    /// <summary>Resumen diario RC para boletas anuladas; se firma con <see cref="Signing.FirmadorXml"/>.</summary>
    public static XDocument Generar(ResumenDiario resumen, Empresa empresa)
    {
        ArgumentNullException.ThrowIfNull(resumen);
        ArgumentNullException.ThrowIfNull(empresa);
        if (resumen.Detalles.Count == 0)
        {
            throw new ArgumentException("El resumen diario no contiene comprobantes.", nameof(resumen));
        }

        return new XDocument(new XDeclaration("1.0", "UTF-8", null), new XElement(Summary + "SummaryDocuments",
            Espacios(), Extension(), new XElement(Cbc + "UBLVersionID", "2.0"), new XElement(Cbc + "CustomizationID", "1.1"),
            new XElement(Cbc + "ID", resumen.Identificador), Fecha("ReferenceDate", resumen.FechaReferencia), Fecha("IssueDate", resumen.FechaGeneracion),
            Firma(empresa), Emisor(empresa), resumen.Detalles.OrderBy(x => x.Id).Select((x, indice) => LineaResumen(x, indice + 1))));
    }

    /// <summary>Comunicación de baja RA para facturas o notas anuladas.</summary>
    public static XDocument Generar(ComunicacionBaja baja, Empresa empresa)
    {
        ArgumentNullException.ThrowIfNull(baja);
        ArgumentNullException.ThrowIfNull(empresa);
        if (baja.Detalles.Count == 0)
        {
            throw new ArgumentException("La comunicación de baja no contiene comprobantes.", nameof(baja));
        }

        return new XDocument(new XDeclaration("1.0", "UTF-8", null), new XElement(Voided + "VoidedDocuments",
            Espacios(), Extension(), new XElement(Cbc + "UBLVersionID", "2.0"), new XElement(Cbc + "CustomizationID", "1.0"),
            new XElement(Cbc + "ID", baja.Identificador), Fecha("ReferenceDate", baja.FechaReferencia), Fecha("IssueDate", baja.FechaGeneracion),
            Firma(empresa), Emisor(empresa), baja.Detalles.OrderBy(x => x.Id).Select((x, indice) => LineaBaja(x, indice + 1))));
    }

    private static object[] Espacios() => [new XAttribute(XNamespace.Xmlns + "cac", Cac), new XAttribute(XNamespace.Xmlns + "cbc", Cbc), new XAttribute(XNamespace.Xmlns + "ds", Ds), new XAttribute(XNamespace.Xmlns + "ext", Ext)];
    private static XElement Extension() => new(Ext + "UBLExtensions", new XElement(Ext + "UBLExtension", new XElement(Ext + "ExtensionContent")));
    private static XElement Fecha(string nombre, DateOnly fecha) => new(Cbc + nombre, fecha.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
    private static XElement Firma(Empresa empresa) => new(Cac + "Signature", new XElement(Cbc + "ID", IdFirma), new XElement(Cac + "SignatoryParty", new XElement(Cac + "PartyIdentification", new XElement(Cbc + "ID", empresa.Ruc)), new XElement(Cac + "PartyName", new XElement(Cbc + "Name", empresa.RazonSocial))), new XElement(Cac + "DigitalSignatureAttachment", new XElement(Cac + "ExternalReference", new XElement(Cbc + "URI", $"#{IdFirma}"))));
    private static XElement Emisor(Empresa empresa) => new(Cac + "AccountingSupplierParty", new XElement(Cbc + "CustomerAssignedAccountID", empresa.Ruc), new XElement(Cbc + "AdditionalAccountID", "6"), new XElement(Cac + "Party", new XElement(Cac + "PartyLegalEntity", new XElement(Cbc + "RegistrationName", empresa.RazonSocial))));
    private static XElement LineaBaja(ComunicacionBajaDetalle detalle, int numero) => new(Voided + "VoidedDocumentsLine", new XElement(Cbc + "LineID", numero), new XElement(Cbc + "DocumentTypeCode", detalle.Comprobante.TipoDocumento.ToString()), new XElement(Cbc + "DocumentSerialID", detalle.Comprobante.Serie), new XElement(Cbc + "DocumentNumberID", detalle.Comprobante.Numero.ToString(CultureInfo.InvariantCulture)), new XElement(Cbc + "VoidReasonDescription", detalle.Motivo));
    private static XElement LineaResumen(ResumenDiarioDetalle detalle, int numero) => new(Summary + "SummaryDocumentsLine", new XElement(Cbc + "LineID", numero), new XElement(Cbc + "DocumentTypeCode", detalle.Comprobante.TipoDocumento.ToString()), new XElement(Cbc + "ID", $"{detalle.Comprobante.Serie}-{detalle.Comprobante.Numero.ToString(CultureInfo.InvariantCulture)}"), new XElement(Summary + "Status", detalle.Condicion == Common.Enums.CondicionResumen.Anular ? "3" : "1"), new XElement(Summary + "TotalAmount", new XAttribute("currencyID", detalle.Comprobante.Moneda), detalle.Comprobante.Total.ToString("0.00", CultureInfo.InvariantCulture)));
}