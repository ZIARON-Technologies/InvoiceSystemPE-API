using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Entities;
using System.Globalization;
using System.Xml.Linq;

namespace InvoiceSystemPE.Sunat.Ubl;

/// <summary>
/// Genera los XML UBL de resumen diario (RC) y comunicación de baja (RA), antes de su firma.
/// </summary>
public static class LotesXmlBuilder
{
    /// <summary>
    /// Id de la firma XMLDSig de los lotes SUNAT.
    /// </summary>
    public const string IdFirma = "SignatureSP";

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
    /// <param name="empresa">Valor de entrada 'empresa'.</param>
    /// <param name="identificador">Valor de entrada 'identificador'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static string NombreArchivo(Empresa empresa, string identificador)
    {
        return $"{empresa.Ruc}-{identificador}";
    }

    /// <summary>Resumen diario RC para boletas anuladas; se firma con <see cref="Signing.FirmadorXml"/>.</summary>
    /// <param name="resumen">Valor de entrada 'resumen'.</param>
    /// <param name="empresa">Valor de entrada 'empresa'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static XDocument Generar(ResumenDiario resumen, Empresa empresa)
    {
        ArgumentNullException.ThrowIfNull(resumen);
        ArgumentNullException.ThrowIfNull(empresa);
        if (resumen.Detalles.Count == 0)
        {
            throw new ArgumentException(AppResponseMessages.TechnicalErrors.Message120, nameof(resumen));
        }

        return new XDocument(new XDeclaration("1.0", "UTF-8", null), new XElement(Summary + "SummaryDocuments",
            Espacios(), Extension(), new XElement(Cbc + "UBLVersionID", "2.0"), new XElement(Cbc + "CustomizationID", "1.1"),
            new XElement(Cbc + "ID", resumen.Identificador), Fecha("ReferenceDate", resumen.FechaReferencia), Fecha("IssueDate", resumen.FechaGeneracion),
            Firma(empresa), Emisor(empresa), resumen.Detalles.OrderBy(x => x.Id).Select((x, indice) => LineaResumen(x, indice + 1))));
    }

    /// <summary>
    /// Comunicación de baja RA para facturas o notas anuladas.
    /// </summary>
    /// <param name="baja">Valor de entrada 'baja'.</param>
    /// <param name="empresa">Valor de entrada 'empresa'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static XDocument Generar(ComunicacionBaja baja, Empresa empresa)
    {
        ArgumentNullException.ThrowIfNull(baja);
        ArgumentNullException.ThrowIfNull(empresa);
        if (baja.Detalles.Count == 0)
        {
            throw new ArgumentException(AppResponseMessages.TechnicalErrors.Message121, nameof(baja));
        }

        return new XDocument(new XDeclaration("1.0", "UTF-8", null), new XElement(Voided + "VoidedDocuments",
            Espacios(), Extension(), new XElement(Cbc + "UBLVersionID", "2.0"), new XElement(Cbc + "CustomizationID", "1.0"),
            new XElement(Cbc + "ID", baja.Identificador), Fecha("ReferenceDate", baja.FechaReferencia), Fecha("IssueDate", baja.FechaGeneracion),
            Firma(empresa), Emisor(empresa), baja.Detalles.OrderBy(x => x.Id).Select((x, indice) => LineaBaja(x, indice + 1))));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    private static object[] Espacios()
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
    /// <param name="nombre">Valor de entrada 'nombre'.</param>
    /// <param name="fecha">Valor de entrada 'fecha'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static XElement Fecha(string nombre, DateOnly fecha)
    {
        return new(Cbc + nombre, fecha.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="empresa">Valor de entrada 'empresa'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static XElement Firma(Empresa empresa)
    {
        return new(Cac + "Signature", new XElement(Cbc + "ID", IdFirma), new XElement(Cac + "SignatoryParty", new XElement(Cac + "PartyIdentification", new XElement(Cbc + "ID", empresa.Ruc)), new XElement(Cac + "PartyName", new XElement(Cbc + "Name", empresa.RazonSocial))), new XElement(Cac + "DigitalSignatureAttachment", new XElement(Cac + "ExternalReference", new XElement(Cbc + "URI", $"#{IdFirma}"))));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="empresa">Valor de entrada 'empresa'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static XElement Emisor(Empresa empresa)
    {
        return new(Cac + "AccountingSupplierParty", new XElement(Cbc + "CustomerAssignedAccountID", empresa.Ruc), new XElement(Cbc + "AdditionalAccountID", "6"), new XElement(Cac + "Party", new XElement(Cac + "PartyLegalEntity", new XElement(Cbc + "RegistrationName", empresa.RazonSocial))));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="detalle">Valor de entrada 'detalle'.</param>
    /// <param name="numero">Valor de entrada 'numero'.</param>
    /// <returns>El resultado de la operación.</returns>
    /// <summary>
    /// Línea de la comunicación de baja (sac:VoidedDocumentsLine): tipo, serie, número y motivo del comprobante que se anula.
    /// </summary>
    /// <param name="detalle">Comprobante de la baja.</param>
    /// <param name="numero">Número de línea.</param>
    /// <returns>La línea.</returns>
    private static XElement LineaBaja(ComunicacionBajaDetalle detalle, int numero)
    {
        var c = detalle.Comprobante;
        return new(Sac + "VoidedDocumentsLine",
            new XElement(Cbc + "LineID", numero),
            new XElement(Cbc + "DocumentTypeCode", c.TipoDocumento),
            new XElement(Sac + "DocumentSerialID", c.Serie),
            new XElement(Sac + "DocumentNumberID", c.Numero.ToString(CultureInfo.InvariantCulture)),
            new XElement(Sac + "VoidReasonDescription", detalle.Motivo));
    }

    /// <summary>
    /// Línea del resumen diario (sac:SummaryDocumentsLine), en el orden del esquema de SUNAT: documento, cliente,
    /// documento que modifica (notas), estado (1 adicionar, 3 anular), total, importes por tipo de operación e impuestos.
    /// </summary>
    /// <param name="detalle">Comprobante del resumen.</param>
    /// <param name="numero">Número de línea.</param>
    /// <returns>La línea.</returns>
    private static XElement LineaResumen(ResumenDiarioDetalle detalle, int numero)
    {
        var c = detalle.Comprobante;
        var linea = new XElement(Sac + "SummaryDocumentsLine",
            new XElement(Cbc + "LineID", numero),
            new XElement(Cbc + "DocumentTypeCode", c.TipoDocumento),
            new XElement(Cbc + "ID", $"{c.Serie}-{c.Numero.ToString(CultureInfo.InvariantCulture)}"));

        // Sin cliente identificado (tipo 0 o número "-") la línea no lleva cliente.
        if (!string.IsNullOrWhiteSpace(c.ClienteNumeroDocumento) && c.ClienteNumeroDocumento != "-"
            && !string.IsNullOrWhiteSpace(c.ClienteTipoDocumento) && c.ClienteTipoDocumento != "0")
        {
            linea.Add(new XElement(Cac + "AccountingCustomerParty",
                new XElement(Cbc + "CustomerAssignedAccountID", c.ClienteNumeroDocumento),
                new XElement(Cbc + "AdditionalAccountID", c.ClienteTipoDocumento)));
        }

        if (!string.IsNullOrWhiteSpace(c.DocModificadoSerie) && c.DocModificadoNumero is { } numeroModificado)
        {
            linea.Add(new XElement(Cac + "BillingReference", new XElement(Cac + "InvoiceDocumentReference",
                new XElement(Cbc + "ID", $"{c.DocModificadoSerie}-{numeroModificado.ToString(CultureInfo.InvariantCulture)}"),
                new XElement(Cbc + "DocumentTypeCode", c.DocModificadoTipo))));
        }

        linea.Add(
            new XElement(Cac + "Status", new XElement(Cbc + "ConditionCode", ((byte)detalle.Condicion).ToString(CultureInfo.InvariantCulture))),
            Importe(Sac + "TotalAmount", c.Moneda, c.Total));
        linea.Add(
            Pago(c.Moneda, c.TotalGravado, "01"),
            Pago(c.Moneda, c.TotalExonerado, "02"),
            Pago(c.Moneda, c.TotalInafecto, "03"),
            Pago(c.Moneda, c.TotalExportacion, "04"),
            Pago(c.Moneda, c.TotalGratuito, "05"));
        linea.Add(Impuesto(c.Moneda, c.TotalIgv, "1000", "IGV", "VAT", c.PorcentajeIgv));
        if (c.TotalIcbper > 0)
        {
            linea.Add(Impuesto(c.Moneda, c.TotalIcbper, "7152", "ICBPER", "OTH", null));
        }

        return linea;
    }

    /// <summary>Importe por tipo de operación (sac:BillingPayment); solo si es mayor que cero.</summary>
    /// <param name="moneda">Moneda.</param>
    /// <param name="monto">Importe.</param>
    /// <param name="codigo">01 gravado, 02 exonerado, 03 inafecto, 04 exportación, 05 gratuito.</param>
    /// <returns>El elemento o <c>null</c>.</returns>
    private static XElement Pago(string moneda, decimal monto, string codigo)
    {
        return monto > 0
            ? new XElement(Sac + "BillingPayment", Importe(Cbc + "PaidAmount", moneda, monto), new XElement(Cbc + "InstructionID", codigo))
            : null;
    }

    /// <summary>Total de un tributo de la línea (cac:TaxTotal con su subtotal).</summary>
    /// <param name="moneda">Moneda.</param>
    /// <param name="monto">Importe del tributo.</param>
    /// <param name="id">Código del tributo (catálogo 05).</param>
    /// <param name="nombre">Nombre del tributo.</param>
    /// <param name="tipo">Código internacional del tributo.</param>
    /// <param name="tasa">Tasa del tributo (el IGV la exige: error 2992); <c>null</c> si no aplica.</param>
    /// <returns>El elemento.</returns>
    private static XElement Impuesto(string moneda, decimal monto, string id, string nombre, string tipo, decimal? tasa)
    {
        return new XElement(Cac + "TaxTotal",
            Importe(Cbc + "TaxAmount", moneda, monto),
            new XElement(Cac + "TaxSubtotal",
                Importe(Cbc + "TaxAmount", moneda, monto),
                new XElement(Cac + "TaxCategory",
                    tasa is { } porcentaje ? new XElement(Cbc + "Percent", porcentaje.ToString("0.00", CultureInfo.InvariantCulture)) : null,
                    new XElement(Cac + "TaxScheme",
                    new XElement(Cbc + "ID", id), new XElement(Cbc + "Name", nombre), new XElement(Cbc + "TaxTypeCode", tipo)))));
    }

    /// <summary>Importe con su moneda y dos decimales.</summary>
    /// <param name="nombre">Elemento.</param>
    /// <param name="moneda">Moneda.</param>
    /// <param name="monto">Importe.</param>
    /// <returns>El elemento.</returns>
    private static XElement Importe(XName nombre, string moneda, decimal monto)
    {
        return new XElement(nombre, new XAttribute("currencyID", moneda), monto.ToString("0.00", CultureInfo.InvariantCulture));
    }
}