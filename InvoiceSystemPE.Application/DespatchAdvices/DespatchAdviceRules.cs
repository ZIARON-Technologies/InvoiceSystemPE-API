using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Validation;
using System.Text.RegularExpressions;

namespace InvoiceSystemPE.Application.DespatchAdvices;

/// <summary>
/// Reglas de forma de la GRE 2.0 (hojas "Guía-Remitente2_0" y "Guía-Transportista2_0" de SUNAT). Los errores van por
/// campo, en camelCase, con mensajes para el usuario final. Lo que depende de la base (catálogos, ubigeos) lo revisa el
/// servicio.
/// </summary>
public static partial class DespatchAdviceRules
{
    /// <summary>Catálogo 18: modalidad de traslado.</summary>
    public const string ModeCatalog = "18";

    /// <summary>Catálogo 20: motivo de traslado.</summary>
    public const string ReasonCatalog = "20";

    /// <summary>Catálogo 61: documentos relacionados al transporte.</summary>
    public const string RelatedDocumentCatalog = "61";

    /// <summary>Modalidad 01: transporte público.</summary>
    public const string PublicTransport = "01";

    /// <summary>Modalidad 02: transporte privado.</summary>
    public const string PrivateTransport = "02";

    /// <summary>Motivo 02: compra.</summary>
    public const string PurchaseReason = "02";

    /// <summary>Motivo 03: venta con entrega a terceros.</summary>
    public const string ThirdPartyDeliverySaleReason = "03";

    /// <summary>Motivo 04: traslado entre establecimientos de la misma empresa.</summary>
    public const string ReasonBetweenEstablishments = "04";

    /// <summary>Motivo 07: recojo de bienes transformados.</summary>
    public const string TransformedPickupReason = "07";

    /// <summary>Motivo 13: otros.</summary>
    public const string OtherReason = "13";

    /// <summary>Motivo 18: traslado emisor itinerante de comprobantes de pago.</summary>
    public const string ItinerantIssuerReason = "18";

    /// <summary>Pagador del flete: el remitente.</summary>
    public const string PaysSender = "Sender";

    /// <summary>Pagador del flete: un tercero.</summary>
    public const string PaysThirdParty = "ThirdParty";

    /// <summary>Unidades del peso bruto.</summary>
    public static readonly IReadOnlyList<string> WeightUnits = ["KGM", "TNE"];

    /// <summary>
    /// Importación, exportación y mercancía extranjera exigen DAM, puertos y contenedores: no están disponibles en esta
    /// versión.
    /// </summary>
    public static readonly IReadOnlySet<string> AvailableNotReasons = new HashSet<string> { "08", "09", "19" };

    /// <summary>Motivos en los que el destinatario es la propia empresa (SUNAT ERR-2554).</summary>
    public static readonly IReadOnlySet<string> SenderIsRecipientReasons = new HashSet<string>
    {
        PurchaseReason, ReasonBetweenEstablishments, TransformedPickupReason, ItinerantIssuerReason
    };

    /// <summary>Documentos de identidad admitidos para las partes de la guía (catálogo 06).</summary>
    public static readonly IReadOnlySet<string> PartDocuments = new HashSet<string>
    {
        IdentityDocumentType.Ruc, IdentityDocumentType.Dni, IdentityDocumentType.ForeignerCard, IdentityDocumentType.Passport
    };

    /// <summary>Documentos de identidad admitidos para el conductor.</summary>
    public static readonly IReadOnlySet<string> DriverDocuments = new HashSet<string>
    {
        IdentityDocumentType.Dni, IdentityDocumentType.ForeignerCard, IdentityDocumentType.Passport
    };

    /// <summary>Documentos relacionados que admite la guía remitente (catálogo 61, sin DAM ni DS).</summary>
    public static readonly IReadOnlySet<string> SenderDocuments = new HashSet<string>
    {
        "01", "03", "04", "09", "12", "48", "49", "71", "72", "73", "74", "75", "76", "77", "78", "80", "81"
    };

    /// <summary>Documentos relacionados que admite la guía transportista (catálogo 61, sin DAM ni DS).</summary>
    public static readonly IReadOnlySet<string> CarrierDocuments = new HashSet<string>
    {
        "01", "03", "04", "09", "12", "31", "48", "65", "66", "67", "68", "69", "80", "82"
    };

    /// <summary>Documentos relacionados que deben indicar el RUC de quien los emitió (SUNAT ERR-3380).</summary>
    public static readonly IReadOnlySet<string> DocumentsWithRuc = new HashSet<string> { "01", "03", "04", "09", "12", "31", "48" };

    /// <summary>Máximo de documentos relacionados por guía.</summary>
    public const int MaxDocuments = 10;

    /// <summary>La guía es remitente y el motivo exige al proveedor.</summary>
    /// <param name="data">Datos de la guía.</param>
    /// <returns>Verdadero si hay que pedir el proveedor.</returns>
    public static bool RequiresProvider(DespatchAdviceData data)
    {
        return data.Type == DespatchAdviceType.Sender && Reason(data) is PurchaseReason or TransformedPickupReason;
    }

    /// <summary>La guía es remitente y el motivo exige al comprador.</summary>
    /// <param name="data">Datos de la guía.</param>
    /// <returns>Verdadero si hay que pedir el comprador.</returns>
    public static bool RequiresBuyer(DespatchAdviceData data)
    {
        return data.Type == DespatchAdviceType.Sender && Reason(data) == ThirdPartyDeliverySaleReason;
    }

    /// <summary>El destinatario es la propia empresa (motivos 02, 04, 07 y 18).</summary>
    /// <param name="data">Datos de la guía.</param>
    /// <returns>Verdadero si el destinatario se completa con la empresa.</returns>
    public static bool CompanyIsRecipient(DespatchAdviceData data)
    {
        return data.Type == DespatchAdviceType.Sender && SenderIsRecipientReasons.Contains(Reason(data));
    }

    /// <summary>Hay que informar el código de establecimiento de los dos puntos (motivo 04).</summary>
    /// <param name="data">Datos de la guía.</param>
    /// <returns>Verdadero si se piden los establecimientos.</returns>
    public static bool RequiresEstablishments(DespatchAdviceData data)
    {
        return data.Type == DespatchAdviceType.Sender && Reason(data) == ReasonBetweenEstablishments;
    }

    /// <summary>Se informa vehículo y conductor: guía transportista, o remitente con transporte privado (salvo M1 o L).</summary>
    /// <param name="data">Datos de la guía.</param>
    /// <returns>Verdadero si hay que pedir vehículo y conductor.</returns>
    public static bool RequiresVehicle(DespatchAdviceData data)
    {
        return data.Type == DespatchAdviceType.Carrier
            || (data.TransportMode?.Trim() == PrivateTransport && !data.LM1Vehicle);
    }

    /// <summary>Se informa al transportista: remitente con transporte público (salvo M1 o L).</summary>
    /// <param name="data">Datos de la guía.</param>
    /// <returns>Verdadero si hay que pedir el transportista.</returns>
    public static bool RequiresCarrier(DespatchAdviceData data)
    {
        return data.Type == DespatchAdviceType.Sender && data.TransportMode?.Trim() == PublicTransport && !data.LM1Vehicle;
    }

    private delegate void GuideValidationErrorHandler(string field, string message, string messageCode = null);

    /// <summary>Valida la forma de los datos de la guía.</summary>
    /// <param name="data">Datos de la guía.</param>
    /// <param name="peruToday">Fecha de hoy en Perú.</param>
    /// <param name="companyRuc">RUC de la empresa emisora.</param>
    /// <returns>Errores por campo (vacío si no hay errores).</returns>
#pragma warning disable S3776
    public static ValidationErrors Validate(DespatchAdviceData data, DateOnly peruToday, string companyRuc = null)
#pragma warning restore S3776
    {
        ArgumentNullException.ThrowIfNull(data);
        var errors = new ValidationErrors();
        void Error(string field, string message, string messageCode = null)
        {
            errors.AddError(field, message, messageCode);
        }
        var isSender = data.Type == DespatchAdviceType.Sender;

        if (DateOnly.FromDateTime(data.TransferStartDate) < peruToday)
        {
            Error("transferStartDate", AppResponseMessages.GuideValidation.Message001, AppResponseCodes.Messages.GuideValidation.Message001);
        }

        if (isSender)
        {
            var reason = Reason(data);
            if (string.IsNullOrWhiteSpace(reason))
            {
                Error("transferReason", AppResponseMessages.GuideValidation.Message002, AppResponseCodes.Messages.GuideValidation.Message002);
            }
            else if (AvailableNotReasons.Contains(reason))
            {
                Error("transferReason", AppResponseMessages.GuideValidation.Message003, AppResponseCodes.Messages.GuideValidation.Message003);
            }

            if (reason == OtherReason)
            {
                Text(data.ReasonDescription, 100, "reasonDescription", AppResponseMessages.GuideValidation.MotiveDescription, AppResponseCodes.Messages.GuideValidation.MotiveDescription, Error);
            }

            if (data.TransportMode?.Trim() is not (PublicTransport or PrivateTransport))
            {
                Error("transportMode", AppResponseMessages.GuideValidation.Message004, AppResponseCodes.Messages.GuideValidation.Message004);
            }
        }

        if (!string.IsNullOrWhiteSpace(data.Observations) && (data.Observations.Trim().Length > 250 || data.Observations.Any(char.IsControl)))
        {
            Error("observations", AppResponseMessages.GuideValidation.Message005, AppResponseCodes.Messages.GuideValidation.Message005);
        }

        if (!CompanyIsRecipient(data))
        {
            ValidatePart(data.Recipient, "recipient", AppResponseMessages.ValidationFragments.Recipient, Error);
        }

        if (RequiresProvider(data))
        {
            ValidatePart(data.Provider, "provider", AppResponseMessages.ValidationFragments.Supplier, Error);
            if (data.Provider?.DocumentNumber?.Trim() is { } provider && provider == companyRuc)
            {
                Error("provider.documentNumber", AppResponseMessages.GuideValidation.Message006, AppResponseCodes.Messages.GuideValidation.Message006);
            }
        }

        if (RequiresBuyer(data))
        {
            ValidatePart(data.Buyer, "buyer", AppResponseMessages.ValidationFragments.Buyer, Error);
        }

        if (!isSender)
        {
            ValidatePart(data.Sender, "sender", AppResponseMessages.ValidationFragments.Sender, Error);
            var payer = data.FreightPayer?.Trim();
            if (payer is not (null or "" or PaysSender or PaysThirdParty))
            {
                Error("freightPayer", AppResponseMessages.GuideValidation.Message007, AppResponseCodes.Messages.GuideValidation.Message007);
            }

            if (payer == PaysThirdParty)
            {
                ValidatePart(data.Payer, "payer", AppResponseMessages.ValidationFragments.FreightPayer, Error);
            }

            MtcOptional(data.MtcRecord, "mtcRecord", Error);
        }

        ValidatePoint(data.Departure, "departure", AppResponseMessages.ValidationFragments.Departure, RequiresEstablishments(data), Error);
        ValidatePoint(data.Arrival, "arrival", AppResponseMessages.ValidationFragments.Arrival, RequiresEstablishments(data), Error);

        if (RequiresCarrier(data))
        {
            if (!Ruc.IsValid(data.Carrier?.Ruc?.Trim()))
            {
                Error("carrier.ruc", AppResponseMessages.GuideValidation.Message008, AppResponseCodes.Messages.GuideValidation.Message008);
            }
            else if (data.Carrier.Ruc.Trim() == companyRuc)
            {
                Error("carrier.ruc", AppResponseMessages.GuideValidation.Message009, AppResponseCodes.Messages.GuideValidation.Message009);
            }

            Text(data.Carrier?.LegalName, 250, "carrier.legalName", AppResponseMessages.GuideValidation.CarrierName, AppResponseCodes.Messages.GuideValidation.CarrierName, Error);
            MtcOptional(data.Carrier?.MtcRecord, "carrier.mtcRecord", Error);
        }

        if (RequiresVehicle(data))
        {
            if (!Plate().IsMatch(NormalizePlate(data.VehiclePlate)))
            {
                Error("vehiclePlate", AppResponseMessages.GuideValidation.Message010, AppResponseCodes.Messages.GuideValidation.Message010);
            }

            var driver = data.Driver;
            if (!DriverDocuments.Contains(driver?.DocumentType?.Trim() ?? string.Empty))
            {
                Error("driver.documentType", AppResponseMessages.GuideValidation.Message011, AppResponseCodes.Messages.GuideValidation.Message011);
            }
            else if (driver.DocumentType.Trim() == IdentityDocumentType.Dni && !Dni().IsMatch(driver.DocumentNumber?.Trim() ?? string.Empty))
            {
                Error("driver.documentNumber", AppResponseMessages.GuideValidation.Message012, AppResponseCodes.Messages.GuideValidation.Message012);
            }
            else if (!GeneralDocument().IsMatch(driver.DocumentNumber?.Trim() ?? string.Empty))
            {
                Error("driver.documentNumber", AppResponseMessages.GuideValidation.Message013, AppResponseCodes.Messages.GuideValidation.Message013);
            }

            Text(driver?.Names, 250, "driver.names", AppResponseMessages.GuideValidation.DriverFirstNames, AppResponseCodes.Messages.GuideValidation.DriverFirstNames, Error);
            Text(driver?.Surnames, 250, "driver.surnames", AppResponseMessages.GuideValidation.DriverLastNames, AppResponseCodes.Messages.GuideValidation.DriverLastNames, Error);
            if (!License().IsMatch((driver?.License ?? string.Empty).Trim().ToUpperInvariant()))
            {
                Error("driver.license", AppResponseMessages.GuideValidation.Message014, AppResponseCodes.Messages.GuideValidation.Message014);
            }
        }

        ValidateDocuments(data, Error);

        if (data.Items is null || data.Items.Count == 0)
        {
            Error("items", AppResponseMessages.GuideValidation.Message015, AppResponseCodes.Messages.GuideValidation.Message015);
        }
        else
        {
            if (data.Items.Count > 9999)
            {
                Error("items", AppResponseMessages.GuideValidation.Message016, AppResponseCodes.Messages.GuideValidation.Message016);
            }

            for (var i = 0; i < data.Items.Count; i++)
            {
                var item = data.Items[i];
                if (string.IsNullOrWhiteSpace(item?.Description) || item.Description.Trim().Length > 500 || item.Description.Any(char.IsControl))
                {
                    Error($"items[{i}].description", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.GuideTemplates.Message001, (object)(i + 1)), AppResponseCodes.Messages.GuideTemplates.Message001);
                }

                if (item is null || item.Quantity <= 0 || decimal.Round(item.Quantity, 10) != item.Quantity)
                {
                    Error($"items[{i}].quantity", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.GuideTemplates.Message002, (object)(i + 1)), AppResponseCodes.Messages.GuideTemplates.Message002);
                }

                if (item?.Code is { Length: > 30 })
                {
                    Error($"items[{i}].code", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.GuideTemplates.Message003, (object)(i + 1)), AppResponseCodes.Messages.GuideTemplates.Message003);
                }

                if (!string.IsNullOrWhiteSpace(item?.UnitOfMeasure) && !Unit().IsMatch(item.UnitOfMeasure.Trim().ToUpperInvariant()))
                {
                    Error($"items[{i}].unitOfMeasure", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.GuideTemplates.Message004, (object)(i + 1)), AppResponseCodes.Messages.GuideTemplates.Message004);
                }
            }
        }

        if (data.GrossWeight <= 0 || decimal.Round(data.GrossWeight, 3) != data.GrossWeight)
        {
            Error("grossWeight", AppResponseMessages.GuideValidation.Message017, AppResponseCodes.Messages.GuideValidation.Message017);
        }

        if (!WeightUnits.Contains((data.WeightUnit ?? string.Empty).Trim().ToUpperInvariant()))
        {
            Error("weightUnit", AppResponseMessages.GuideValidation.Message018, AppResponseCodes.Messages.GuideValidation.Message018);
        }

        return errors;
    }

    /// <summary>Placa en mayúsculas y sin guiones ni espacios.</summary>
    /// <param name="plate">Placa ingresada.</param>
    /// <returns>Placa normalizada.</returns>
    public static string NormalizePlate(string plate)
    {
        return (plate ?? string.Empty).Trim().ToUpperInvariant().Replace("-", string.Empty, StringComparison.Ordinal).Replace(" ", string.Empty, StringComparison.Ordinal);
    }

    private static string Reason(DespatchAdviceData data)
    {
        return data.TransferReason?.Trim();
    }

    private static void ValidatePart(DespatchAdvicePart part, string field, string text, GuideValidationErrorHandler error)
    {
        var type = part?.DocumentType?.Trim();
        var number = part?.DocumentNumber?.Trim() ?? string.Empty;
        if (!PartDocuments.Contains(type ?? string.Empty))
        {
            error($"{field}.documentType", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.GuideTemplates.Message005, (object)(text)), AppResponseCodes.Messages.GuideTemplates.Message005);
        }
        else if (type == IdentityDocumentType.Ruc && !Ruc.IsValid(number))
        {
            error($"{field}.documentNumber", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.GuideTemplates.Message006, (object)(text)), AppResponseCodes.Messages.GuideTemplates.Message006);
        }
        else if (type == IdentityDocumentType.Dni && !Dni().IsMatch(number))
        {
            error($"{field}.documentNumber", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.GuideTemplates.Message007, (object)(text)), AppResponseCodes.Messages.GuideTemplates.Message007);
        }
        else if (!GeneralDocument().IsMatch(number))
        {
            error($"{field}.documentNumber", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.GuideTemplates.Message008, (object)(text)), AppResponseCodes.Messages.GuideTemplates.Message008);
        }

        Text(part?.Name, 250, $"{field}.name", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.GuideTemplates.PartyName, text), AppResponseCodes.Messages.GuideTemplates.PartyName, error);
    }

    private static void ValidatePoint(DespatchAdvicePoint point, string field, string text, bool asksEstablishment, GuideValidationErrorHandler error)
    {
        if (!Ubigeo().IsMatch(point?.Ubigeo?.Trim() ?? string.Empty))
        {
            error($"{field}.ubigeo", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.GuideTemplates.Message009, (object)(text)), AppResponseCodes.Messages.GuideTemplates.Message009);
        }

        var address = point?.Address?.Trim() ?? string.Empty;
        if (address.Length is < 3 or > 500 || address.Any(char.IsControl))
        {
            error($"{field}.address", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.GuideTemplates.Message010, (object)(text)), AppResponseCodes.Messages.GuideTemplates.Message010);
        }

        if (asksEstablishment && !Establishment().IsMatch(point?.EstablishmentCode?.Trim() ?? string.Empty))
        {
            error($"{field}.establishmentCode", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.GuideTemplates.Message011, (object)(text)), AppResponseCodes.Messages.GuideTemplates.Message011);
        }
    }

    private static void ValidateDocuments(DespatchAdviceData data, GuideValidationErrorHandler error)
    {
        var documents = data.Documents ?? [];
        if (documents.Count > MaxDocuments)
        {
            error("documents", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.GuideTemplates.Message012, (object)(MaxDocuments)), AppResponseCodes.Messages.GuideTemplates.Message012);
            return;
        }

        var allowed = data.Type == DespatchAdviceType.Sender ? SenderDocuments : CarrierDocuments;
        var seen = new HashSet<string>();
        for (var i = 0; i < documents.Count; i++)
        {
            var document = documents[i];
            var type = document?.DocumentType?.Trim() ?? string.Empty;
            var number = document?.Number?.Trim().ToUpperInvariant() ?? string.Empty;
            if (!allowed.Contains(type))
            {
                error($"documents[{i}].documentType", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.GuideTemplates.Message013, (object)(i + 1)), AppResponseCodes.Messages.GuideTemplates.Message013);
                continue;
            }

            if (DocumentsWithRuc.Contains(type) ? !SeriesNumber().IsMatch(number) : number.Length is < 1 or > 100)
            {
                error($"documents[{i}].number", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.GuideTemplates.Message014, (object)(i + 1)), AppResponseCodes.Messages.GuideTemplates.Message014);
            }
            else if (!seen.Add($"{type}|{number}"))
            {
                error($"documents[{i}].number", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.GuideTemplates.Message015, (object)(i + 1)), AppResponseCodes.Messages.GuideTemplates.Message015);
            }

            if (DocumentsWithRuc.Contains(type) && !Ruc.IsValid(document?.IssuerRuc?.Trim()))
            {
                error($"documents[{i}].issuerRuc", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.GuideTemplates.Message016, (object)(i + 1)), AppResponseCodes.Messages.GuideTemplates.Message016);
            }
        }
    }

    private static void Text(string value, int max, string field, string message, string messageCode, GuideValidationErrorHandler error)
    {
        var clean = value?.Trim() ?? string.Empty;
        if (clean.Length == 0 || clean.Length > max || clean.Any(char.IsControl))
        {
            error(field, message, messageCode);
        }
    }

    private static void MtcOptional(string value, string field, GuideValidationErrorHandler error)
    {
        if (!string.IsNullOrWhiteSpace(value) && !Mtc().IsMatch(value.Trim().ToUpperInvariant()))
        {
            error(field, AppResponseMessages.GuideValidation.Message019, AppResponseCodes.Messages.GuideValidation.Message019);
        }
    }

    [GeneratedRegex("^[0-9]{8}$")]
    private static partial Regex Dni();

    [GeneratedRegex("^[A-Za-z0-9-]{1,15}$")]
    private static partial Regex GeneralDocument();

    [GeneratedRegex("^[0-9]{6}$")]
    private static partial Regex Ubigeo();

    [GeneratedRegex("^[0-9]{4}$")]
    private static partial Regex Establishment();

    [GeneratedRegex("^[A-Z0-9]{6,8}$")]
    private static partial Regex Plate();

    [GeneratedRegex("^[A-Z0-9]{9,10}$")]
    private static partial Regex License();

    [GeneratedRegex("^[A-Z0-9]{1,20}$")]
    private static partial Regex Mtc();

    [GeneratedRegex("^[A-Z0-9]{2,3}$")]
    private static partial Regex Unit();

    [GeneratedRegex("^[A-Z0-9]{1,4}-[0-9]{1,8}$")]
    private static partial Regex SeriesNumber();
}