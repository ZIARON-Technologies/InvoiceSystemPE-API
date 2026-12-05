using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Calculo;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Sunat.Ubl;
using System.Xml.Linq;

namespace InvoiceSystemPE.UnitTests.Xml;

[TestFixture]
public class FacturaBoletaXmlBuilderTests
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
    private static readonly ParametrosCalculo Igv18 = new(PorcentajeIgv: 18m, IcbperPorBolsa: 0.50m);

    /// <summary>
    /// Almacena el estado asociado a MediosDePagoAlCredito.
    /// </summary>
    private static readonly string[] MediosDePagoAlCredito = ["Credito", "Cuota001", "Cuota002", "Cuota003"];

    /// <summary>
    /// Almacena el estado asociado a SoloDolares.
    /// </summary>
    private static readonly string[] SoloDolares = ["USD"];

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    private static Empresa EmpresaDePrueba()
    {
        return new()
        {
            Ruc = "20123456789",
            RazonSocial = "EMPRESA DE PRUEBA S.A.C.",
            NombreComercial = "Tienda & Prueba",
            Direccion = "AV. LOS OLIVOS 123",
            Urbanizacion = "LOS OLIVOS",
            Departamento = "LIMA",
            Provincia = "LIMA",
            Distrito = "MIRAFLORES",
            Ubigeo = "150122"
        }
        ;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="parametros">Valor de entrada 'parametros'.</param>
    /// <param name="lineas">Valor de entrada 'lineas'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static Comprobante Factura(ParametrosCalculo parametros = null, params LineaVenta[] lineas)
    {
        var comprobante = new Comprobante
        {
            TipoDocumento = TipoDocumento.Factura,
            Serie = "F001",
            Numero = 123,
            FechaEmision = new DateTime(2027, 1, 15, 10, 30, 45, DateTimeKind.Unspecified),
            ClienteTipoDocumento = TipoDocumentoIdentidad.Ruc,
            ClienteNumeroDocumento = "20987654321",
            ClienteNombre = "CLIENTE <PRUEBA> S.A.",
            ClienteDireccion = "JR. LA UNIÓN 456"
        };
        ComprobanteCalculado.Aplicar(comprobante, lineas, parametros ?? Igv18);

        return comprobante;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cantidad">Valor de entrada 'cantidad'.</param>
    /// <param name="precio">Valor de entrada 'precio'.</param>
    /// <param name="afectacion">Valor de entrada 'afectacion'.</param>
    /// <param name="descuento">Valor de entrada 'descuento'.</param>
    /// <param name="bolsa">Valor de entrada 'bolsa'.</param>
    /// <param name="codigoSunat">Valor de entrada 'codigoSunat'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static LineaVenta Linea(decimal cantidad, decimal precio, string afectacion = TipoAfectacionIgv.Gravado,
        decimal descuento = 0m, bool bolsa = false, string codigoSunat = null)
    {
        return new(new ItemVenta(cantidad, precio, afectacion, descuento, bolsa), "Producto de prueba", Codigo: "P001", CodigoProductoSunat: codigoSunat);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="xml">Valor de entrada 'xml'.</param>
    /// <param name="ruta">Valor de entrada 'ruta'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static string Valor(XContainer xml, params XName[] ruta)
    {
        return ruta.Aggregate<XName, XElement>(xml as XElement ?? ((XDocument)xml).Root, (e, nombre) => e?.Element(nombre))?.Value;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void La_factura_cumple_el_esquema_oficial_de_SUNAT()
    {
        var comprobante = Factura(null, Linea(2, 59.00m, codigoSunat: "10101502"), Linea(1, 9.90m));

        var xml = FacturaBoletaXmlBuilder.Generar(comprobante, EmpresaDePrueba());

        Assert.That(EsquemasSunat.ValidarFactura(xml), Is.Empty);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void La_validacion_contra_el_esquema_detecta_un_XML_mal_formado()
    {
        var xml = FacturaBoletaXmlBuilder.Generar(Factura(null, Linea(1, 118.00m)), EmpresaDePrueba());
        xml.Root.Element(Cac + "LegalMonetaryTotal").Add(new XElement(Cbc + "EtiquetaInventada", "x"));

        Assert.That(EsquemasSunat.ValidarFactura(xml), Is.Not.Empty);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Lleva_la_cabecera_y_los_totales_del_comprobante()
    {
        var comprobante = Factura(null, Linea(1, 118.00m));

        var xml = FacturaBoletaXmlBuilder.Generar(comprobante, EmpresaDePrueba());
        var raiz = xml.Root;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Valor(xml, Cbc + "UBLVersionID"), Is.EqualTo("2.1"));
            Assert.That(Valor(xml, Cbc + "CustomizationID"), Is.EqualTo("2.0"));
            Assert.That(Valor(xml, Cbc + "ID"), Is.EqualTo("F001-123"));
            Assert.That(Valor(xml, Cbc + "IssueDate"), Is.EqualTo("2027-01-15"));
            Assert.That(Valor(xml, Cbc + "IssueTime"), Is.EqualTo("10:30:45"));
            Assert.That(Valor(xml, Cbc + "InvoiceTypeCode"), Is.EqualTo("01"));
            Assert.That(raiz.Element(Cbc + "InvoiceTypeCode").Attribute("listID").Value, Is.EqualTo("0101"));
            Assert.That(Valor(xml, Cbc + "DocumentCurrencyCode"), Is.EqualTo("PEN"));
            Assert.That(raiz.Element(Cbc + "Note").Attribute("languageLocaleID").Value, Is.EqualTo("1000"));
            Assert.That(Valor(xml, Cbc + "Note"), Is.EqualTo("CIENTO DIECIOCHO CON 00/100 SOLES"));
            Assert.That(Valor(xml, Cac + "TaxTotal", Cbc + "TaxAmount"), Is.EqualTo("18.00"));
            Assert.That(Valor(xml, Cac + "LegalMonetaryTotal", Cbc + "LineExtensionAmount"), Is.EqualTo("100.00"));
            Assert.That(Valor(xml, Cac + "LegalMonetaryTotal", Cbc + "TaxInclusiveAmount"), Is.EqualTo("118.00"));
            Assert.That(Valor(xml, Cac + "LegalMonetaryTotal", Cbc + "PayableAmount"), Is.EqualTo("118.00"));
            Assert.That(FacturaBoletaXmlBuilder.NombreArchivo(comprobante, EmpresaDePrueba()), Is.EqualTo("20123456789-01-F001-123"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Identifica_al_emisor_y_al_cliente_sin_alterar_caracteres_especiales()
    {
        var xml = FacturaBoletaXmlBuilder.Generar(Factura(null, Linea(1, 118.00m)), EmpresaDePrueba());

        var emisor = xml.Root.Element(Cac + "AccountingSupplierParty").Element(Cac + "Party");
        var cliente = xml.Root.Element(Cac + "AccountingCustomerParty").Element(Cac + "Party");
        using (Assert.EnterMultipleScope())
        {
            Assert.That(Valor(emisor, Cac + "PartyIdentification", Cbc + "ID"), Is.EqualTo("20123456789"));
            Assert.That(emisor.Element(Cac + "PartyIdentification").Element(Cbc + "ID").Attribute("schemeID").Value, Is.EqualTo("6"));
            Assert.That(Valor(emisor, Cac + "PartyName", Cbc + "Name"), Is.EqualTo("Tienda & Prueba"));
            Assert.That(Valor(emisor, Cac + "PartyLegalEntity", Cbc + "RegistrationName"), Is.EqualTo("EMPRESA DE PRUEBA S.A.C."));
            Assert.That(Valor(emisor, Cac + "PartyLegalEntity", Cac + "RegistrationAddress", Cbc + "AddressTypeCode"), Is.EqualTo("0000"));
            Assert.That(Valor(emisor, Cac + "PartyLegalEntity", Cac + "RegistrationAddress", Cbc + "ID"), Is.EqualTo("150122"));
            Assert.That(Valor(cliente, Cac + "PartyIdentification", Cbc + "ID"), Is.EqualTo("20987654321"));
            Assert.That(Valor(cliente, Cac + "PartyLegalEntity", Cbc + "RegistrationName"), Is.EqualTo("CLIENTE <PRUEBA> S.A."));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Cada_linea_lleva_cantidad_precios_tributo_y_codigo_de_producto()
    {
        var xml = FacturaBoletaXmlBuilder.Generar(Factura(null, Linea(2, 59.00m, codigoSunat: "10101502")), EmpresaDePrueba());

        var linea = xml.Root.Element(Cac + "InvoiceLine");
        var subtotal = linea.Element(Cac + "TaxTotal").Element(Cac + "TaxSubtotal");
        using (Assert.EnterMultipleScope())
        {
            Assert.That(Valor(linea, Cbc + "ID"), Is.EqualTo("1"));
            Assert.That(Valor(linea, Cbc + "InvoicedQuantity"), Is.EqualTo("2"));
            Assert.That(linea.Element(Cbc + "InvoicedQuantity").Attribute("unitCode").Value, Is.EqualTo("NIU"));
            Assert.That(Valor(linea, Cbc + "LineExtensionAmount"), Is.EqualTo("100.00"));
            Assert.That(Valor(linea, Cac + "PricingReference", Cac + "AlternativeConditionPrice", Cbc + "PriceAmount"), Is.EqualTo("59.00"));
            Assert.That(Valor(linea, Cac + "PricingReference", Cac + "AlternativeConditionPrice", Cbc + "PriceTypeCode"), Is.EqualTo("01"));
            Assert.That(Valor(linea, Cac + "Price", Cbc + "PriceAmount"), Is.EqualTo("50.00"));
            Assert.That(Valor(subtotal, Cbc + "TaxableAmount"), Is.EqualTo("100.00"));
            Assert.That(Valor(subtotal, Cbc + "TaxAmount"), Is.EqualTo("18.00"));
            Assert.That(Valor(subtotal, Cac + "TaxCategory", Cbc + "Percent"), Is.EqualTo("18.00"));
            Assert.That(Valor(subtotal, Cac + "TaxCategory", Cbc + "TaxExemptionReasonCode"), Is.EqualTo("10"));
            Assert.That(Valor(subtotal, Cac + "TaxCategory", Cac + "TaxScheme", Cbc + "ID"), Is.EqualTo("1000"));
            Assert.That(Valor(subtotal, Cac + "TaxCategory", Cac + "TaxScheme", Cbc + "Name"), Is.EqualTo("IGV"));
            Assert.That(Valor(subtotal, Cac + "TaxCategory", Cac + "TaxScheme", Cbc + "TaxTypeCode"), Is.EqualTo("VAT"));
            Assert.That(Valor(linea, Cac + "Item", Cbc + "Description"), Is.EqualTo("Producto de prueba"));
            Assert.That(Valor(linea, Cac + "Item", Cac + "SellersItemIdentification", Cbc + "ID"), Is.EqualTo("P001"));
            Assert.That(Valor(linea, Cac + "Item", Cac + "CommodityClassification", Cbc + "ItemClassificationCode"), Is.EqualTo("10101502"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Sin_codigo_de_producto_SUNAT_no_se_envia_la_etiqueta()
    {
        var xml = FacturaBoletaXmlBuilder.Generar(Factura(null, Linea(1, 10m)), EmpresaDePrueba());

        Assert.That(xml.Descendants(Cac + "CommodityClassification"), Is.Empty);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Factura_al_contado_declara_la_forma_de_pago()
    {
        var xml = FacturaBoletaXmlBuilder.Generar(Factura(null, Linea(1, 118.00m)), EmpresaDePrueba());

        var terminos = xml.Root.Elements(Cac + "PaymentTerms").ToList();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(terminos, Has.Count.EqualTo(1));
            Assert.That(Valor(terminos[0], Cbc + "ID"), Is.EqualTo("FormaPago"));
            Assert.That(Valor(terminos[0], Cbc + "PaymentMeansID"), Is.EqualTo("Contado"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Factura_al_credito_declara_el_monto_pendiente_y_las_cuotas()
    {
        var comprobante = Factura(null, Linea(1, 300.00m));
        comprobante.FormaPago = FormaPago.Credito;
        comprobante.FechaVencimiento = new DateOnly(2027, 4, 15);
        comprobante.Cuotas =
        [
            new ComprobanteCuota { Numero = 1, Monto = 100.00m, FechaVencimiento = new DateOnly(2027, 2, 15) },
            new ComprobanteCuota { Numero = 2, Monto = 100.00m, FechaVencimiento = new DateOnly(2027, 3, 15) },
            new ComprobanteCuota { Numero = 3, Monto = 100.00m, FechaVencimiento = new DateOnly(2027, 4, 15) }
        ];

        var xml = FacturaBoletaXmlBuilder.Generar(comprobante, EmpresaDePrueba());

        var terminos = xml.Root.Elements(Cac + "PaymentTerms").ToList();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(EsquemasSunat.ValidarFactura(xml), Is.Empty);
            Assert.That(Valor(xml, Cbc + "DueDate"), Is.EqualTo("2027-04-15"));
            Assert.That(terminos.Select(t => Valor(t, Cbc + "PaymentMeansID")), Is.EqualTo(MediosDePagoAlCredito));
            Assert.That(Valor(terminos[0], Cbc + "Amount"), Is.EqualTo("300.00"));
            Assert.That(Valor(terminos[2], Cbc + "Amount"), Is.EqualTo("100.00"));
            Assert.That(Valor(terminos[2], Cbc + "PaymentDueDate"), Is.EqualTo("2027-03-15"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void La_boleta_no_lleva_forma_de_pago_y_admite_cliente_sin_documento()
    {
        var comprobante = Factura(null, Linea(1, 25.00m));
        comprobante.TipoDocumento = TipoDocumento.Boleta;
        comprobante.Serie = "B001";
        comprobante.ClienteTipoDocumento = TipoDocumentoIdentidad.SinDocumento;
        comprobante.ClienteNumeroDocumento = "-";
        comprobante.ClienteNombre = "CLIENTES VARIOS";
        comprobante.ClienteDireccion = null;

        var xml = FacturaBoletaXmlBuilder.Generar(comprobante, EmpresaDePrueba());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(EsquemasSunat.ValidarFactura(xml), Is.Empty);
            Assert.That(Valor(xml, Cbc + "InvoiceTypeCode"), Is.EqualTo("03"));
            Assert.That(Valor(xml, Cbc + "ID"), Is.EqualTo("B001-123"));
            Assert.That(xml.Root.Elements(Cac + "PaymentTerms"), Is.Empty);
            Assert.That(xml.Root.Element(Cac + "AccountingCustomerParty").Descendants(Cbc + "ID").First().Attribute("schemeID").Value, Is.EqualTo("0"));
            Assert.That(FacturaBoletaXmlBuilder.NombreArchivo(comprobante, EmpresaDePrueba()), Is.EqualTo("20123456789-03-B001-123"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Comprobante_mixto_informa_un_subtotal_por_cada_tributo()
    {
        var comprobante = Factura(null,
            Linea(1, 118.00m),
            Linea(1, 50.00m, TipoAfectacionIgv.Exonerado),
            Linea(1, 20.00m, TipoAfectacionIgv.Inafecto),
            Linea(2, 10.00m, "15"),
            Linea(3, 0.10m, bolsa: true));

        var xml = FacturaBoletaXmlBuilder.Generar(comprobante, EmpresaDePrueba());

        var subtotales = xml.Root.Element(Cac + "TaxTotal").Elements(Cac + "TaxSubtotal")
            .ToDictionary(
                s => Valor(s, Cac + "TaxCategory", Cac + "TaxScheme", Cbc + "ID"),
                s => (Base: Valor(s, Cbc + "TaxableAmount"), Monto: Valor(s, Cbc + "TaxAmount")));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(EsquemasSunat.ValidarFactura(xml), Is.Empty);
            Assert.That(subtotales[Tributo.Igv], Is.EqualTo(("100.25", "18.05")));
            Assert.That(subtotales[Tributo.Exonerado], Is.EqualTo(("50.00", "0.00")));
            Assert.That(subtotales[Tributo.Inafecto], Is.EqualTo(("20.00", "0.00")));
            Assert.That(subtotales[Tributo.Gratuito], Is.EqualTo(("20.00", "3.60")));
            Assert.That(subtotales[Tributo.Icbper], Is.EqualTo(((string)null, "1.50")));
            Assert.That(Valor(xml, Cac + "TaxTotal", Cbc + "TaxAmount"), Is.EqualTo("19.55"));
            Assert.That(Valor(xml, Cac + "LegalMonetaryTotal", Cbc + "PayableAmount"), Is.EqualTo("189.80"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void La_linea_gratuita_va_con_valor_unitario_cero_y_valor_referencial()
    {
        var xml = FacturaBoletaXmlBuilder.Generar(Factura(null, Linea(1, 118.00m), Linea(2, 10.00m, "15")), EmpresaDePrueba());

        var linea = xml.Root.Elements(Cac + "InvoiceLine").Last();
        var subtotal = linea.Element(Cac + "TaxTotal").Element(Cac + "TaxSubtotal");
        using (Assert.EnterMultipleScope())
        {
            Assert.That(Valor(linea, Cac + "Price", Cbc + "PriceAmount"), Is.EqualTo("0.00"));
            Assert.That(Valor(linea, Cac + "PricingReference", Cac + "AlternativeConditionPrice", Cbc + "PriceAmount"), Is.EqualTo("10.00"));
            Assert.That(Valor(linea, Cac + "PricingReference", Cac + "AlternativeConditionPrice", Cbc + "PriceTypeCode"), Is.EqualTo("02"));
            Assert.That(Valor(linea, Cbc + "LineExtensionAmount"), Is.EqualTo("20.00"));
            Assert.That(Valor(linea, Cac + "TaxTotal", Cbc + "TaxAmount"), Is.EqualTo("0.00"));
            Assert.That(Valor(subtotal, Cbc + "TaxAmount"), Is.EqualTo("3.60"));
            Assert.That(Valor(subtotal, Cac + "TaxCategory", Cbc + "Percent"), Is.EqualTo("18.00"));
            Assert.That(Valor(subtotal, Cac + "TaxCategory", Cac + "TaxScheme", Cbc + "ID"), Is.EqualTo("9996"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Los_descuentos_se_informan_por_item_y_a_nivel_global()
    {
        var comprobante = Factura(Igv18 with
        {
            DescuentoGlobalPorcentaje = 10m
        }, Linea(2, 118.00m, descuento: 10m));

        var xml = FacturaBoletaXmlBuilder.Generar(comprobante, EmpresaDePrueba());

        var global = xml.Root.Element(Cac + "AllowanceCharge");
        var porItem = xml.Root.Element(Cac + "InvoiceLine").Element(Cac + "AllowanceCharge");
        using (Assert.EnterMultipleScope())
        {
            Assert.That(EsquemasSunat.ValidarFactura(xml), Is.Empty);
            Assert.That(Valor(porItem, Cbc + "ChargeIndicator"), Is.EqualTo("false"));
            Assert.That(Valor(porItem, Cbc + "AllowanceChargeReasonCode"), Is.EqualTo("00"));
            Assert.That(Valor(porItem, Cbc + "MultiplierFactorNumeric"), Is.EqualTo("0.10000"));
            Assert.That(Valor(porItem, Cbc + "Amount"), Is.EqualTo("20.00"));
            Assert.That(Valor(porItem, Cbc + "BaseAmount"), Is.EqualTo("200.00"));
            Assert.That(Valor(global, Cbc + "AllowanceChargeReasonCode"), Is.EqualTo("02"));
            Assert.That(Valor(global, Cbc + "MultiplierFactorNumeric"), Is.EqualTo("0.10000"));
            Assert.That(Valor(global, Cbc + "Amount"), Is.EqualTo("18.00"));
            Assert.That(Valor(global, Cbc + "BaseAmount"), Is.EqualTo("180.00"));
            Assert.That(Valor(xml, Cac + "LegalMonetaryTotal", Cbc + "PayableAmount"), Is.EqualTo("191.16"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Todos_los_importes_llevan_la_moneda_del_comprobante()
    {
        var comprobante = new Comprobante
        {
            TipoDocumento = TipoDocumento.Factura,
            Serie = "F001",
            Numero = 7,
            Moneda = Moneda.Dolares,
            FechaEmision = new DateTime(2027, 2, 1, 9, 0, 0, DateTimeKind.Unspecified),
            ClienteTipoDocumento = TipoDocumentoIdentidad.Ruc,
            ClienteNumeroDocumento = "20987654321",
            ClienteNombre = "CLIENTE S.A."
        };
        ComprobanteCalculado.Aplicar(comprobante, [Linea(1, 250.75m)], Igv18);

        var xml = FacturaBoletaXmlBuilder.Generar(comprobante, EmpresaDePrueba());

        var monedas = xml.Descendants().Attributes("currencyID").Select(a => a.Value).Distinct().ToList();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(monedas, Is.EqualTo(SoloDolares));
            Assert.That(Valor(xml, Cbc + "Note"), Is.EqualTo("DOSCIENTOS CINCUENTA CON 75/100 DÓLARES AMERICANOS"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Las_notas_generan_su_estructura_y_esquema_oficial()
    {
        var notaDeCredito = Nota(TipoDocumento.NotaCredito, MotivoNotaCredito.AnulacionOperacion);
        var notaDeDebito = Nota(TipoDocumento.NotaDebito, MotivoNotaDebito.AumentoValor);
        var sinItems = Factura(null, Linea(1, 10m));
        sinItems.Items.Clear();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(EsquemasSunat.ValidarNotaCredito(FacturaBoletaXmlBuilder.Generar(notaDeCredito, EmpresaDePrueba())), Is.Empty);
            Assert.That(EsquemasSunat.ValidarNotaDebito(FacturaBoletaXmlBuilder.Generar(notaDeDebito, EmpresaDePrueba())), Is.Empty);
            Assert.That(() => FacturaBoletaXmlBuilder.Generar(sinItems, EmpresaDePrueba()), Throws.ArgumentException);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="tipo">Valor de entrada 'tipo'.</param>
    /// <param name="motivo">Valor de entrada 'motivo'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static Comprobante Nota(string tipo, string motivo)
    {
        var nota = Factura(null, Linea(1, 118m));
        nota.TipoDocumento = tipo;
        nota.DocModificadoTipo = TipoDocumento.Factura;
        nota.DocModificadoSerie = "F001";
        nota.DocModificadoNumero = 100;
        nota.MotivoCodigo = motivo;
        nota.MotivoDescripcion = "Corrección solicitada por el cliente";

        return nota;
    }
}