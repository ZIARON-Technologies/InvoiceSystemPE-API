using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Sunat.Ubl;
using System.Xml.Linq;

namespace InvoiceSystemPE.UnitTests.Xml;

/// <summary>
/// Resumen diario (RC) y comunicación de baja (RA): estructura que SUNAT puede leer (error 0306 si no) y XSD oficial.
/// </summary>
[TestFixture]
public class LotesXmlBuilderTests
{
    /// <summary>Componentes propios de SUNAT.</summary>
    private static readonly XNamespace Sac = "urn:sunat:names:specification:ubl:peru:schema:xsd:SunatAggregateComponents-1";

    /// <summary>Componentes básicos UBL.</summary>
    private static readonly XNamespace Cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";

    /// <summary>Componentes agregados UBL.</summary>
    private static readonly XNamespace Cac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";

    /// <summary>Empresa emisora de prueba.</summary>
    private static readonly Empresa Emisor = new() { Id = 1, Ruc = "20000000001", RazonSocial = "EMPRESA DE PRUEBA S.A.C." };

    /// <summary>La baja de una factura cumple el XSD y usa las líneas sac:VoidedDocumentsLine.</summary>
    [Test]
    public void Comunicacion_de_baja_cumple_el_esquema_de_SUNAT()
    {
        var factura = new Comprobante { Id = 10, TipoDocumento = "01", Serie = "F001", Numero = 3, Moneda = "PEN", Total = 100m };
        var baja = new ComunicacionBaja { Identificador = "RA-20261226-1", FechaReferencia = new DateOnly(2026, 12, 26), FechaGeneracion = new DateOnly(2026, 12, 26) };
        baja.Detalles.Add(new ComunicacionBajaDetalle { Id = 1, Comprobante = factura, Motivo = "ERROR EN LA EMISION" });

        var xml = LotesXmlBuilder.Generar(baja, Emisor);
        var linea = xml.Root.Element(Sac + "VoidedDocumentsLine");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(EsquemasSunat.ValidarBaja(xml), Is.Empty);
            Assert.That(linea, Is.Not.Null);
            Assert.That(linea.Element(Sac + "DocumentSerialID")?.Value, Is.EqualTo("F001"));
            Assert.That(linea.Element(Sac + "DocumentNumberID")?.Value, Is.EqualTo("3"));
            Assert.That(linea.Element(Sac + "VoidReasonDescription")?.Value, Is.EqualTo("ERROR EN LA EMISION"));
        }
    }

    /// <summary>El resumen que anula una boleta sin cliente cumple el XSD, con estado 3, total, importe gravado e IGV.</summary>
    [Test]
    public void Resumen_para_anular_boleta_sin_cliente_cumple_el_esquema_de_SUNAT()
    {
        var boleta = new Comprobante
        {
            Id = 20,
            TipoDocumento = "03",
            Serie = "B001",
            Numero = 1,
            Moneda = "PEN",
            ClienteTipoDocumento = "0",
            ClienteNumeroDocumento = "-",
            TotalGravado = 25.42m,
            TotalIgv = 4.58m,
            PorcentajeIgv = 18m,
            Total = 30m
        };
        var resumen = new ResumenDiario { Identificador = "RC-20261226-1", FechaReferencia = new DateOnly(2026, 12, 26), FechaGeneracion = new DateOnly(2026, 12, 26) };
        resumen.Detalles.Add(new ResumenDiarioDetalle { Id = 1, Comprobante = boleta, Condicion = CondicionResumen.Anular });

        var xml = LotesXmlBuilder.Generar(resumen, Emisor);
        var linea = xml.Root.Element(Sac + "SummaryDocumentsLine");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(EsquemasSunat.ValidarResumen(xml), Is.Empty);
            Assert.That(linea, Is.Not.Null);
            Assert.That(linea.Element(Cbc + "ID")?.Value, Is.EqualTo("B001-1"));
            Assert.That(linea.Element(Cac + "AccountingCustomerParty"), Is.Null, "Sin cliente identificado no lleva cliente.");
            Assert.That(linea.Element(Cac + "Status")?.Element(Cbc + "ConditionCode")?.Value, Is.EqualTo("3"));
            Assert.That(linea.Element(Sac + "TotalAmount")?.Value, Is.EqualTo("30.00"));
            Assert.That(linea.Element(Sac + "BillingPayment")?.Element(Cbc + "InstructionID")?.Value, Is.EqualTo("01"));
            Assert.That(linea.Element(Cac + "TaxTotal")?.Element(Cbc + "TaxAmount")?.Value, Is.EqualTo("4.58"));
            Assert.That(linea.Descendants(Cbc + "Percent").Single().Value, Is.EqualTo("18.00"), "Sin la tasa del IGV, SUNAT rechaza con 2992.");
        }
    }

    /// <summary>Una nota de boleta con cliente lleva el cliente y el documento que modifica, y cumple el XSD.</summary>
    [Test]
    public void Resumen_de_nota_de_boleta_con_cliente_cumple_el_esquema_de_SUNAT()
    {
        var nota = new Comprobante
        {
            Id = 30,
            TipoDocumento = "07",
            Serie = "BC01",
            Numero = 1,
            Moneda = "PEN",
            ClienteTipoDocumento = "1",
            ClienteNumeroDocumento = "12345678",
            DocModificadoTipo = "03",
            DocModificadoSerie = "B001",
            DocModificadoNumero = 2,
            TotalGravado = 677.97m,
            TotalExonerado = 50m,
            TotalIgv = 122.03m,
            PorcentajeIgv = 18m,
            Total = 850m
        };
        var resumen = new ResumenDiario { Identificador = "RC-20261226-2", FechaReferencia = new DateOnly(2026, 12, 26), FechaGeneracion = new DateOnly(2026, 12, 26) };
        resumen.Detalles.Add(new ResumenDiarioDetalle { Id = 1, Comprobante = nota, Condicion = CondicionResumen.Anular });

        var xml = LotesXmlBuilder.Generar(resumen, Emisor);
        var linea = xml.Root.Element(Sac + "SummaryDocumentsLine");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(EsquemasSunat.ValidarResumen(xml), Is.Empty);
            Assert.That(linea.Element(Cac + "AccountingCustomerParty")?.Element(Cbc + "CustomerAssignedAccountID")?.Value, Is.EqualTo("12345678"));
            Assert.That(linea.Element(Cac + "BillingReference")?.Element(Cac + "InvoiceDocumentReference")?.Element(Cbc + "ID")?.Value, Is.EqualTo("B001-2"));
            Assert.That(linea.Elements(Sac + "BillingPayment").Select(p => p.Element(Cbc + "InstructionID").Value), Is.EqualTo(["01", "02"]));
        }
    }
}