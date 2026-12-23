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
public static class FacturaBoletaXmlBuilder
{
    /// <summary>
    /// Identificador de la firma dentro del XML; la firma digital debe usar este mismo Id.
    /// </summary>
    public const string IdFirma = "SignatureSP";

    /// <summary>
    /// Almacena el estado asociado a FacturaNs.
    /// </summary>
    private static readonly XNamespace FacturaNs = "urn:oasis:names:specification:ubl:schema:xsd:Invoice-2";

    /// <summary>
    /// Almacena el estado asociado a NotaCreditoNs.
    /// </summary>
    private static readonly XNamespace NotaCreditoNs = "urn:oasis:names:specification:ubl:schema:xsd:CreditNote-2";

    /// <summary>
    /// Almacena el estado asociado a NotaDebitoNs.
    /// </summary>
    private static readonly XNamespace NotaDebitoNs = "urn:oasis:names:specification:ubl:schema:xsd:DebitNote-2";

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
    /// <param name="comprobante">Valor de entrada 'comprobante'.</param>
    /// <param name="empresa">Valor de entrada 'empresa'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static string NombreArchivo(Comprobante comprobante, Empresa empresa)
    {
        return $"{empresa.Ruc}-{comprobante.TipoDocumento}-{comprobante.Serie}-{comprobante.Numero.ToString(CultureInfo.InvariantCulture)}";
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="comprobante">Valor de entrada 'comprobante'.</param>
    /// <param name="empresa">Valor de entrada 'empresa'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static XDocument Generar(Comprobante comprobante, Empresa empresa)
    {
        ArgumentNullException.ThrowIfNull(comprobante);
        ArgumentNullException.ThrowIfNull(empresa);

        if (comprobante.TipoDocumento is not (TipoDocumento.Factura or TipoDocumento.Boleta or TipoDocumento.NotaCredito or TipoDocumento.NotaDebito))
        {
            throw new ArgumentException(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.TechnicalTemplates.Message019, (object)(comprobante.TipoDocumento)), nameof(comprobante));
        }

        var items = comprobante.Items.OrderBy(i => i.Orden).ToList();
        if (items.Count == 0)
        {
            throw new ArgumentException(AppResponseMessages.TechnicalErrors.Message117, nameof(comprobante));
        }

        var moneda = comprobante.Moneda;
        var (espacioNombre, nombreRaiz, nombreTipo, nombreLinea, nombreCantidad) = comprobante.TipoDocumento switch
        {
            TipoDocumento.NotaCredito => (NotaCreditoNs, "CreditNote", "CreditNoteTypeCode", "CreditNoteLine", "CreditedQuantity"),
            TipoDocumento.NotaDebito => (NotaDebitoNs, "DebitNote", (string)null, "DebitNoteLine", "DebitedQuantity"),
            _ => (FacturaNs, "Invoice", "InvoiceTypeCode", "InvoiceLine", "InvoicedQuantity")
        };

#pragma warning disable S1192
        var raiz = new XElement(espacioNombre + nombreRaiz,
            new XAttribute(XNamespace.Xmlns + "cac", Cac),
            new XAttribute(XNamespace.Xmlns + "cbc", Cbc),
            new XAttribute(XNamespace.Xmlns + "ds", Ds),
            new XAttribute(XNamespace.Xmlns + "ext", Ext),
            // Aquí se inserta la firma digital (Etapa 2).
            new XElement(Ext + "UBLExtensions", new XElement(Ext + "UBLExtension", new XElement(Ext + "ExtensionContent"))),
            new XElement(Cbc + "UBLVersionID", "2.1"),
            new XElement(Cbc + "CustomizationID", "2.0"),
            new XElement(Cbc + "ID", $"{comprobante.Serie}-{comprobante.Numero.ToString(CultureInfo.InvariantCulture)}"),
            new XElement(Cbc + "IssueDate", comprobante.FechaEmision.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
            new XElement(Cbc + "IssueTime", comprobante.FechaEmision.ToString("HH:mm:ss", CultureInfo.InvariantCulture)),
            comprobante.FechaVencimiento is { } vencimiento && comprobante.TipoDocumento == TipoDocumento.Factura
                ? new XElement(Cbc + "DueDate", vencimiento.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))
                : null,
            nombreTipo is null ? null : new XElement(Cbc + nombreTipo, new XAttribute("listID", comprobante.TipoOperacion), comprobante.TipoDocumento),
            Leyendas(comprobante),
            new XElement(Cbc + "DocumentCurrencyCode", moneda),
            ReferenciaNota(comprobante),
            ReferenciasAnticipos(comprobante, empresa),
            Firma(empresa),
            Emisor(empresa),
            Adquiriente(comprobante),
            MedioPagoDetraccion(comprobante),
            TerminosDetraccionPercepcion(comprobante),
            FormaDePago(comprobante),
            PagosAnticipados(comprobante),
            DescuentoGlobal(comprobante, items),
            DescuentosAnticipos(comprobante),
            CargoPercepcion(comprobante),
            DescuentoRetencion(comprobante),
            TotalTributos(comprobante, items),
            new XElement(Cac + (comprobante.TipoDocumento == TipoDocumento.NotaDebito ? "RequestedMonetaryTotal" : "LegalMonetaryTotal"),
                Monto("LineExtensionAmount", TotalValorVenta(comprobante), moneda),
                Monto("TaxInclusiveAmount", PrecioVenta(comprobante), moneda),
                comprobante.TotalAnticipos > 0 ? Monto("PrepaidAmount", comprobante.TotalAnticipos, moneda) : null,
                Monto("PayableAmount", comprobante.Total, moneda)),
            items.Select(i => Linea(i, moneda, nombreLinea, nombreCantidad)));
#pragma warning restore S1192

        return new XDocument(new XDeclaration("1.0", "UTF-8", null), raiz);
    }

    /// <summary>
    /// Referencia de una nota al comprobante que modifica (motivo y documento). Vacío si no es una nota.
    /// </summary>
    /// <param name="c">Comprobante que se genera.</param>
    /// <returns>Los elementos de la referencia.</returns>
    private static XElement[] ReferenciaNota(Comprobante c)
    {
        if (!TipoDocumento.EsNota(c.TipoDocumento))
        {
            return [];
        }

        if (c.DocModificadoTipo is null || c.DocModificadoSerie is null || c.DocModificadoNumero is null
            || c.MotivoCodigo is null || c.MotivoDescripcion is null)
        {
            throw new ArgumentException(AppResponseMessages.TechnicalErrors.Message118, nameof(c));
        }

        var documento = $"{c.DocModificadoSerie}-{c.DocModificadoNumero.Value.ToString(CultureInfo.InvariantCulture)}";

        return
        [
            new XElement(Cac + "DiscrepancyResponse",
                new XElement(Cbc + "ReferenceID", documento),
                new XElement(Cbc + "ResponseCode", c.MotivoCodigo),
                new XElement(Cbc + "Description", new XCData(c.MotivoDescripcion))),
            new XElement(Cac + "BillingReference",
                new XElement(Cac + "InvoiceDocumentReference",
                    new XElement(Cbc + "ID", documento),
                    new XElement(Cbc + "DocumentTypeCode", c.DocModificadoTipo)))
        ];
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="c">Valor de entrada 'c'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static decimal PrecioVenta(Comprobante c)
    {
        // Con anticipos, el precio de venta lleva el IGV de la base completa (ERR-3279); sin ellos, es el valor de venta
        // más los impuestos.
        return c.TotalAnticipos > 0 && c.TotalPrecioVenta > 0 ? c.TotalPrecioVenta : TotalValorVenta(c) + c.TotalImpuestos;
    }

    private static IEnumerable<XElement> ReferenciasAnticipos(Comprobante c, Empresa empresa)
    {
        foreach (var anticipo in c.Anticipos.OrderBy(a => a.Orden))
        {
#pragma warning disable S1192
            yield return new XElement(Cac + "AdditionalDocumentReference",
                new XElement(Cbc + "ID", anticipo.SerieNumero),
                new XElement(Cbc + "DocumentTypeCode",
                    new XAttribute("listAgencyName", "PE:SUNAT"),
                    new XAttribute("listName", "Documento Relacionado"),
                    new XAttribute("listURI", "urn:pe:gob:sunat:cpe:see:gem:catalogos:catalogo12"),
                    anticipo.TipoDocumento),
                new XElement(Cbc + "DocumentStatusCode",
                    new XAttribute("listName", "Anticipo"),
                    new XAttribute("listAgencyName", "PE:SUNAT"),
                    anticipo.Orden.ToString(CultureInfo.InvariantCulture)),
                new XElement(Cac + "IssuerParty",
                    new XElement(Cac + "PartyIdentification",
                        new XElement(Cbc + "ID", new XAttribute("schemeID", TipoDocumentoIdentidad.Ruc), empresa.Ruc))));
#pragma warning restore S1192
        }
    }

    private static XElement MedioPagoDetraccion(Comprobante c)
    {
        if (string.IsNullOrWhiteSpace(c.DetraccionCodigo))
        {
            return null;
        }

        return new XElement(Cac + "PaymentMeans",
            new XElement(Cbc + "ID", "Detraccion"),
            new XElement(Cbc + "PaymentMeansCode",
                new XAttribute("listAgencyName", "PE:SUNAT"),
                new XAttribute("listName", "Medio de pago"),
                new XAttribute("listURI", "urn:pe:gob:sunat:cpe:see:gem:catalogos:catalogo59"),
                c.DetraccionMedioPago ?? "001"),
            new XElement(Cac + "PayeeFinancialAccount", new XElement(Cbc + "ID", c.DetraccionCuenta)));
    }

    private static IEnumerable<XElement> TerminosDetraccionPercepcion(Comprobante c)
    {
        if (!string.IsNullOrWhiteSpace(c.DetraccionCodigo) && c.DetraccionMonto is { } detraccion)
        {
#pragma warning disable S1192
            yield return new XElement(Cac + "PaymentTerms",
                new XElement(Cbc + "ID", "Detraccion"),
                new XElement(Cbc + "PaymentMeansID",
                    new XAttribute("schemeName", "Codigo de detraccion"),
                    new XAttribute("schemeAgencyName", "PE:SUNAT"),
                    new XAttribute("schemeURI", "urn:pe:gob:sunat:cpe:see:gem:catalogos:catalogo54"),
                    c.DetraccionCodigo),
                new XElement(Cbc + "PaymentPercent", (c.DetraccionPorcentaje ?? 0m).ToString("0.00###", CultureInfo.InvariantCulture)),
                Monto("Amount", detraccion, Moneda.Soles));
#pragma warning restore S1192
        }

        if (!string.IsNullOrWhiteSpace(c.PercepcionCodigo) && c.PercepcionTotal is { } totalPercepcion)
        {
            yield return new XElement(Cac + "PaymentTerms",
                new XElement(Cbc + "ID", "Percepcion"),
                Monto("Amount", totalPercepcion, Moneda.Soles));
        }
    }

    private static IEnumerable<XElement> PagosAnticipados(Comprobante c)
    {
        foreach (var anticipo in c.Anticipos.OrderBy(a => a.Orden))
        {
            yield return new XElement(Cac + "PrepaidPayment",
                new XElement(Cbc + "ID", new XAttribute("schemeName", "Anticipo"), new XAttribute("schemeAgencyName", "PE:SUNAT"), anticipo.Orden.ToString(CultureInfo.InvariantCulture)),
                Monto("PaidAmount", anticipo.Total, c.Moneda),
                new XElement(Cbc + "PaidDate", anticipo.FechaPago.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)));
        }
    }

    private static IEnumerable<XElement> DescuentosAnticipos(Comprobante c)
    {
        foreach (var anticipo in c.Anticipos.OrderBy(a => a.Orden))
        {
            foreach (var (codigo, monto) in new[]
            {
                (CargoDescuento.AnticipoGravado, anticipo.Gravado),
                (CargoDescuento.AnticipoExonerado, anticipo.Exonerado),
                (CargoDescuento.AnticipoInafecto, anticipo.Inafecto)
            })
            {
                if (monto > 0)
                {
#pragma warning disable S1192
                    yield return new XElement(Cac + "AllowanceCharge",
                        new XElement(Cbc + "ChargeIndicator", "false"),
                        CodigoCargo(codigo),
                        Monto("Amount", monto, c.Moneda));
#pragma warning restore S1192
                }
            }
        }
    }

    private static XElement CargoPercepcion(Comprobante c)
    {
        if (string.IsNullOrWhiteSpace(c.PercepcionCodigo) || c.PercepcionMonto is not { } monto || c.PercepcionBase is not { } baseSoles)
        {
            return null;
        }

        return new XElement(Cac + "AllowanceCharge",
            new XElement(Cbc + "ChargeIndicator", "true"),
            CodigoCargo(c.PercepcionCodigo),
            new XElement(Cbc + "MultiplierFactorNumeric", ((c.PercepcionPorcentaje ?? 0m) / 100m).ToString("0.00000", CultureInfo.InvariantCulture)),
            Monto("Amount", monto, Moneda.Soles),
            Monto("BaseAmount", baseSoles, Moneda.Soles));
    }

    private static XElement DescuentoRetencion(Comprobante c)
    {
        if (c.RetencionMonto is not { } monto || c.RetencionBase is not { } importe)
        {
            return null;
        }

        return new XElement(Cac + "AllowanceCharge",
            new XElement(Cbc + "ChargeIndicator", "false"),
            CodigoCargo(CargoDescuento.RetencionIgv),
            new XElement(Cbc + "MultiplierFactorNumeric", ((c.RetencionPorcentaje ?? 0m) / 100m).ToString("0.00000", CultureInfo.InvariantCulture)),
            Monto("Amount", monto, c.Moneda),
            Monto("BaseAmount", importe, c.Moneda));
    }

    private static XElement CodigoCargo(string codigo)
    {
        return new XElement(Cbc + "AllowanceChargeReasonCode",
            new XAttribute("listAgencyName", "PE:SUNAT"),
            new XAttribute("listName", "Cargo/descuento"),
            new XAttribute("listURI", "urn:pe:gob:sunat:cpe:see:gem:catalogos:catalogo53"),
            codigo);
    }

    private static decimal TotalValorVenta(Comprobante c)
    {
        return c.TotalGravado + c.TotalExonerado + c.TotalInafecto + c.TotalExportacion;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="c">Valor de entrada 'c'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static IEnumerable<XElement> Leyendas(Comprobante c)
    {
        yield return Nota(Leyenda.MontoEnLetras, c.MontoEnLetras);

        if (c.TotalGratuito > 0 && c.Total == 0 && c.TotalAnticipos == 0)
        {
            yield return Nota(Leyenda.TransferenciaGratuita, "TRANSFERENCIA GRATUITA DE UN BIEN Y/O SERVICIO PRESTADO GRATUITAMENTE");
        }

        if (c.TipoDocumento != TipoDocumento.Factura)
        {
            yield break;
        }

        if (!string.IsNullOrWhiteSpace(c.DetraccionCodigo))
        {
            yield return Nota(Leyenda.OperacionSujetaDetraccion, "Operación sujeta a detracción");
        }

        if (!string.IsNullOrWhiteSpace(c.PercepcionCodigo))
        {
            yield return Nota(Leyenda.ComprobantePercepcion, "COMPROBANTE DE PERCEPCIÓN");
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="codigo">Valor de entrada 'codigo'.</param>
    /// <param name="texto">Texto que se utilizará en la operación.</param>
    /// <returns>El resultado de la operación.</returns>
    private static XElement Nota(string codigo, string texto)
    {
        return new(Cbc + "Note", new XAttribute("languageLocaleID", codigo), new XCData(texto));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="e">Valor de entrada 'e'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static XElement Firma(Empresa e)
    {
        return new(Cac + "Signature",
            new XElement(Cbc + "ID", e.Ruc),
            new XElement(Cac + "SignatoryParty",
                new XElement(Cac + "PartyIdentification", new XElement(Cbc + "ID", e.Ruc)),
                new XElement(Cac + "PartyName", new XElement(Cbc + "Name", new XCData(e.RazonSocial)))),
            new XElement(Cac + "DigitalSignatureAttachment",
                new XElement(Cac + "ExternalReference", new XElement(Cbc + "URI", $"#{IdFirma}"))));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="e">Valor de entrada 'e'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static XElement Emisor(Empresa e)
    {
        return new(Cac + "AccountingSupplierParty",
            new XElement(Cac + "Party",
                new XElement(Cac + "PartyIdentification",
                    new XElement(Cbc + "ID", new XAttribute("schemeID", TipoDocumentoIdentidad.Ruc), e.Ruc)),
                string.IsNullOrWhiteSpace(e.NombreComercial)
                    ? null
                    : new XElement(Cac + "PartyName", new XElement(Cbc + "Name", new XCData(e.NombreComercial))),
                new XElement(Cac + "PartyLegalEntity",
                    new XElement(Cbc + "RegistrationName", new XCData(e.RazonSocial)),
                    new XElement(Cac + "RegistrationAddress",
                        new XElement(Cbc + "ID", e.Ubigeo),
                        new XElement(Cbc + "AddressTypeCode", e.CodigoEstablecimiento),
                        string.IsNullOrWhiteSpace(e.Urbanizacion) ? null : new XElement(Cbc + "CitySubdivisionName", e.Urbanizacion),
                        new XElement(Cbc + "CityName", e.Provincia),
                        new XElement(Cbc + "CountrySubentity", e.Departamento),
                        new XElement(Cbc + "District", e.Distrito),
                        new XElement(Cac + "AddressLine", new XElement(Cbc + "Line", new XCData(e.Direccion))),
                        new XElement(Cac + "Country", new XElement(Cbc + "IdentificationCode", "PE"))))));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="c">Valor de entrada 'c'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static XElement Adquiriente(Comprobante c)
    {
        // En una exportación el cliente está en el exterior: no se informa Perú como país.
        var pais = TipoOperacion.EsExportacion(c.TipoOperacion)
            ? null
            : new XElement(Cac + "Country", new XElement(Cbc + "IdentificationCode", "PE"));

        return new(Cac + "AccountingCustomerParty",
            new XElement(Cac + "Party",
                new XElement(Cac + "PartyIdentification",
                    new XElement(Cbc + "ID", new XAttribute("schemeID", c.ClienteTipoDocumento), c.ClienteNumeroDocumento)),
                new XElement(Cac + "PartyLegalEntity",
                    new XElement(Cbc + "RegistrationName", new XCData(c.ClienteNombre)),
                    string.IsNullOrWhiteSpace(c.ClienteDireccion)
                        ? null
                        : new XElement(Cac + "RegistrationAddress",
                            new XElement(Cac + "AddressLine", new XElement(Cbc + "Line", new XCData(c.ClienteDireccion))),
                            pais))));
    }

    /// <summary>
    /// Forma de pago: solo en factura. Contado, o crédito con el monto pendiente y sus cuotas.
    /// </summary>
    /// <param name="c">Valor de entrada 'c'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static IEnumerable<XElement> FormaDePago(Comprobante c)
    {
        if (c.TipoDocumento != TipoDocumento.Factura)
        {
            yield break;
        }

        if (c.FormaPago == FormaPago.Contado)
        {
            yield return TerminoDePago("Contado", null, null, c.Moneda);
            yield break;
        }

        var cuotas = c.Cuotas.OrderBy(q => q.Numero).ToList();
        yield return TerminoDePago("Credito", cuotas.Sum(q => q.Monto), null, c.Moneda);

        foreach (var cuota in cuotas)
        {
            yield return TerminoDePago($"Cuota{cuota.Numero.ToString("000", CultureInfo.InvariantCulture)}", cuota.Monto, cuota.FechaVencimiento, c.Moneda);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="medio">Valor de entrada 'medio'.</param>
    /// <param name="monto">Valor de entrada 'monto'.</param>
    /// <param name="vencimiento">Valor de entrada 'vencimiento'.</param>
    /// <param name="moneda">Valor de entrada 'moneda'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static XElement TerminoDePago(string medio, decimal? monto, DateOnly? vencimiento, string moneda)
    {
        return new(Cac + "PaymentTerms",
            new XElement(Cbc + "ID", "FormaPago"),
            new XElement(Cbc + "PaymentMeansID", medio),
            monto is null ? null : Monto("Amount", monto.Value, moneda),
            vencimiento is null ? null : new XElement(Cbc + "PaymentDueDate", vencimiento.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="c">Valor de entrada 'c'.</param>
    /// <param name="items">Valor de entrada 'items'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static XElement DescuentoGlobal(Comprobante c, IReadOnlyList<ComprobanteItem> items)
    {
        if (c.DescuentoGlobal <= 0)
        {
            return null;
        }

        var baseDescuento = items.Where(i => TipoAfectacionIgv.EsOnerosa(i.TipoAfectacionIgv)).Sum(i => i.ValorVenta);

        return Descuento(CargoDescuento.DescuentoGlobalAfectaBase, c.DescuentoGlobal, baseDescuento, c.Moneda);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="codigo">Valor de entrada 'codigo'.</param>
    /// <param name="monto">Valor de entrada 'monto'.</param>
    /// <param name="baseDescuento">Valor de entrada 'baseDescuento'.</param>
    /// <param name="moneda">Valor de entrada 'moneda'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static XElement Descuento(string codigo, decimal monto, decimal baseDescuento, string moneda)
    {
        return new(Cac + "AllowanceCharge",
            new XElement(Cbc + "ChargeIndicator", "false"),
            new XElement(Cbc + "AllowanceChargeReasonCode", codigo),
            new XElement(Cbc + "MultiplierFactorNumeric", Math.Round(monto / baseDescuento, 5, MidpointRounding.AwayFromZero).ToString("0.00000", CultureInfo.InvariantCulture)),
            Monto("Amount", monto, moneda),
            Monto("BaseAmount", baseDescuento, moneda));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="c">Valor de entrada 'c'.</param>
    /// <param name="items">Valor de entrada 'items'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static XElement TotalTributos(Comprobante c, IReadOnlyList<ComprobanteItem> items)
    {
        var moneda = c.Moneda;
        var total = new XElement(Cac + "TaxTotal", Monto(TaxAmount, c.TotalImpuestos, moneda));

        // Los anticipos descontados reducen la base de cada tributo (ERR-3277, ERR-3275 y ERR-3274).
        if (c.TotalGravado > 0)
        {
            total.Add(Subtotal(Tributo.Igv, c.TotalGravado - c.AnticiposGravado, c.TotalIgv, moneda));
        }

        if (c.TotalExportacion > 0)
        {
            total.Add(Subtotal(Tributo.Exportacion, c.TotalExportacion, 0m, moneda));
        }

        if (c.TotalInafecto > 0)
        {
            total.Add(Subtotal(Tributo.Inafecto, c.TotalInafecto - c.AnticiposInafecto, 0m, moneda));
        }

        if (c.TotalExonerado > 0)
        {
            total.Add(Subtotal(Tributo.Exonerado, c.TotalExonerado - c.AnticiposExonerado, 0m, moneda));
        }

        if (c.TotalGratuito > 0)
        {
            var igvGratuito = items.Where(i => TipoAfectacionIgv.EsGratuita(i.TipoAfectacionIgv)).Sum(i => i.Igv);
            total.Add(Subtotal(Tributo.Gratuito, c.TotalGratuito, igvGratuito, moneda));
        }

        if (c.TotalIcbper > 0)
        {
            total.Add(new XElement(Cac + TaxSubtotal,
                Monto(TaxAmount, c.TotalIcbper, moneda),
                new XElement(Cac + TaxCategory, Esquema(Tributo.Icbper))));
        }

        return total;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="tributo">Valor de entrada 'tributo'.</param>
    /// <param name="baseImponible">Valor de entrada 'baseImponible'.</param>
    /// <param name="monto">Valor de entrada 'monto'.</param>
    /// <param name="moneda">Valor de entrada 'moneda'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static XElement Subtotal(string tributo, decimal baseImponible, decimal monto, string moneda)
    {
        return new(Cac + TaxSubtotal,
            Monto("TaxableAmount", baseImponible, moneda),
            Monto(TaxAmount, monto, moneda),
            new XElement(Cac + TaxCategory, Esquema(tributo)));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="tributo">Valor de entrada 'tributo'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static XElement Esquema(string tributo)
    {
        return new(Cac + "TaxScheme",
            new XElement(Cbc + "ID", tributo),
            new XElement(Cbc + "Name", Tributo.Nombre(tributo)),
            new XElement(Cbc + "TaxTypeCode", Tributo.CodigoInternacional(tributo)));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="item">Valor de entrada 'item'.</param>
    /// <param name="moneda">Valor de entrada 'moneda'.</param>
    /// <param name="nombreLinea">Valor de entrada 'nombreLinea'.</param>
    /// <param name="nombreCantidad">Valor de entrada 'nombreCantidad'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static XElement Linea(ComprobanteItem item, string moneda, string nombreLinea, string nombreCantidad)
    {
        var esGratuita = TipoAfectacionIgv.EsGratuita(item.TipoAfectacionIgv);
        var tributo = TipoAfectacionIgv.TributoOneroso(item.TipoAfectacionIgv);

        // En las gratuitas el IGV se informa en su subtotal, pero no suma al total de tributos de la línea.
        var tributosLinea = (esGratuita ? 0m : item.Igv) + item.Icbper;

        var totalTributos = new XElement(Cac + "TaxTotal",
            Monto(TaxAmount, tributosLinea, moneda),
            new XElement(Cac + TaxSubtotal,
                Monto("TaxableAmount", item.ValorVenta, moneda),
                Monto(TaxAmount, item.Igv, moneda),
                new XElement(Cac + TaxCategory,
                    new XElement(Cbc + "Percent", item.PorcentajeIgv.ToString("0.00", CultureInfo.InvariantCulture)),
                    new XElement(Cbc + "TaxExemptionReasonCode", item.TipoAfectacionIgv),
                    Esquema(tributo))));

        if (item.Icbper > 0)
        {
            totalTributos.Add(new XElement(Cac + TaxSubtotal,
                Monto(TaxAmount, item.Icbper, moneda),
                new XElement(Cbc + "BaseUnitMeasure", new XAttribute("unitCode", item.UnidadMedida), Cantidad(item.Cantidad)),
                new XElement(Cac + TaxCategory,
                    Monto("PerUnitAmount", Math.Round(item.Icbper / item.Cantidad, 2, MidpointRounding.AwayFromZero), moneda),
                    Esquema(Tributo.Icbper))));
        }

        return new XElement(Cac + nombreLinea,
            new XElement(Cbc + "ID", item.Orden.ToString(CultureInfo.InvariantCulture)),
            new XElement(Cbc + nombreCantidad, new XAttribute("unitCode", item.UnidadMedida), Cantidad(item.Cantidad)),
            Monto("LineExtensionAmount", item.ValorVenta, moneda),
            new XElement(Cac + "PricingReference",
                new XElement(Cac + "AlternativeConditionPrice",
                    Unitario("PriceAmount", item.PrecioUnitario, moneda),
                    new XElement(Cbc + "PriceTypeCode", esGratuita ? TipoPrecio.ValorReferencialGratuito : TipoPrecio.PrecioConIgv))),
            item.Descuento > 0
                ? Descuento(CargoDescuento.DescuentoItemAfectaBase, item.Descuento, item.ValorVenta + item.Descuento, moneda)
                : null,
            totalTributos,
            new XElement(Cac + "Item",
                new XElement(Cbc + "Description", new XCData(item.Descripcion)),
                string.IsNullOrWhiteSpace(item.Codigo)
                    ? null
                    : new XElement(Cac + "SellersItemIdentification", new XElement(Cbc + "ID", item.Codigo)),
                // Opcional; si se envía debe ser válido (ERR-3496 desde el 01/01/2027). Se valida antes de generar el XML.
                string.IsNullOrWhiteSpace(item.CodigoProductoSunat)
                    ? null
                    : new XElement(Cac + "CommodityClassification", new XElement(Cbc + "ItemClassificationCode", item.CodigoProductoSunat))),
            new XElement(Cac + "Price", Unitario("PriceAmount", item.ValorUnitario, moneda)));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="nombre">Valor de entrada 'nombre'.</param>
    /// <param name="importe">Valor de entrada 'importe'.</param>
    /// <param name="moneda">Valor de entrada 'moneda'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static XElement Monto(string nombre, decimal importe, string moneda)
    {
        return new(Cbc + nombre, new XAttribute("currencyID", moneda), importe.ToString("0.00", CultureInfo.InvariantCulture));
    }

    /// <summary>
    /// Valores y precios unitarios: hasta 10 decimales, mínimo 2.
    /// </summary>
    /// <param name="nombre">Valor de entrada 'nombre'.</param>
    /// <param name="importe">Valor de entrada 'importe'.</param>
    /// <param name="moneda">Valor de entrada 'moneda'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static XElement Unitario(string nombre, decimal importe, string moneda)
    {
        return new(Cbc + nombre, new XAttribute("currencyID", moneda), importe.ToString("0.00########", CultureInfo.InvariantCulture));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cantidad">Valor de entrada 'cantidad'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static string Cantidad(decimal cantidad)
    {
        return cantidad.ToString("0.##########", CultureInfo.InvariantCulture);
    }
}