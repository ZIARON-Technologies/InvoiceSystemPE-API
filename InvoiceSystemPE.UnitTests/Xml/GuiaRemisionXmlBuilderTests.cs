using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Sunat.Ubl;
using InvoiceSystemPE.UnitTests.Envio;
using System.Xml.Linq;

namespace InvoiceSystemPE.UnitTests.Xml;

/// <summary>
/// XML de la GRE 2.0 con los datos que exigen las hojas de validación de SUNAT en cada caso
/// (público, privado, M1/L, motivos 02/03/04 y guía transportista).
/// </summary>
[TestFixture]
public class GuiaRemisionXmlBuilderTests
{
    private static readonly XNamespace Cac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";
    private static readonly XNamespace Cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";

    /// <summary>Transporte público: transportista con RUC y MTC, y fecha de entrega al transportista.</summary>
    [Test]
    public void Remitente_publico_lleva_transportista_y_fecha_de_entrega()
    {
        var guia = Base();
        guia.TransportistaRuc = "20601234565";
        guia.TransportistaRazonSocial = "TRANSPORTES ANDINOS S.A.C.";
        guia.TransportistaRegistroMtc = "1500123ABC";
        guia.Documentos.Add(new GuiaRemisionDocumento { Orden = 1, TipoDocumento = "01", Numero = "F001-123", RucEmisor = "20123456789" });

        var xml = GuiaRemisionXmlBuilder.Generar(guia, DatosPrueba.Empresa());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Valor(xml, "IssueTime"), Is.EqualTo("10:30:00"));
            Assert.That(Valor(xml, "TransportModeCode"), Is.EqualTo("01"));
            Assert.That(xml.Descendants(Cac + "LoadingTransportEvent").Elements(Cbc + "OccurrenceDate").Single().Value, Is.EqualTo("2027-01-16"));
            Assert.That(xml.Descendants(Cac + "TransitPeriod"), Is.Empty);
            Assert.That(xml.Descendants(Cac + "CarrierParty").Descendants(Cbc + "CompanyID").Single().Value, Is.EqualTo("1500123ABC"));
            Assert.That(xml.Descendants(Cac + "DriverPerson"), Is.Empty);
            Assert.That(xml.Descendants(Cac + "AdditionalDocumentReference").Elements(Cbc + "DocumentTypeCode").Single().Value, Is.EqualTo("01"));
            Assert.That(xml.Descendants(Cac + "DeliveryAddress").Elements(Cbc + "ID").Single().Value, Is.EqualTo("070101"));
            Assert.That(xml.Descendants(Cac + "DespatchAddress").Elements(Cbc + "ID").Single().Value, Is.EqualTo("150101"));
        }
    }

    /// <summary>Transporte privado: vehículo, conductor con nombres y apellidos, y fecha de inicio del traslado.</summary>
    [Test]
    public void Remitente_privado_lleva_vehiculo_y_conductor()
    {
        var guia = Base();
        guia.ModalidadTransporte = "02";
        guia.VehiculoPlaca = "ABC123";
        guia.ConductorTipoDocumento = "1";
        guia.ConductorNumeroDocumento = "45678912";
        guia.ConductorNombres = "JUAN";
        guia.ConductorApellidos = "PÉREZ QUISPE";
        guia.ConductorLicencia = "Q45678912";

        var xml = GuiaRemisionXmlBuilder.Generar(guia, DatosPrueba.Empresa());
        var conductor = xml.Descendants(Cac + "DriverPerson").Single();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(xml.Descendants(Cac + "TransitPeriod").Elements(Cbc + "StartDate").Single().Value, Is.EqualTo("2027-01-16"));
            Assert.That(xml.Descendants(Cac + "TransportEquipment").Elements(Cbc + "ID").Single().Value, Is.EqualTo("ABC123"));
            Assert.That(conductor.Element(Cbc + "FirstName").Value, Is.EqualTo("JUAN"));
            Assert.That(conductor.Element(Cbc + "FamilyName").Value, Is.EqualTo("PÉREZ QUISPE"));
            Assert.That(conductor.Element(Cbc + "JobTitle").Value, Is.EqualTo("Principal"));
            Assert.That(conductor.Element(Cbc + "ID").Attribute("schemeID").Value, Is.EqualTo("1"));
            Assert.That(xml.Descendants(Cac + "CarrierParty"), Is.Empty);
        }
    }

    /// <summary>Vehículo M1 o L: indicador de SUNAT y sin vehículo ni conductor.</summary>
    [Test]
    public void Vehiculo_m1_o_l_lleva_el_indicador()
    {
        var guia = Base();
        guia.ModalidadTransporte = "02";
        guia.VehiculoM1L = true;

        var xml = GuiaRemisionXmlBuilder.Generar(guia, DatosPrueba.Empresa());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Valor(xml, "SpecialInstructions"), Is.EqualTo("SUNAT_Envio_IndicadorTrasladoVehiculoM1L"));
            Assert.That(xml.Descendants(Cac + "TransportHandlingUnit"), Is.Empty);
            Assert.That(xml.Descendants(Cac + "DriverPerson"), Is.Empty);
        }
    }

    /// <summary>Motivos 02 (proveedor), 03 (comprador), 04 (establecimientos) y 13 (descripción).</summary>
    [Test]
    public void Cada_motivo_lleva_sus_datos()
    {
        var compra = Base();
        compra.MotivoTraslado = "02";
        compra.ProveedorTipoDocumento = "6";
        compra.ProveedorNumeroDocumento = "20100070970";
        compra.ProveedorNombre = "PROVEEDOR S.A.";

        var terceros = Base();
        terceros.MotivoTraslado = "03";
        terceros.CompradorTipoDocumento = "6";
        terceros.CompradorNumeroDocumento = "20601234565";
        terceros.CompradorNombre = "COMPRADOR S.A.C.";

        var establecimientos = Base();
        establecimientos.MotivoTraslado = "04";
        establecimientos.CodigoEstablecimientoPartida = "0000";
        establecimientos.CodigoEstablecimientoLlegada = "0001";

        var otros = Base();
        otros.MotivoTraslado = "13";
        otros.DescripcionMotivo = "Traslado a feria";

        var empresa = DatosPrueba.Empresa();
        var xmlCompra = GuiaRemisionXmlBuilder.Generar(compra, empresa);
        var xmlTerceros = GuiaRemisionXmlBuilder.Generar(terceros, empresa);
        var xmlEstablecimientos = GuiaRemisionXmlBuilder.Generar(establecimientos, empresa);
        var xmlOtros = GuiaRemisionXmlBuilder.Generar(otros, empresa);
        var codigos = xmlEstablecimientos.Descendants(Cbc + "AddressTypeCode").ToList();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(xmlCompra.Descendants(Cac + "SellerSupplierParty").Descendants(Cbc + "ID").Single().Value, Is.EqualTo("20100070970"));
            Assert.That(xmlTerceros.Descendants(Cac + "BuyerCustomerParty").Descendants(Cbc + "ID").Single().Value, Is.EqualTo("20601234565"));
            Assert.That(codigos.Select(c => c.Value), Is.EqualTo(["0001", "0000"]));
            Assert.That(codigos.All(c => c.Attribute("listID").Value == empresa.Ruc), Is.True);
            Assert.That(Valor(xmlOtros, "HandlingInstructions"), Is.EqualTo("Traslado a feria"));
        }
    }

    /// <summary>Guía transportista: remitente, pagador del flete, registro MTC, vehículo y conductor.</summary>
    [Test]
    public void Transportista_lleva_remitente_pagador_y_vehiculo()
    {
        var guia = Base();
        guia.Tipo = TipoGuiaRemision.Transportista;
        guia.Serie = "V001";
        guia.MotivoTraslado = string.Empty;
        guia.ModalidadTransporte = string.Empty;
        guia.RemitenteTipoDocumento = "6";
        guia.RemitenteNumeroDocumento = "20100070970";
        guia.RemitenteNombre = "SUPERMERCADOS PERUANOS S.A.";
        guia.PagadorFlete = "Tercero";
        guia.PagadorTipoDocumento = "6";
        guia.PagadorNumeroDocumento = "20601234565";
        guia.PagadorNombre = "PAGADOR S.A.C.";
        guia.TransportistaRegistroMtc = "1500999XYZ";
        guia.VehiculoPlaca = "XYZ987";
        guia.ConductorTipoDocumento = "1";
        guia.ConductorNumeroDocumento = "45678912";
        guia.ConductorNombres = "JUAN";
        guia.ConductorApellidos = "PÉREZ";
        guia.ConductorLicencia = "Q45678912";
        guia.Documentos.Add(new GuiaRemisionDocumento { Orden = 1, TipoDocumento = "09", Numero = "T001-25", RucEmisor = "20100070970" });

        var xml = GuiaRemisionXmlBuilder.Generar(guia, DatosPrueba.Empresa());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Valor(xml, "DespatchAdviceTypeCode"), Is.EqualTo("31"));
            Assert.That(xml.Descendants(Cac + "DespatchParty").Descendants(Cbc + "RegistrationName").Single().Value, Is.EqualTo("SUPERMERCADOS PERUANOS S.A."));
            Assert.That(Valor(xml, "SpecialInstructions"), Is.EqualTo("SUNAT_Envio_IndicadorPagadorFlete_Tercero"));
            Assert.That(xml.Descendants(Cac + "OriginatorCustomerParty").Descendants(Cbc + "ID").Single().Value, Is.EqualTo("20601234565"));
            Assert.That(xml.Descendants(Cac + "CarrierParty").Descendants(Cbc + "CompanyID").Single().Value, Is.EqualTo("1500999XYZ"));
            Assert.That(xml.Descendants(Cac + "TransitPeriod"), Is.Not.Empty);
            Assert.That(xml.Descendants(Cbc + "HandlingCode"), Is.Empty);
            Assert.That(xml.Descendants(Cac + "TransportEquipment").Elements(Cbc + "ID").Single().Value, Is.EqualTo("XYZ987"));
        }
    }

    private static string Valor(XDocument xml, string nombre)
    {
        return xml.Descendants(Cbc + nombre).First().Value;
    }

    private static GuiaRemision Base()
    {
        return new GuiaRemision
        {
            Tipo = TipoGuiaRemision.Remitente,
            Serie = "T001",
            Numero = 12,
            FechaEmision = new DateTime(2027, 1, 15, 10, 30, 0, DateTimeKind.Unspecified),
            FechaInicioTraslado = new DateTime(2027, 1, 16, 0, 0, 0, DateTimeKind.Unspecified),
            MotivoTraslado = "01",
            ModalidadTransporte = "01",
            DestinatarioTipoDocumento = "6",
            DestinatarioNumeroDocumento = "20100070970",
            DestinatarioNombre = "SUPERMERCADOS PERUANOS S.A.",
            DireccionPartida = "AV. LOS OLIVOS 123, MIRAFLORES",
            UbigeoPartida = "150101",
            DireccionLlegada = "AV. GRAU 456, CALLAO",
            UbigeoLlegada = "070101",
            PesoBruto = 850.5m,
            UnidadPeso = "KGM",
            Observaciones = "Entregar en almacén 2",
            Items =
            [
                new GuiaRemisionItem { Orden = 1, Codigo = "P001", Descripcion = "CAJAS DE LECHE X 48", UnidadMedida = "BX", Cantidad = 20 },
                new GuiaRemisionItem { Orden = 2, Descripcion = "BOLSAS DE AZÚCAR 50 KG", UnidadMedida = "NIU", Cantidad = 8 }
            ]
        };
    }
}