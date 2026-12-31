using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using System.Globalization;
using System.Xml.Linq;

namespace InvoiceSystemPE.Sunat.Ubl;

/// <summary>
/// Construye el documento UBL 2.1 <c>DespatchAdvice</c> de una GRE 2.0 (remitente 09 o transportista 31) antes de
/// firmarlo, según las hojas "Guía-Remitente2_0" y "Guía-Transportista2_0" de SUNAT. El orden de los elementos sigue
/// el XSD oficial <c>UBL-DespatchAdvice-2.1</c>.
/// </summary>
public static class DespatchAdviceXmlBuilder
{
    /// <summary>Id de la firma digital (cac:Signature apunta a ella).</summary>
    public const string IdSignature = "SignatureGRE";

    private const string Mode01 = "01";
    private const string Mode02 = "02";
    private const string SunatAgency = "PE:SUNAT";
    private const string AgencyAttribute = "listAgencyName";
    private const string ListNameAttribute = "listName";
    private const string ListUriAttribute = "listURI";
    private const string IdentificationElement = "PartyIdentification";
    private const string IdentityDocumentName = "Documento de Identidad";
    private const string Catalog06Uri = "urn:pe:gob:sunat:cpe:see:gem:catalogs:catalogo06";

    private static readonly XNamespace Root = "urn:oasis:names:specification:ubl:schema:xsd:DespatchAdvice-2";
    private static readonly XNamespace Cac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";
    private static readonly XNamespace Cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";
    private static readonly XNamespace Ext = "urn:oasis:names:specification:ubl:schema:xsd:CommonExtensionComponents-2";
    private static readonly XNamespace Ds = "http://www.w3.org/2000/09/xmldsig#";

    /// <summary>Nombre del archivo XML: RUC-TT-SERIE-NUMERO.</summary>
    /// <param name="despatchAdvice">Guía.</param>
    /// <param name="company">Empresa emisora.</param>
    /// <returns>Nombre sin extensión.</returns>
    public static string FileName(DespatchAdvice despatchAdvice, Company company)
    {
        return $"{company.Ruc}-{(byte)despatchAdvice.Type:00}-{despatchAdvice.Series}-{despatchAdvice.Number.ToString(CultureInfo.InvariantCulture)}";
    }

    /// <summary>Genera el XML sin firmar.</summary>
    /// <param name="despatchAdvice">Guía con sus bienes y documentos relacionados.</param>
    /// <param name="company">Empresa emisora.</param>
    /// <returns>Documento XML.</returns>
    public static XDocument Generate(DespatchAdvice despatchAdvice, Company company)
    {
        ArgumentNullException.ThrowIfNull(despatchAdvice);
        ArgumentNullException.ThrowIfNull(company);
        if (despatchAdvice.Items.Count == 0)
        {
            throw new ArgumentException(AppResponseMessages.TechnicalErrors.Message119, nameof(despatchAdvice));
        }

        var isSender = despatchAdvice.Type == DespatchAdviceType.Sender;
        var issuance = despatchAdvice.IssueDate == default ? despatchAdvice.CreatedAt : despatchAdvice.IssueDate;

        var root = new XElement(Root + "DespatchAdvice",
            new XAttribute(XNamespace.Xmlns + "cac", Cac),
            new XAttribute(XNamespace.Xmlns + "cbc", Cbc),
            new XAttribute(XNamespace.Xmlns + "ds", Ds),
            new XAttribute(XNamespace.Xmlns + "ext", Ext),
            new XElement(Ext + "UBLExtensions", new XElement(Ext + "UBLExtension", new XElement(Ext + "ExtensionContent"))),
            new XElement(Cbc + "UBLVersionID", "2.1"),
            new XElement(Cbc + "CustomizationID", "2.0"),
            new XElement(Cbc + "ID", $"{despatchAdvice.Series}-{despatchAdvice.Number.ToString(CultureInfo.InvariantCulture)}"),
            new XElement(Cbc + "IssueDate", issuance.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
            new XElement(Cbc + "IssueTime", issuance.ToString("HH:mm:ss", CultureInfo.InvariantCulture)),
            new XElement(Cbc + "DespatchAdviceTypeCode",
                new XAttribute(AgencyAttribute, SunatAgency),
                new XAttribute(ListNameAttribute, "Tipo de Documento"),
                new XAttribute(ListUriAttribute, "urn:pe:gob:sunat:cpe:see:gem:catalogs:catalogo01"),
                ((byte)despatchAdvice.Type).ToString("00", CultureInfo.InvariantCulture)),
            string.IsNullOrWhiteSpace(despatchAdvice.Observations) ? null : new XElement(Cbc + "Note", new XCData(despatchAdvice.Observations)),
            despatchAdvice.Documents.OrderBy(d => d.Order).Select(RelatedDocument),
            Signature(company),
            Part("DespatchSupplierParty", IdentityDocumentType.Ruc, company.Ruc, company.LegalName),
            Part("DeliveryCustomerParty", despatchAdvice.RecipientDocumentType, despatchAdvice.RecipientDocumentNumber, despatchAdvice.RecipientName),
            string.IsNullOrWhiteSpace(despatchAdvice.BuyerDocumentNumber)
                ? null
                : Part("BuyerCustomerParty", despatchAdvice.BuyerDocumentType, despatchAdvice.BuyerDocumentNumber, despatchAdvice.BuyerName),
            string.IsNullOrWhiteSpace(despatchAdvice.ProviderDocumentNumber)
                ? null
                : Part("SellerSupplierParty", despatchAdvice.ProviderDocumentType, despatchAdvice.ProviderDocumentNumber, despatchAdvice.ProviderName),
            string.IsNullOrWhiteSpace(despatchAdvice.PayerDocumentNumber)
                ? null
                : Part("OriginatorCustomerParty", despatchAdvice.PayerDocumentType, despatchAdvice.PayerDocumentNumber, despatchAdvice.PayerName),
            isSender ? SenderSubmission(despatchAdvice, company) : CarrierSubmission(despatchAdvice, company),
            despatchAdvice.Items.OrderBy(x => x.Order).Select(Line));

        return new XDocument(new XDeclaration("1.0", "UTF-8", null), root);
    }

    private static XElement SenderSubmission(DespatchAdvice despatchAdvice, Company company)
    {
        var publicValue = despatchAdvice.TransportMode == Mode01;
        var withCarrier = publicValue && !despatchAdvice.LM1Vehicle && !string.IsNullOrWhiteSpace(despatchAdvice.CarrierRuc);
        var withVehicle = despatchAdvice.TransportMode == Mode02 && !despatchAdvice.LM1Vehicle && !string.IsNullOrWhiteSpace(despatchAdvice.VehiclePlate);

        return new XElement(Cac + "Shipment",
            new XElement(Cbc + "ID", "SUNAT_Envio"),
            new XElement(Cbc + "HandlingCode",
                new XAttribute(AgencyAttribute, SunatAgency),
                new XAttribute(ListNameAttribute, "Motivo de traslado"),
                new XAttribute(ListUriAttribute, "urn:pe:gob:sunat:cpe:see:gem:catalogs:catalogo20"),
                despatchAdvice.TransferReason),
            string.IsNullOrWhiteSpace(despatchAdvice.ReasonDescription) ? null : new XElement(Cbc + "HandlingInstructions", despatchAdvice.ReasonDescription),
            Weight(despatchAdvice),
            despatchAdvice.LM1Vehicle ? new XElement(Cbc + "SpecialInstructions", "SUNAT_Envio_IndicadorTrasladoVehiculoM1L") : null,
            new XElement(Cac + "ShipmentStage",
                Mode(despatchAdvice.TransportMode),
                publicValue ? null : Period(despatchAdvice.TransferStartDate),
                withCarrier
                    ? Carrier(despatchAdvice.CarrierRuc, despatchAdvice.CarrierLegalName, despatchAdvice.CarrierMtcRecord)
                    : null,
                publicValue
                    ? new XElement(Cac + "LoadingTransportEvent", new XElement(Cbc + "OccurrenceDate", Date(despatchAdvice.TransferStartDate)))
                    : null,
                withVehicle ? Driver(despatchAdvice) : null),
            Delivery(despatchAdvice, company, null),
            withVehicle ? Vehicle(despatchAdvice.VehiclePlate) : null);
    }

    private static XElement CarrierSubmission(DespatchAdvice despatchAdvice, Company company)
    {
        var payer = despatchAdvice.FreightPayer == "ThirdParty"
            ? "SUNAT_Envio_IndicadorPagadorFlete_Tercero"
            : "SUNAT_Envio_IndicadorPagadorFlete_Remitente";

        return new XElement(Cac + "Shipment",
            new XElement(Cbc + "ID", "SUNAT_Envio"),
            Weight(despatchAdvice),
            new XElement(Cbc + "SpecialInstructions", payer),
            new XElement(Cac + "ShipmentStage",
                Period(despatchAdvice.TransferStartDate),
                string.IsNullOrWhiteSpace(despatchAdvice.CarrierMtcRecord)
                    ? null
                    : Carrier(company.Ruc, company.LegalName, despatchAdvice.CarrierMtcRecord),
                Driver(despatchAdvice)),
            Delivery(despatchAdvice, company, Part("DespatchParty", despatchAdvice.SenderDocumentType, despatchAdvice.SenderDocumentNumber, despatchAdvice.SenderName, withoutEnvelope: true)),
            Vehicle(despatchAdvice.VehiclePlate));
    }

    private static XElement Weight(DespatchAdvice despatchAdvice)
    {
        return new XElement(Cbc + "GrossWeightMeasure", new XAttribute("unitCode", despatchAdvice.WeightUnit), despatchAdvice.GrossWeight.ToString("0.000", CultureInfo.InvariantCulture));
    }

    private static XElement Mode(string mode)
    {
        return new XElement(Cbc + "TransportModeCode",
            new XAttribute(ListNameAttribute, "Modalidad de traslado"),
            new XAttribute(AgencyAttribute, SunatAgency),
            new XAttribute(ListUriAttribute, "urn:pe:gob:sunat:cpe:see:gem:catalogs:catalogo18"),
            mode);
    }

    private static XElement Period(DateTime date)
    {
        return new XElement(Cac + "TransitPeriod", new XElement(Cbc + "StartDate", Date(date)));
    }

    private static XElement Carrier(string ruc, string legalName, string mtcRecord)
    {
        return new XElement(Cac + "CarrierParty",
            new XElement(Cac + IdentificationElement, Document(IdentityDocumentType.Ruc, ruc)),
            new XElement(Cac + "PartyLegalEntity",
                new XElement(Cbc + "RegistrationName", new XCData(legalName)),
                string.IsNullOrWhiteSpace(mtcRecord) ? null : new XElement(Cbc + "CompanyID", mtcRecord)));
    }

    private static XElement Driver(DespatchAdvice despatchAdvice)
    {
        return new XElement(Cac + "DriverPerson",
            Document(despatchAdvice.DriverDocumentType, despatchAdvice.DriverDocumentNumber),
            new XElement(Cbc + "FirstName", new XCData(despatchAdvice.DriverNames)),
            new XElement(Cbc + "FamilyName", new XCData(despatchAdvice.DriverSurnames)),
            new XElement(Cbc + "JobTitle", "Principal"),
            new XElement(Cac + "IdentityDocumentReference", new XElement(Cbc + "ID", despatchAdvice.DriverLicense)));
    }

    private static XElement Delivery(DespatchAdvice despatchAdvice, Company company, XElement sender)
    {
        return new XElement(Cac + "Delivery",
            new XElement(Cac + "DeliveryAddress", Address(despatchAdvice.ArrivalUbigeo, despatchAdvice.ArrivalEstablishmentCode, company.Ruc, despatchAdvice.ArrivalAddress)),
            new XElement(Cac + "Despatch",
                new XElement(Cac + "DespatchAddress", Address(despatchAdvice.DepartureUbigeo, despatchAdvice.DepartureEstablishmentCode, company.Ruc, despatchAdvice.DepartureAddress)),
                sender));
    }

    private static IEnumerable<XElement> Address(string ubigeo, string establishment, string ruc, string address)
    {
        yield return new XElement(Cbc + "ID", new XAttribute("schemeAgencyName", "PE:INEI"), new XAttribute("schemeName", "Ubigeos"), ubigeo);
        if (!string.IsNullOrWhiteSpace(establishment))
        {
            yield return new XElement(Cbc + "AddressTypeCode",
                new XAttribute(AgencyAttribute, SunatAgency),
                new XAttribute(ListNameAttribute, "Establecimientos anexos"),
                new XAttribute("listID", ruc),
                establishment);
        }

        yield return new XElement(Cac + "AddressLine", new XElement(Cbc + "Line", new XCData(address)));
    }

    private static XElement Vehicle(string plate)
    {
        return new XElement(Cac + "TransportHandlingUnit",
            new XElement(Cac + "TransportEquipment", new XElement(Cbc + "ID", plate)));
    }

    private static XElement RelatedDocument(DespatchAdviceRelatedDocument document)
    {
        return new XElement(Cac + "AdditionalDocumentReference",
            new XElement(Cbc + "ID", document.Number),
            new XElement(Cbc + "DocumentTypeCode",
                new XAttribute(AgencyAttribute, SunatAgency),
                new XAttribute(ListNameAttribute, "Documento relacionado al transporte"),
                new XAttribute(ListUriAttribute, "urn:pe:gob:sunat:cpe:see:gem:catalogs:catalogo61"),
                document.DocumentType),
            new XElement(Cbc + "DocumentType", DocumentName(document.DocumentType)),
            string.IsNullOrWhiteSpace(document.IssuerRuc)
                ? null
                : new XElement(Cac + "IssuerParty", new XElement(Cac + IdentificationElement, Document(IdentityDocumentType.Ruc, document.IssuerRuc))));
    }

    private static string DocumentName(string type)
    {
        return type switch
        {
            "01" => "Factura",
            "03" => "Boleta de Venta",
            "04" => "Liquidación de Compra",
            "09" => "Guía de Remisión Remitente",
            "12" => "Ticket o cinta emitido por máquina registradora",
            "31" => "Guía de Remisión Transportista",
            "48" => "Comprobante de Operaciones - Ley N° 29972",
            "80" => "Constancia de Depósito - Detracción",
            _ => "Documento relacionado"
        };
    }

    private static XElement Line(DespatchAdviceLine item)
    {
        var order = item.Order.ToString(CultureInfo.InvariantCulture);
        return new XElement(Cac + "DespatchLine",
            new XElement(Cbc + "ID", order),
            new XElement(Cbc + "DeliveredQuantity",
                new XAttribute("unitCode", item.UnitOfMeasure),
                new XAttribute("unitCodeListID", "UN/ECE rec 20"),
                new XAttribute("unitCodeListAgencyName", "United Nations Economic Commission for Europe"),
                item.Quantity.ToString("0.##########", CultureInfo.InvariantCulture)),
            new XElement(Cac + "OrderLineReference", new XElement(Cbc + "LineID", order)),
            new XElement(Cac + "Item",
                new XElement(Cbc + "Description", new XCData(item.Description)),
                string.IsNullOrWhiteSpace(item.Code)
                    ? null
                    : new XElement(Cac + "SellersItemIdentification", new XElement(Cbc + "ID", item.Code))));
    }

    private static XElement Signature(Company company)
    {
        return new XElement(Cac + "Signature",
            new XElement(Cbc + "ID", company.Ruc),
            new XElement(Cac + "SignatoryParty",
                new XElement(Cac + IdentificationElement, new XElement(Cbc + "ID", company.Ruc)),
                new XElement(Cac + "PartyName", new XElement(Cbc + "Name", new XCData(company.LegalName)))),
            new XElement(Cac + "DigitalSignatureAttachment",
                new XElement(Cac + "ExternalReference", new XElement(Cbc + "URI", $"#{IdSignature}"))));
    }

    private static XElement Part(string name, string documentType, string documentNumber, string legalName, bool withoutEnvelope = false)
    {
        var content = new object[]
        {
            new XElement(Cac + IdentificationElement, Document(documentType, documentNumber)),
            new XElement(Cac + "PartyLegalEntity", new XElement(Cbc + "RegistrationName", new XCData(legalName)))
        };

        return withoutEnvelope
            ? new XElement(Cac + name, content)
            : new XElement(Cac + name, new XElement(Cac + "Party", content));
    }

    private static XElement Document(string type, string number)
    {
        return new XElement(Cbc + "ID",
            new XAttribute("schemeID", type),
            new XAttribute("schemeName", IdentityDocumentName),
            new XAttribute("schemeAgencyName", SunatAgency),
            new XAttribute("schemeURI", Catalog06Uri),
            number);
    }

    private static string Date(DateTime date)
    {
        return date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }
}