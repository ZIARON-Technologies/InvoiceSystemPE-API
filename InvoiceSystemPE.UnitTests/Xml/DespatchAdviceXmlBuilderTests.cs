using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Sunat.Ubl;
using InvoiceSystemPE.UnitTests.Submission;
using System.Xml.Linq;

namespace InvoiceSystemPE.UnitTests.Xml;

/// <summary>
/// XML de la GRE 2.0 con los datos que exigen las hojas de validación de SUNAT en cada caso
/// (público, privado, M1/L, motivos 02/03/04 y guía transportista).
/// </summary>
[TestFixture]
public class DespatchAdviceXmlBuilderTests
{
    private static readonly XNamespace Cac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";
    private static readonly XNamespace Cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";

    /// <summary>Transporte público: transportista con RUC y MTC, y fecha de entrega al transportista.</summary>
    [Test]
    public void Sender_public_carries_carrier_and_date_of_delivery()
    {
        var despatchAdvice = Base();
        despatchAdvice.CarrierRuc = "20601234565";
        despatchAdvice.CarrierLegalName = "TRANSPORTES ANDINOS S.A.C.";
        despatchAdvice.CarrierMtcRecord = "1500123ABC";
        despatchAdvice.Documents.Add(new DespatchAdviceRelatedDocument { Order = 1, DocumentType = "01", Number = "F001-123", IssuerRuc = "20123456789" });

        var xml = DespatchAdviceXmlBuilder.Generate(despatchAdvice, TestData.Company());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Value(xml, "IssueTime"), Is.EqualTo("10:30:00"));
            Assert.That(Value(xml, "TransportModeCode"), Is.EqualTo("01"));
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
    public void Sender_private_carries_vehicle_and_driver()
    {
        var despatchAdvice = Base();
        despatchAdvice.TransportMode = "02";
        despatchAdvice.VehiclePlate = "ABC123";
        despatchAdvice.DriverDocumentType = "1";
        despatchAdvice.DriverDocumentNumber = "45678912";
        despatchAdvice.DriverNames = "JUAN";
        despatchAdvice.DriverSurnames = "PÉREZ QUISPE";
        despatchAdvice.DriverLicense = "Q45678912";

        var xml = DespatchAdviceXmlBuilder.Generate(despatchAdvice, TestData.Company());
        var driver = xml.Descendants(Cac + "DriverPerson").Single();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(xml.Descendants(Cac + "TransitPeriod").Elements(Cbc + "StartDate").Single().Value, Is.EqualTo("2027-01-16"));
            Assert.That(xml.Descendants(Cac + "TransportEquipment").Elements(Cbc + "ID").Single().Value, Is.EqualTo("ABC123"));
            Assert.That(driver.Element(Cbc + "FirstName").Value, Is.EqualTo("JUAN"));
            Assert.That(driver.Element(Cbc + "FamilyName").Value, Is.EqualTo("PÉREZ QUISPE"));
            Assert.That(driver.Element(Cbc + "JobTitle").Value, Is.EqualTo("Principal"));
            Assert.That(driver.Element(Cbc + "ID").Attribute("schemeID").Value, Is.EqualTo("1"));
            Assert.That(xml.Descendants(Cac + "CarrierParty"), Is.Empty);
        }
    }

    /// <summary>Vehículo M1 o L: indicador de SUNAT y sin vehículo ni conductor.</summary>
    [Test]
    public void Vehicle_m_1_or_l_carries_the_indicator()
    {
        var despatchAdvice = Base();
        despatchAdvice.TransportMode = "02";
        despatchAdvice.LM1Vehicle = true;

        var xml = DespatchAdviceXmlBuilder.Generate(despatchAdvice, TestData.Company());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Value(xml, "SpecialInstructions"), Is.EqualTo("SUNAT_Envio_IndicadorTrasladoVehiculoM1L"));
            Assert.That(xml.Descendants(Cac + "TransportHandlingUnit"), Is.Empty);
            Assert.That(xml.Descendants(Cac + "DriverPerson"), Is.Empty);
        }
    }

    /// <summary>Motivos 02 (proveedor), 03 (comprador), 04 (establecimientos) y 13 (descripción).</summary>
    [Test]
    public void Each_reason_carries_its_data()
    {
        var purchase = Base();
        purchase.TransferReason = "02";
        purchase.ProviderDocumentType = "6";
        purchase.ProviderDocumentNumber = "20100070970";
        purchase.ProviderName = "PROVEEDOR S.A.";

        var thirdParties = Base();
        thirdParties.TransferReason = "03";
        thirdParties.BuyerDocumentType = "6";
        thirdParties.BuyerDocumentNumber = "20601234565";
        thirdParties.BuyerName = "COMPRADOR S.A.C.";

        var establishments = Base();
        establishments.TransferReason = "04";
        establishments.DepartureEstablishmentCode = "0000";
        establishments.ArrivalEstablishmentCode = "0001";

        var others = Base();
        others.TransferReason = "13";
        others.ReasonDescription = "Traslado a feria";

        var company = TestData.Company();
        var purchaseXml = DespatchAdviceXmlBuilder.Generate(purchase, company);
        var thirdPartiesXml = DespatchAdviceXmlBuilder.Generate(thirdParties, company);
        var establishmentsXml = DespatchAdviceXmlBuilder.Generate(establishments, company);
        var othersXml = DespatchAdviceXmlBuilder.Generate(others, company);
        var codes = establishmentsXml.Descendants(Cbc + "AddressTypeCode").ToList();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(purchaseXml.Descendants(Cac + "SellerSupplierParty").Descendants(Cbc + "ID").Single().Value, Is.EqualTo("20100070970"));
            Assert.That(thirdPartiesXml.Descendants(Cac + "BuyerCustomerParty").Descendants(Cbc + "ID").Single().Value, Is.EqualTo("20601234565"));
            Assert.That(codes.Select(c => c.Value), Is.EqualTo(["0001", "0000"]));
            Assert.That(codes.All(c => c.Attribute("listID").Value == company.Ruc), Is.True);
            Assert.That(Value(othersXml, "HandlingInstructions"), Is.EqualTo("Traslado a feria"));
        }
    }

    /// <summary>Guía transportista: remitente, pagador del flete, registro MTC, vehículo y conductor.</summary>
    [Test]
    public void Carrier_carries_sender_payer_and_vehicle()
    {
        var despatchAdvice = Base();
        despatchAdvice.Type = DespatchAdviceType.Carrier;
        despatchAdvice.Series = "V001";
        despatchAdvice.TransferReason = string.Empty;
        despatchAdvice.TransportMode = string.Empty;
        despatchAdvice.SenderDocumentType = "6";
        despatchAdvice.SenderDocumentNumber = "20100070970";
        despatchAdvice.SenderName = "SUPERMERCADOS PERUANOS S.A.";
        despatchAdvice.FreightPayer = "ThirdParty";
        despatchAdvice.PayerDocumentType = "6";
        despatchAdvice.PayerDocumentNumber = "20601234565";
        despatchAdvice.PayerName = "PAGADOR S.A.C.";
        despatchAdvice.CarrierMtcRecord = "1500999XYZ";
        despatchAdvice.VehiclePlate = "XYZ987";
        despatchAdvice.DriverDocumentType = "1";
        despatchAdvice.DriverDocumentNumber = "45678912";
        despatchAdvice.DriverNames = "JUAN";
        despatchAdvice.DriverSurnames = "PÉREZ";
        despatchAdvice.DriverLicense = "Q45678912";
        despatchAdvice.Documents.Add(new DespatchAdviceRelatedDocument { Order = 1, DocumentType = "09", Number = "T001-25", IssuerRuc = "20100070970" });

        var xml = DespatchAdviceXmlBuilder.Generate(despatchAdvice, TestData.Company());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Value(xml, "DespatchAdviceTypeCode"), Is.EqualTo("31"));
            Assert.That(xml.Descendants(Cac + "DespatchParty").Descendants(Cbc + "RegistrationName").Single().Value, Is.EqualTo("SUPERMERCADOS PERUANOS S.A."));
            Assert.That(Value(xml, "SpecialInstructions"), Is.EqualTo("SUNAT_Envio_IndicadorPagadorFlete_Tercero"));
            Assert.That(xml.Descendants(Cac + "OriginatorCustomerParty").Descendants(Cbc + "ID").Single().Value, Is.EqualTo("20601234565"));
            Assert.That(xml.Descendants(Cac + "CarrierParty").Descendants(Cbc + "CompanyID").Single().Value, Is.EqualTo("1500999XYZ"));
            Assert.That(xml.Descendants(Cac + "TransitPeriod"), Is.Not.Empty);
            Assert.That(xml.Descendants(Cbc + "HandlingCode"), Is.Empty);
            Assert.That(xml.Descendants(Cac + "TransportEquipment").Elements(Cbc + "ID").Single().Value, Is.EqualTo("XYZ987"));
        }
    }

    private static string Value(XDocument xml, string name)
    {
        return xml.Descendants(Cbc + name).First().Value;
    }

    private static DespatchAdvice Base()
    {
        return new DespatchAdvice
        {
            Type = DespatchAdviceType.Sender,
            Series = "T001",
            Number = 12,
            IssueDate = new DateTime(2027, 1, 15, 10, 30, 0, DateTimeKind.Unspecified),
            TransferStartDate = new DateTime(2027, 1, 16, 0, 0, 0, DateTimeKind.Unspecified),
            TransferReason = "01",
            TransportMode = "01",
            RecipientDocumentType = "6",
            RecipientDocumentNumber = "20100070970",
            RecipientName = "SUPERMERCADOS PERUANOS S.A.",
            DepartureAddress = "AV. LOS OLIVOS 123, MIRAFLORES",
            DepartureUbigeo = "150101",
            ArrivalAddress = "AV. GRAU 456, CALLAO",
            ArrivalUbigeo = "070101",
            GrossWeight = 850.5m,
            WeightUnit = "KGM",
            Observations = "Entregar en almacén 2",
            Items =
            [
                new DespatchAdviceLine { Order = 1, Code = "P001", Description = "CAJAS DE LECHE X 48", UnitOfMeasure = "BX", Quantity = 20 },
                new DespatchAdviceLine { Order = 2, Description = "BOLSAS DE AZÚCAR 50 KG", UnitOfMeasure = "NIU", Quantity = 8 }
            ]
        };
    }
}