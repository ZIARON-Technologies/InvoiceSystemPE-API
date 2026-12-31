using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Application.DespatchAdvices;
using InvoiceSystemPE.Application.Series;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.UnitTests.DespatchAdvices;

/// <summary>
/// Reglas de forma de la GRE 2.0: datos según el tipo, el motivo y la modalidad de transporte, y series T/V.
/// </summary>
[TestFixture]
public class DespatchAdviceRulesTests
{
    private const string CompanyRuc = "20123456789";

    private static readonly DateOnly Today = new(2027, 1, 15);

    /// <summary>
    /// Campos que faltan del transportista en el transporte público.
    /// </summary>
    private static readonly string[] PublicCarrierErrors = ["carrier.ruc", "carrier.legalName"];

    /// <summary>
    /// Campos que faltan en el transporte privado.
    /// </summary>
    private static readonly string[] PrivateTransportErrors = ["vehiclePlate", "driver.license"];

    /// <summary>
    /// Campo que falla cuando el RUC del transportista no es válido.
    /// </summary>
    private static readonly string[] CarrierRucErrors = ["carrier.ruc"];

    /// <summary>
    /// Campos que faltan del pagador del flete.
    /// </summary>
    private static readonly string[] PayerErrors = ["payer.documentType", "payer.name"];

    /// <summary>
    /// Campos que faltan del proveedor en una compra.
    /// </summary>
    private static readonly string[] ProviderErrors = ["provider.documentType", "provider.name"];

    /// <summary>
    /// Campos que faltan del comprador en una venta con entrega a terceros.
    /// </summary>
    private static readonly string[] BuyerErrors = ["buyer.documentType", "buyer.name"];

    /// <summary>
    /// Campos que faltan en un traslado entre establecimientos.
    /// </summary>
    private static readonly string[] EstablishmentErrors = ["departure.establishmentCode", "arrival.establishmentCode"];

    /// <summary>
    /// Campo que falta cuando el motivo es "otros".
    /// </summary>
    private static readonly string[] OthersReasonsErrors = ["reasonDescription"];

    /// <summary>
    /// Campo que falla con un motivo no disponible (exportación).
    /// </summary>
    private static readonly string[] AvailableNotReasonErrors = ["transferReason"];

    /// <summary>
    /// Errores esperados en los documentos relacionados.
    /// </summary>
    private static readonly string[] RelatedDocumentErrors = ["documents[1].number", "documents[2].number", "documents[3].issuerRuc", "documents[4].documentType"];

    /// <summary>
    /// Errores esperados en fecha, destinatario, puntos, bienes y peso.
    /// </summary>
    private static readonly string[] GeneralDataErrors = ["transferStartDate", "recipient.documentNumber", "recipient.name", "departure.address", "arrival.ubigeo", "items[0].quantity", "grossWeight", "weightUnit"];

    /// <summary>
    /// Campos que faltan en una guía de transportista sin remitente ni apellidos del conductor.
    /// </summary>
    private static readonly string[] DriverYSenderErrors = ["sender.documentType", "sender.name", "driver.surnames"];

    /// <summary>Una GRE remitente con transporte público completa no tiene errores.</summary>
    [Test]
    public void Sender_with_transport_public_valid()
    {
        Assert.That(DespatchAdviceRules.Validate(Sender("01"), Today, CompanyRuc), Is.Empty);
    }

    /// <summary>Los errores dinámicos conservan su código hasta el resultado de la operación.</summary>
    [Test]
    public void Validations_of_despatch_advice_keep_codes_by_field()
    {
        var despatchAdvice = Sender("01") with { Items = [new DespatchAdviceItemData(null, "Cajas", "BX", 0)] };
        var errors = DespatchAdviceRules.Validate(despatchAdvice, Today, CompanyRuc);
        var result = ApiResponse<object>.Invalid(errors);

        Assert.That(result.MessageCodes["items[0].quantity"], Has.One.EqualTo(AppResponseCodes.Messages.GuideTemplates.Message002));
    }

    /// <summary>Con transporte público se exige el transportista; con privado, vehículo y conductor.</summary>
    [Test]
    public void Requires_the_data_of_transport_by_the_mode()
    {
        var publicValue = DespatchAdviceRules.Validate(Sender("01") with { Carrier = new DespatchAdviceCarrier("", "", null) }, Today, CompanyRuc);
        var privateValue = DespatchAdviceRules.Validate(Sender("02") with { VehiclePlate = null, Driver = Driver() with { License = "X" } }, Today, CompanyRuc);
        var completePrivate = DespatchAdviceRules.Validate(Sender("02") with { Carrier = null }, Today, CompanyRuc);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(publicValue.Keys, Is.EquivalentTo(PublicCarrierErrors));
            Assert.That(privateValue.Keys, Is.EquivalentTo(PrivateTransportErrors));
            Assert.That(completePrivate, Is.Empty, "En transporte privado no se pide el transportista.");
        }
    }

    /// <summary>Con un vehículo M1 o L no se piden vehículo, conductor ni transportista.</summary>
    [Test]
    public void Vehicle_m_1_or_l_not_asks_vehicle_nor_carrier()
    {
        var privateValue = Sender("02") with { LM1Vehicle = true, VehiclePlate = null, Driver = null };
        var publicValue = Sender("01") with { LM1Vehicle = true, Carrier = null };

        using (Assert.EnterMultipleScope())
        {
            Assert.That(DespatchAdviceRules.Validate(privateValue, Today, CompanyRuc), Is.Empty);
            Assert.That(DespatchAdviceRules.Validate(publicValue, Today, CompanyRuc), Is.Empty);
        }
    }

    /// <summary>El transportista no puede ser la propia empresa: eso es transporte privado.</summary>
    [Test]
    public void The_carrier_not_is_the_own_company()
    {
        var despatchAdvice = Sender("01") with { Carrier = new DespatchAdviceCarrier(CompanyRuc, "Mi empresa", null) };

        Assert.That(DespatchAdviceRules.Validate(despatchAdvice, Today, CompanyRuc).Keys, Is.EquivalentTo(CarrierRucErrors));
    }

    /// <summary>La GRE transportista no lleva motivo ni modalidad, pero sí remitente, vehículo y conductor.</summary>
    [Test]
    public void Carrier_requires_sender_vehicle_and_driver()
    {
        var despatchAdvice = Carrier() with { Sender = null, Driver = Driver() with { Surnames = " " } };

        using (Assert.EnterMultipleScope())
        {
            Assert.That(DespatchAdviceRules.Validate(Carrier(), Today, CompanyRuc), Is.Empty);
            Assert.That(DespatchAdviceRules.Validate(despatchAdvice, Today, CompanyRuc).Keys, Is.EquivalentTo(DriverYSenderErrors));
        }
    }

    /// <summary>Si el flete lo paga un tercero, se piden sus datos.</summary>
    [Test]
    public void Carrier_asks_to_third_party_that_pays_the_freight()
    {
        var despatchAdvice = Carrier() with { FreightPayer = DespatchAdviceRules.PaysThirdParty };

        Assert.That(DespatchAdviceRules.Validate(despatchAdvice, Today, CompanyRuc).Keys, Is.EquivalentTo(PayerErrors));
    }

    /// <summary>Cada motivo pide sus datos: proveedor (02, 07), comprador (03), establecimientos (04) y descripción (13).</summary>
    [Test]
    public void Each_reason_asks_its_data()
    {
        var purchase = DespatchAdviceRules.Validate(Sender("01") with { TransferReason = "02", Recipient = null }, Today, CompanyRuc);
        var thirdParties = DespatchAdviceRules.Validate(Sender("01") with { TransferReason = "03" }, Today, CompanyRuc);
        var establishments = DespatchAdviceRules.Validate(Sender("02") with { TransferReason = "04", Recipient = null }, Today, CompanyRuc);
        var completeEstablishments = DespatchAdviceRules.Validate(Sender("02") with
        {
            TransferReason = "04",
            Departure = new DespatchAdvicePoint("150101", "Av. Argentina 123, Lima", "0000"),
            Arrival = new DespatchAdvicePoint("070101", "Av. Grau 456, Callao", "0001")
        }, Today, CompanyRuc);
        var others = DespatchAdviceRules.Validate(Sender("01") with { TransferReason = "13" }, Today, CompanyRuc);
        var export = DespatchAdviceRules.Validate(Sender("01") with { TransferReason = "09" }, Today, CompanyRuc);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(purchase.Keys, Is.EquivalentTo(ProviderErrors), "En una compra el destinatario es la empresa: no se pide.");
            Assert.That(thirdParties.Keys, Is.EquivalentTo(BuyerErrors));
            Assert.That(establishments.Keys, Is.EquivalentTo(EstablishmentErrors));
            Assert.That(completeEstablishments, Is.Empty);
            Assert.That(others.Keys, Is.EquivalentTo(OthersReasonsErrors));
            Assert.That(export.Keys, Is.EquivalentTo(AvailableNotReasonErrors));
        }
    }

    /// <summary>Documentos relacionados: tipo admitido, serie y número, RUC del emisor y sin repetir.</summary>
    [Test]
    public void Valid_the_documents_related()
    {
        var despatchAdvice = Sender("01") with
        {
            Documents =
            [
                new DespatchAdviceRelatedDocumentInput("01", "F001-123", "20100070970"),
                new DespatchAdviceRelatedDocumentInput("01", "F001-123", "20100070970"),
                new DespatchAdviceRelatedDocumentInput("03", "receipt", "20100070970"),
                new DespatchAdviceRelatedDocumentInput("09", "T001-5", null),
                new DespatchAdviceRelatedDocumentInput("50", "118-2027-10-1", null)
            ]
        };

        Assert.That(DespatchAdviceRules.Validate(despatchAdvice, Today, CompanyRuc).Keys, Is.EquivalentTo(RelatedDocumentErrors));
    }

    /// <summary>Fecha, destinatario, puntos, bienes y peso.</summary>
    [Test]
    public void Valid_date_recipient_points_goods_and_weight()
    {
        var despatchAdvice = Sender("01") with
        {
            TransferStartDate = new DateTime(2027, 1, 14, 0, 0, 0, DateTimeKind.Unspecified),
            Recipient = new DespatchAdvicePart("6", "20123456788", ""),
            Arrival = new DespatchAdvicePoint("1501", "Av. Grau 456, Callao"),
            Departure = new DespatchAdvicePoint("150101", " "),
            Items = [new DespatchAdviceItemData(null, "Cajas", "BX", 0)],
            GrossWeight = 0,
            WeightUnit = "LBR"
        };

        Assert.That(DespatchAdviceRules.Validate(despatchAdvice, Today, CompanyRuc).Keys, Is.EquivalentTo(GeneralDataErrors));
    }

    /// <summary>Series de guía: T### para remitente y V### para transportista.</summary>
    /// <param name="type">Tipo de documento.</param>
    /// <param name="code">Serie ingresada.</param>
    /// <param name="clean">Serie normalizada.</param>
    /// <param name="error">Mensaje esperado.</param>
    [TestCase("09", "t001", "T001", null)]
    [TestCase("31", "V002", "V002", null)]
    [TestCase("09", "V001", "V001", "La serie de una guía de remisión remitente tiene 4 caracteres y empieza con T. Ejemplo: T001.")]
    [TestCase("31", "T001", "T001", "La serie de una guía de remisión transportista tiene 4 caracteres y empieza con V. Ejemplo: V001.")]
    [TestCase("09", "T01", "T01", "La serie de una guía de remisión remitente tiene 4 caracteres y empieza con T. Ejemplo: T001.")]
    public void Valid_the_series_of_despatch_advice(string type, string code, string clean, string error)
    {
        Assert.That(DocumentSeriesRules.ValidateCode(type, code), Is.EqualTo((clean, error)));
    }

    /// <summary>Guía remitente completa (venta) con la modalidad indicada.</summary>
    /// <param name="mode">01 público o 02 privado.</param>
    /// <returns>Datos de la guía.</returns>
    private static DespatchAdviceData Sender(string mode)
    {
        return new DespatchAdviceData
        {
            Type = DespatchAdviceType.Sender,
            Series = "T001",
            TransferStartDate = new DateTime(2027, 1, 15, 0, 0, 0, DateTimeKind.Unspecified),
            TransferReason = "01",
            TransportMode = mode,
            Recipient = new DespatchAdvicePart("6", "20100070970", "Supermercados Peruanos S.A."),
            Departure = new DespatchAdvicePoint("150101", "Av. Argentina 123, Lima"),
            Arrival = new DespatchAdvicePoint("070101", "Av. Grau 456, Callao"),
            Carrier = new DespatchAdviceCarrier("20601234565", "Transportes Andinos S.A.C.", "1500123ABC"),
            VehiclePlate = "ABC-123",
            Driver = Driver(),
            Items = [new DespatchAdviceItemData("P001", "Cajas de leche", "BX", 10)],
            IdempotencyKey = "clave-1",
            GrossWeight = 250.5m
        };
    }

    /// <summary>Guía transportista completa.</summary>
    /// <returns>Datos de la guía.</returns>
    private static DespatchAdviceData Carrier()
    {
        return new DespatchAdviceData
        {
            Type = DespatchAdviceType.Carrier,
            Series = "V001",
            TransferStartDate = new DateTime(2027, 1, 15, 0, 0, 0, DateTimeKind.Unspecified),
            Sender = new DespatchAdvicePart("6", "20100070970", "Supermercados Peruanos S.A."),
            Recipient = new DespatchAdvicePart("6", "20601234565", "Distribuidora Norte S.A.C."),
            FreightPayer = DespatchAdviceRules.PaysSender,
            MtcRecord = "1500999XYZ",
            Departure = new DespatchAdvicePoint("150101", "Av. Argentina 123, Lima"),
            Arrival = new DespatchAdvicePoint("070101", "Av. Grau 456, Callao"),
            VehiclePlate = "XYZ987",
            Driver = Driver(),
            Documents = [new DespatchAdviceRelatedDocumentInput("09", "T001-25", "20100070970")],
            Items = [new DespatchAdviceItemData(null, "Cajas de leche", "BX", 10)],
            GrossWeight = 850m,
            WeightUnit = "KGM"
        };
    }

    private static DespatchAdviceDriver Driver()
    {
        return new DespatchAdviceDriver("1", "45678912", "Juan", "Pérez Quispe", "Q45678912");
    }
}