using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Calculo;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Validacion;
using InvoiceSystemPE.Sunat.Ubl;
using System.Xml.Linq;

namespace InvoiceSystemPE.UnitTests.Xml;

/// <summary>
/// Operaciones tributarias de la factura: exportación, detracción, percepción, retención del IGV y anticipos. Cada caso
/// comprueba el cálculo, las reglas y que el XML cumpla el esquema oficial de SUNAT.
/// </summary>
[TestFixture]
public class OperacionesTributariasTests
{
    private static readonly XNamespace Cac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";

    private static readonly XNamespace Cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";

    private static readonly ParametrosCalculo Igv18 = new(PorcentajeIgv: 18m, IcbperPorBolsa: 0.50m);

    /// <summary>Detracción del 12 % de S/ 1,180: S/ 142 redondeado, con cuenta, leyenda 2006 y XML válido.</summary>
    [Test]
    public void Detraccion_calcula_el_monto_y_genera_su_estructura()
    {
        var factura = Factura(1180m);
        factura.TipoOperacion = TipoOperacion.SujetaDetraccion;
        OperacionesTributarias.AplicarDetraccion(factura, "037", 12m, "00-123-456789", "001");

        var xml = FacturaBoletaXmlBuilder.Generar(factura, Empresa());
        var medio = xml.Root.Element(Cac + "PaymentMeans");
        var terminos = xml.Root.Elements(Cac + "PaymentTerms").First(t => t.Element(Cbc + "ID")?.Value == "Detraccion");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(factura.DetraccionMonto, Is.EqualTo(142m));
            Assert.That(ValidadorComprobante.Validar(factura, Empresa()), Is.Empty);
            Assert.That(EsquemasSunat.ValidarFactura(xml), Is.Empty);
            Assert.That(medio?.Element(Cac + "PayeeFinancialAccount")?.Element(Cbc + "ID")?.Value, Is.EqualTo("00-123-456789"));
            Assert.That(terminos.Element(Cbc + "PaymentMeansID")?.Value, Is.EqualTo("037"));
            Assert.That(terminos.Element(Cbc + "Amount")?.Value, Is.EqualTo("142.00"));
            Assert.That(Leyendas(xml), Does.Contain(Leyenda.OperacionSujetaDetraccion));
        }
    }

    /// <summary>La detracción exige la cuenta y el tipo de operación 1001.</summary>
    [Test]
    public void Detraccion_sin_cuenta_o_sin_tipo_de_operacion_no_pasa()
    {
        var sinCuenta = Factura(1180m);
        sinCuenta.TipoOperacion = TipoOperacion.SujetaDetraccion;
        OperacionesTributarias.AplicarDetraccion(sinCuenta, "037", 12m, null, "001");
        var sinTipo = Factura(1180m);
        OperacionesTributarias.AplicarDetraccion(sinTipo, "037", 12m, "00-123-456789", "001");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Campos(sinCuenta), Does.Contain("detraccion.cuenta"));
            Assert.That(Campos(sinTipo), Does.Contain("detraccion"));
        }
    }

    /// <summary>Percepción del 2 %: cargo 51, importe total con percepción, leyenda 2000 y XML válido.</summary>
    [Test]
    public void Percepcion_calcula_el_cargo_y_genera_su_estructura()
    {
        var factura = Factura(1000m);
        factura.TipoOperacion = TipoOperacion.SujetaPercepcion;
        OperacionesTributarias.AplicarPercepcion(factura, CargoDescuento.PercepcionVentaInterna);

        var xml = FacturaBoletaXmlBuilder.Generar(factura, Empresa());
        var cargo = xml.Root.Elements(Cac + "AllowanceCharge").Single(a => a.Element(Cbc + "AllowanceChargeReasonCode")?.Value == "51");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(factura.PercepcionMonto, Is.EqualTo(20m));
            Assert.That(factura.PercepcionTotal, Is.EqualTo(1020m));
            Assert.That(ValidadorComprobante.Validar(factura, Empresa()), Is.Empty);
            Assert.That(EsquemasSunat.ValidarFactura(xml), Is.Empty);
            Assert.That(cargo.Element(Cbc + "ChargeIndicator")?.Value, Is.EqualTo("true"));
            Assert.That(cargo.Element(Cbc + "Amount")?.Value, Is.EqualTo("20.00"));
            Assert.That(Leyendas(xml), Does.Contain(Leyenda.ComprobantePercepcion));
        }
    }

    /// <summary>La percepción solo se emite al contado.</summary>
    [Test]
    public void Percepcion_al_credito_no_pasa()
    {
        var factura = Factura(1000m);
        factura.TipoOperacion = TipoOperacion.SujetaPercepcion;
        factura.FormaPago = FormaPago.Credito;
        factura.Cuotas = [new ComprobanteCuota { Numero = 1, Monto = 1000m, FechaVencimiento = new DateOnly(2027, 2, 15) }];
        OperacionesTributarias.AplicarPercepcion(factura, CargoDescuento.PercepcionVentaInterna);

        Assert.That(Campos(factura), Does.Contain("formaPago"));
    }

    /// <summary>Retención del 3 %: descuento 62, neto pendiente sin la retención y XML válido.</summary>
    [Test]
    public void Retencion_calcula_el_descuento_y_el_neto_pendiente()
    {
        var factura = Factura(1180m);
        OperacionesTributarias.AplicarRetencion(factura);
        factura.FormaPago = FormaPago.Credito;
        factura.Cuotas = [new ComprobanteCuota { Numero = 1, Monto = 1144.60m, FechaVencimiento = new DateOnly(2027, 2, 15) }];

        var xml = FacturaBoletaXmlBuilder.Generar(factura, Empresa());
        var descuento = xml.Root.Elements(Cac + "AllowanceCharge").Single(a => a.Element(Cbc + "AllowanceChargeReasonCode")?.Value == "62");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(factura.RetencionMonto, Is.EqualTo(35.40m));
            Assert.That(OperacionesTributarias.NetoPendiente(factura), Is.EqualTo(1144.60m));
            Assert.That(ValidadorComprobante.Validar(factura, Empresa()), Is.Empty);
            Assert.That(EsquemasSunat.ValidarFactura(xml), Is.Empty);
            Assert.That(descuento.Element(Cbc + "ChargeIndicator")?.Value, Is.EqualTo("false"));
            Assert.That(descuento.Element(Cbc + "Amount")?.Value, Is.EqualTo("35.40"));
        }
    }

    /// <summary>La retención no se aplica a operaciones de hasta S/ 700.</summary>
    [Test]
    public void Retencion_de_hasta_700_soles_no_pasa()
    {
        var factura = Factura(500m);
        OperacionesTributarias.AplicarRetencion(factura);

        Assert.That(Campos(factura), Does.Contain("retencion"));
    }

    /// <summary>
    /// Anticipo gravado de S/ 236 sobre una venta de S/ 1,180: IGV sobre S/ 800, importe a pagar S/ 944 y estructura
    /// del anticipo (referencia, pago anticipado y descuento 04).
    /// </summary>
    [Test]
    public void Anticipos_reducen_la_base_y_el_importe_a_pagar()
    {
        var factura = Factura(1180m);
        factura.Anticipos =
        [
            new ComprobanteAnticipo
            {
                Orden = 1, TipoDocumento = TipoDocumento.Factura, SerieNumero = "F001-10", FechaPago = new DateOnly(2027, 1, 5),
                Total = 236m, Gravado = 200m
            }
        ];
        OperacionesTributarias.AplicarAnticipos(factura);

        var xml = FacturaBoletaXmlBuilder.Generar(factura, Empresa());
        var totales = xml.Root.Element(Cac + "LegalMonetaryTotal");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(factura.TotalIgv, Is.EqualTo(144m));
            Assert.That(factura.TotalPrecioVenta, Is.EqualTo(1180m));
            Assert.That(factura.Total, Is.EqualTo(944m));
            Assert.That(ValidadorComprobante.Validar(factura, Empresa()), Is.Empty);
            Assert.That(EsquemasSunat.ValidarFactura(xml), Is.Empty);
            Assert.That(totales?.Element(Cbc + "PrepaidAmount")?.Value, Is.EqualTo("236.00"));
            Assert.That(totales?.Element(Cbc + "PayableAmount")?.Value, Is.EqualTo("944.00"));
            Assert.That(xml.Root.Element(Cac + "PrepaidPayment")?.Element(Cbc + "PaidAmount")?.Value, Is.EqualTo("236.00"));
            Assert.That(xml.Root.Elements(Cac + "AllowanceCharge").Any(a => a.Element(Cbc + "AllowanceChargeReasonCode")?.Value == CargoDescuento.AnticipoGravado));
        }
    }

    /// <summary>Un anticipo mayor que la venta no pasa.</summary>
    [Test]
    public void Anticipo_mayor_que_la_venta_no_pasa()
    {
        var factura = Factura(118m);
        factura.Anticipos =
        [
            new ComprobanteAnticipo
            {
                Orden = 1, TipoDocumento = TipoDocumento.Factura, SerieNumero = "F001-10", FechaPago = new DateOnly(2027, 1, 5),
                Total = 236m, Gravado = 200m
            }
        ];
        OperacionesTributarias.AplicarAnticipos(factura);

        Assert.That(Campos(factura), Does.Contain("anticipos"));
    }

    /// <summary>Exportación de bienes: ítems 40, cliente no domiciliado, sin IGV y XML válido.</summary>
    [Test]
    public void Exportacion_no_lleva_igv_y_cumple_el_esquema()
    {
        var factura = Factura(500m, TipoAfectacionIgv.Exportacion);
        factura.TipoOperacion = TipoOperacion.ExportacionBienes;
        factura.ClienteTipoDocumento = TipoDocumentoIdentidad.Pasaporte;
        factura.ClienteNumeroDocumento = "AB123456";
        factura.ClienteNombre = "FOREIGN BUYER LLC";
        OperacionesTributarias.AplicarAnticipos(factura);

        var xml = FacturaBoletaXmlBuilder.Generar(factura, Empresa());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(factura.TotalIgv, Is.Zero);
            Assert.That(factura.TotalExportacion, Is.EqualTo(500m));
            Assert.That(ValidadorComprobante.Validar(factura, Empresa()), Is.Empty);
            Assert.That(EsquemasSunat.ValidarFactura(xml), Is.Empty);
        }
    }

    /// <summary>En una exportación todos los ítems van como exportación, y el cliente no tiene RUC.</summary>
    [Test]
    public void Exportacion_con_item_gravado_o_cliente_con_ruc_no_pasa()
    {
        var factura = Factura(500m);
        factura.TipoOperacion = TipoOperacion.ExportacionBienes;

        Assert.That(Campos(factura), Has.Some.StartsWith("items["));
    }

    /// <summary>La boleta no admite estas operaciones.</summary>
    [Test]
    public void La_boleta_no_admite_operaciones_tributarias()
    {
        var boleta = Factura(1180m);
        boleta.TipoDocumento = TipoDocumento.Boleta;
        boleta.Serie = "B001";
        OperacionesTributarias.AplicarRetencion(boleta);

        Assert.That(Campos(boleta), Does.Contain("tipoOperacion"));
    }

    private static Empresa Empresa()
    {
        return new()
        {
            Ruc = "20123456786",
            RazonSocial = "EMPRESA DE PRUEBA S.A.C.",
            Direccion = "AV. LOS OLIVOS 123",
            Departamento = "LIMA",
            Provincia = "LIMA",
            Distrito = "MIRAFLORES",
            Ubigeo = "150122",
            CuentaDetracciones = "00-123-456789"
        };
    }

    private static Comprobante Factura(decimal precio, string afectacion = TipoAfectacionIgv.Gravado)
    {
        var comprobante = new Comprobante
        {
            TipoDocumento = TipoDocumento.Factura,
            Serie = "F001",
            Numero = 50,
            FechaEmision = new DateTime(2027, 1, 15, 10, 0, 0, DateTimeKind.Unspecified),
            ClienteTipoDocumento = TipoDocumentoIdentidad.Ruc,
            ClienteNumeroDocumento = "20987654326",
            ClienteNombre = "CLIENTE DE PRUEBA S.A.",
            ClienteDireccion = "JR. LA UNIÓN 456"
        };
        ComprobanteCalculado.Aplicar(comprobante,
            [new LineaVenta(new ItemVenta(1, precio, afectacion), "Producto de prueba", Codigo: "P001")], Igv18);
        OperacionesTributarias.AplicarAnticipos(comprobante);

        return comprobante;
    }

    private static List<string> Campos(Comprobante comprobante)
    {
        return [.. ValidadorComprobante.Validar(comprobante, Empresa()).Select(e => e.Campo)];
    }

    private static List<string> Leyendas(XDocument xml)
    {
        return [.. xml.Root.Elements(Cbc + "Note").Select(n => (string)n.Attribute("languageLocaleID"))];
    }
}