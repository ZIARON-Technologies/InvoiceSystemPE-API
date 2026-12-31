using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using System.Text.RegularExpressions;
namespace InvoiceSystemPE.Domain.Validation;

/// <summary>
/// Revisa una factura o boleta ya calculada antes de generar su XML, para detectar aquí lo que
/// SUNAT rechazaría después. Devuelve todos los problemas juntos, con mensajes para el usuario.
/// Reglas de SUNAT de referencia: <c>docs/sunat/REGLAS-FACTURA.md</c> y <c>REGLAS-BOLETA.md</c>.
/// </summary>
public static partial class DocumentValidator
{
    /// <summary>
    /// Tolerancia que aplica SUNAT al comparar importes calculados (± 1).
    /// </summary>
    private const decimal SunatTolerance = 1m;

    /// <summary>
    /// Define el valor constante MaxNumber.
    /// </summary>
    private const int MaxNumber = 99_999_999;

    /// <summary>
    /// Define el valor constante Coutas.
    /// </summary>
    private const string Installments = "installments";

    /// <summary>
    /// Almacena el estado asociado a CreditNoteReasons.
    /// </summary>
    private static readonly HashSet<string> CreditNoteReasons =
    [
        CreditNoteReason.OperationVoiding, CreditNoteReason.RucErrorVoiding,
        CreditNoteReason.DescriptionCorrection, CreditNoteReason.GlobalDiscount,
        CreditNoteReason.DiscountByItem, CreditNoteReason.TotalRefund,
        CreditNoteReason.RefundByItem, CreditNoteReason.Bonus,
        CreditNoteReason.ValueDecrease, CreditNoteReason.OthersConcepts,
        CreditNoteReason.PaymentDateAmountAdjustment
    ];

    /// <summary>
    /// Almacena el estado asociado a DebitNoteReasons.
    /// </summary>
    private static readonly HashSet<string> DebitNoteReasons =
    [
        DebitNoteReason.LateInterest, DebitNoteReason.ValueIncrease,
        DebitNoteReason.OthersConceptsPenalties, DebitNoteReason.Penalties
    ];

    /// <summary>
    /// Validaciones que no necesitan la base de datos: formatos, coherencia de importes y reglas del comprobante.
    /// </summary>
    /// <param name="document">Valor de entrada 'document'.</param>
    /// <param name="company">Valor de entrada 'company'.</param>
    /// <param name="rules">Valor de entrada 'rules'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static IReadOnlyList<ValidationError> Validate(Document document, Company company, ValidationRules rules = null)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(company);
        rules ??= new ValidationRules();

        var errors = new List<ValidationError>();
        // <summary>
        // Agrega un error de validación asociado a un campo del comprobante.
        // </summary>
        // <param name="field">Nombre o ruta del campo con error.</param>
        // <param name="message">Descripción del error detectado.</param>
        void Error(string field, string message, string messageCode = null)
        {
            errors.Add(new ValidationError(field, message, messageCode));
        }
        if (document.DocumentType is not (DocumentType.Invoice or DocumentType.Receipt or DocumentType.CreditNote or DocumentType.DebitNote))
        {
            Error("documentType", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.Message003, (object)(document.DocumentType)), AppResponseCodes.Messages.DomainTemplates.Message003);
            return errors;
        }

        ValidateIssuer(company, Error);
        ValidateHeader(document, Error);
        ValidateCustomer(document, rules, Error);
        ValidateItems(document, Error);
        ValidateTotals(document, rules, Error);
        ValidatePaymentForm(document, Error);
        ValidateOperation(document, Error);
        ValidateNote(document, Error);

        return errors;
    }

    /// <summary>
    /// Validaciones contra las tablas maestras de catálogos: tipo de operación, afectación del IGV vigente
    /// en la fecha de emisión y código de producto SUNAT (rechazo ERR-3496 desde el 01/01/2027).
    /// </summary>
    /// <param name="document">Valor de entrada 'document'.</param>
    /// <param name="catalogs">Valor de entrada 'catalogs'.</param>
    /// <param name="products">Valor de entrada 'products'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public static async Task<IReadOnlyList<ValidationError>> ValidateCatalogsAsync(Document document, ISunatCatalogRepository catalogs, ISunatProductRepository products, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(catalogs);
        ArgumentNullException.ThrowIfNull(products);

        var errors = new List<ValidationError>();
        var date = DateOnly.FromDateTime(document.IssueDate);

        if (!await catalogs.IsValidAsync(OperationType.Catalog, document.OperationType, date, cancellationToken))
        {
            errors.Add(new ValidationError("operationType", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.Message004, (object)(document.OperationType)), AppResponseCodes.Messages.DomainTemplates.Message004));
        }

        if (!string.IsNullOrWhiteSpace(document.DetractionCode)
            && !await catalogs.IsValidAsync(DetractionCatalog, document.DetractionCode, date, cancellationToken))
        {
            errors.Add(new ValidationError("detraction.code", AppResponseMessages.DomainValidation.Message023, AppResponseCodes.Messages.DomainValidation.Message023));
        }

        if (!string.IsNullOrWhiteSpace(document.DetractionPaymentMethod)
            && !await catalogs.IsValidAsync(PaymentMethodCatalog, document.DetractionPaymentMethod, date, cancellationToken))
        {
            errors.Add(new ValidationError("detraction.paymentMethod", AppResponseMessages.DomainValidation.Message024, AppResponseCodes.Messages.DomainValidation.Message024));
        }

        foreach (var item in document.Items.OrderBy(i => i.Order))
        {
            var field = $"items[{item.Order - 1}]";

            if (!await catalogs.IsValidAsync(IgvAffectationType.Catalog, item.IgvAffectationType, date, cancellationToken))
            {
                errors.Add(new ValidationError($"{field}.igvAffectationType", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.Message005, (object)(item.Order), (object)(item.IgvAffectationType)), AppResponseCodes.Messages.DomainTemplates.Message005));
            }

            if (!string.IsNullOrWhiteSpace(item.SunatProductCode) && !await products.IsValidAsync(item.SunatProductCode, cancellationToken))
            {
                errors.Add(new ValidationError($"{field}.sunatProductCode", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.Message006, (object)(item.Order), (object)(item.SunatProductCode)), AppResponseCodes.Messages.DomainTemplates.Message006));
            }
        }

        return errors;
    }

    /// <summary>
    /// Valida la información recibida.
    /// </summary>
    /// <param name="company">Valor de entrada 'company'.</param>
    /// <param name="error">Valor de entrada 'error'.</param>
    private static void ValidateIssuer(Company company, ValidationErrorHandler error)
    {
        if (!Ruc.IsValid(company.Ruc))
        {
            error("issuer.ruc", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.Message007, (object)(company.Ruc)), AppResponseCodes.Messages.DomainTemplates.Message007);
        }

        if (string.IsNullOrWhiteSpace(company.LegalName))
        {
            error("issuer.legalName", AppResponseMessages.DomainValidation.Message025, AppResponseCodes.Messages.DomainValidation.Message025);
        }

        if (string.IsNullOrWhiteSpace(company.Address))
        {
            error("issuer.address", AppResponseMessages.DomainValidation.Message026, AppResponseCodes.Messages.DomainValidation.Message026);
        }

        if (company.Ubigeo is not { Length: 6 } || !company.Ubigeo.All(char.IsAsciiDigit))
        {
            error("issuer.ubigeo", AppResponseMessages.DomainValidation.Message027, AppResponseCodes.Messages.DomainValidation.Message027);
        }

        if (company.EstablishmentCode is not { Length: 4 } || !company.EstablishmentCode.All(char.IsAsciiDigit))
        {
            error("issuer.establishmentCode", AppResponseMessages.DomainValidation.Message028, AppResponseCodes.Messages.DomainValidation.Message028);
        }
    }

    /// <summary>
    /// Valida la información recibida.
    /// </summary>
    /// <param name="c">Valor de entrada 'c'.</param>
    /// <param name="error">Valor de entrada 'error'.</param>
    private static void ValidateHeader(Document c, ValidationErrorHandler error)
    {
        var isInvoice = c.DocumentType == DocumentType.Invoice;
        var isNote = DocumentType.IsNote(c.DocumentType);

        var (formatSeries, ruleSeries) = (SeriesReceipt(), AppResponseMessages.DomainFragments.ReceiptSeries);
        if (isNote)
        {
            (formatSeries, ruleSeries) = (SeriesNote(), AppResponseMessages.DomainFragments.NoteSeries);
        }
        else if (isInvoice)
        {
            (formatSeries, ruleSeries) = (SeriesInvoice(), AppResponseMessages.DomainFragments.InvoiceSeries);
        }

        if (c.Series is null || !formatSeries.IsMatch(c.Series))
        {
            error("series", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.Message008, (object)(c.Series), (object)(ruleSeries)), AppResponseCodes.Messages.DomainTemplates.Message008);
        }

        if (c.Number is < 1 or > MaxNumber)
        {
            error("number", AppResponseMessages.DomainValidation.Message029, AppResponseCodes.Messages.DomainValidation.Message029);
        }

        if (c.IssueDate == default)
        {
            error("issueDate", AppResponseMessages.DomainValidation.Message030, AppResponseCodes.Messages.DomainValidation.Message030);
        }

        if (!Currency.Supported.ContainsKey(c.Currency))
        {
            error("currency", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.Message009, (object)(c.Currency), (object)(string.Join(", ", Currency.Supported.Keys))), AppResponseCodes.Messages.DomainTemplates.Message009);
        }

        if (string.IsNullOrWhiteSpace(c.AmountInWords) || c.AmountInWords.Length > 200)
        {
            error("amountInWords", AppResponseMessages.DomainValidation.Message031, AppResponseCodes.Messages.DomainValidation.Message031);
        }
    }

    /// <summary>
    /// Valida la información recibida.
    /// </summary>
    /// <param name="c">Valor de entrada 'c'.</param>
    /// <param name="rules">Valor de entrada 'rules'.</param>
    /// <param name="error">Valor de entrada 'error'.</param>
#pragma warning disable S3776
    private static void ValidateCustomer(Document c, ValidationRules rules, ValidationErrorHandler error)
#pragma warning restore S3776
    {
        var type = c.CustomerDocumentType;
        var number = c.CustomerDocumentNumber ?? string.Empty;
        var name = c.CustomerName?.Trim() ?? string.Empty;
        var withoutIdentify = type == IdentityDocumentType.WithoutDocument;

        if (name.Length is < 3 or > 1500 || name.Any(char.IsControl))
        {
            error("customer.name", AppResponseMessages.DomainValidation.Message032, AppResponseCodes.Messages.DomainValidation.Message032);
        }

        if (c.DocumentType == DocumentType.Invoice)
        {
            // ERR-2800: en una venta interna, la factura solo se emite a un cliente con RUC; en una exportación, a un
            // cliente del exterior (sin RUC peruano).
            if (OperationType.IsExport(c.OperationType))
            {
                if (type is IdentityDocumentType.Ruc or IdentityDocumentType.Dni)
                {
                    error("customer.documentType", AppResponseMessages.DomainValidation.Message033, AppResponseCodes.Messages.DomainValidation.Message033);
                    return;
                }
            }
            else
            {
                if (type != IdentityDocumentType.Ruc)
                {
                    error("customer.documentType", AppResponseMessages.DomainValidation.Message034, AppResponseCodes.Messages.DomainValidation.Message034);
                    return;
                }
            }
        }
        else
        {
            if (withoutIdentify && c.Total > rules.ReceiptAmountRequiresCustomer)
            {
                error("customer.documentType", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.Message010, (object)(rules.ReceiptAmountRequiresCustomer)), AppResponseCodes.Messages.DomainTemplates.Message010);
                return;
            }
        }
        switch (type)
        {
            case IdentityDocumentType.Ruc when !Ruc.IsValid(number):
                error("customer.documentNumber", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.Message011, (object)(number)), AppResponseCodes.Messages.DomainTemplates.Message011);
                break;
            case IdentityDocumentType.Dni when number.Length != 8 || !number.All(char.IsAsciiDigit):
                error("customer.documentNumber", AppResponseMessages.DomainValidation.Message035, AppResponseCodes.Messages.DomainValidation.Message035);
                break;
            case IdentityDocumentType.WithoutDocument:
                break;
            case IdentityDocumentType.Ruc or IdentityDocumentType.Dni:
                break;
            default:
                if (number.Length is < 1 or > 15 || number.Any(char.IsWhiteSpace))
                {
                    error("customer.documentNumber", AppResponseMessages.DomainValidation.Message036, AppResponseCodes.Messages.DomainValidation.Message036);
                }

                break;
        }
    }

    /// <summary>
    /// Valida la información recibida.
    /// </summary>
    /// <param name="c">Valor de entrada 'c'.</param>
    /// <param name="error">Valor de entrada 'error'.</param>
#pragma warning disable S3776
    private static void ValidateItems(Document c, ValidationErrorHandler error)
#pragma warning restore S3776
    {
        if (c.Items.Count == 0)
        {
            error("items", AppResponseMessages.DomainValidation.Message037, AppResponseCodes.Messages.DomainValidation.Message037);
            return;
        }

        foreach (var item in c.Items.OrderBy(i => i.Order))
        {
            var field = $"items[{item.Order - 1}]";
            var label = string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.ItemLabel, item.Order);
            var isFree = IgvAffectationType.IsFree(item.IgvAffectationType);
            var supported = isFree
                || (IgvAffectationType.IsOnerous(item.IgvAffectationType) && item.IgvAffectationType != IgvAffectationType.IvapTaxable);

            if (string.IsNullOrWhiteSpace(item.Description) || item.Description.Length > 500 || item.Description.Any(char.IsControl))
            {
                error($"{field}.description", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.Message012, (object)(label)), AppResponseCodes.Messages.DomainTemplates.Message012);
            }

            if (item.Quantity <= 0)
            {
                error($"{field}.quantity", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.Message013, (object)(label)), AppResponseCodes.Messages.DomainTemplates.Message013);
            }

            if (item.UnitOfMeasure is null || !MeasureUnit().IsMatch(item.UnitOfMeasure))
            {
                error($"{field}.unitOfMeasure", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.Message014, (object)(label), (object)(item.UnitOfMeasure)), AppResponseCodes.Messages.DomainTemplates.Message014);
            }

            if (!supported)
            {
                error($"{field}.igvAffectationType", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.Message015, (object)(label), (object)(item.IgvAffectationType)), AppResponseCodes.Messages.DomainTemplates.Message015);
                continue;
            }

            // ERR-2640 y ERR-2369: en una operación gratuita el valor unitario es 0; en las demás, mayor a 0.
            if (isFree ? item.UnitValue != 0 : item.UnitValue <= 0)
            {
                var (template, code) = isFree
                    ? (AppResponseMessages.DomainTemplates.FreeItemValue, AppResponseCodes.Messages.DomainTemplates.FreeItemValue)
                    : (AppResponseMessages.DomainTemplates.PositiveItemValue, AppResponseCodes.Messages.DomainTemplates.PositiveItemValue);
                error($"{field}.unitValue", string.Format(System.Globalization.CultureInfo.CurrentCulture, template, label), code);
            }

            if (item.UnitPrice <= 0)
            {
                error($"{field}.unitPrice", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.Message016, (object)(label)), AppResponseCodes.Messages.DomainTemplates.Message016);
            }

            decimal[] amounts = [item.SaleValue, item.Igv, item.Icbper, item.Discount, item.Total];
            if (amounts.Any(amount => amount < 0 || decimal.Round(amount, 2) != amount))
            {
                error($"{field}.amounts", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.Message017, (object)(label)), AppResponseCodes.Messages.DomainTemplates.Message017);
            }

            // ERR-3110: exonerado, inafecto y exportación no llevan IGV.
            if (!IgvAffectationType.IsTaxable(item.IgvAffectationType) && item.Igv != 0)
            {
                error($"{field}.igv", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.Message018, (object)(label)), AppResponseCodes.Messages.DomainTemplates.Message018);
            }

            // ERR-3103: el IGV del ítem debe corresponder a su base por la tasa.
            if (IgvAffectationType.IsTaxable(item.IgvAffectationType)
                && Math.Abs(item.Igv - (item.SaleValue * item.IgvPercentage / 100m)) > SunatTolerance)
            {
                error($"{field}.igv", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.Message019, (object)(label), (object)(item.Igv), (object)(item.SaleValue), (object)(item.IgvPercentage)), AppResponseCodes.Messages.DomainTemplates.Message019);
            }

            if (!string.IsNullOrWhiteSpace(item.SunatProductCode) && !SunatProductCodes.HasValidFormat(item.SunatProductCode))
            {
                error($"{field}.sunatProductCode", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.Message020, (object)(label)), AppResponseCodes.Messages.DomainTemplates.Message020);
            }
        }
    }

    /// <summary>
    /// Valida la información recibida.
    /// </summary>
    /// <param name="c">Valor de entrada 'c'.</param>
    /// <param name="rules">Valor de entrada 'rules'.</param>
    /// <param name="error">Valor de entrada 'error'.</param>
    private static void ValidateTotals(Document c, ValidationRules rules, ValidationErrorHandler error)
    {
        var saleValue = c.TaxableTotal + c.ExemptTotal + c.NontaxableTotal + c.ExportTotal;

        if (c.Total < 0)
        {
#pragma warning disable S1192
            error("total", AppResponseMessages.DomainValidation.Message038, AppResponseCodes.Messages.DomainValidation.Message038);
#pragma warning restore S1192
        }

        if (c.TaxableTotal > 0 && !rules.IgvRates.Contains(c.IgvPercentage))
        {
            error("igvPercentage", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.Message021, (object)(c.IgvPercentage), (object)(string.Join(" o ", rules.IgvRates.Select(t => $"{t:0.##}%")))), AppResponseCodes.Messages.DomainTemplates.Message021);
        }

        // ERR-3291: IGV total = base gravada (menos los anticipos gravados) × tasa.
        var baseIgv = c.TaxableTotal - c.TaxablePrepayments;
        if (Math.Abs(c.TotalIgv - (baseIgv * c.IgvPercentage / 100m)) > SunatTolerance)
        {
            error("totalIgv", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.Message022, (object)(c.TotalIgv), (object)(baseIgv), (object)(c.IgvPercentage)), AppResponseCodes.Messages.DomainTemplates.Message022);
        }

        // ERR-3294: total de tributos = IGV + ICBPER.
        if (Math.Abs(c.TaxesTotal - (c.TotalIgv + c.TotalIcbper)) > SunatTolerance)
        {
            error("taxesTotal", AppResponseMessages.DomainValidation.Message039, AppResponseCodes.Messages.DomainValidation.Message039);
        }

        // ERR-3280: importe total = valor de venta + tributos (menos los anticipos, si los hay).
        if (c.PrepaymentsTotal > 0)
        {
            // ERR-3279: el precio de venta lleva el IGV de la base completa; los anticipos se restan después.
            var salePrice = saleValue + c.TotalIcbper + (c.TaxableTotal * c.IgvPercentage / 100m);
            if (Math.Abs(c.SalePriceTotal - salePrice) > SunatTolerance)
            {
                error("total", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.Message023, (object)(c.SalePriceTotal), (object)(salePrice)), AppResponseCodes.Messages.DomainTemplates.Message023);
            }

            if (Math.Abs(c.Total - (c.SalePriceTotal - c.PrepaymentsTotal)) > SunatTolerance)
            {
                error("total", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.Message024, (object)(c.Total), (object)(c.SalePriceTotal), (object)(c.PrepaymentsTotal)), AppResponseCodes.Messages.DomainTemplates.Message024);
            }
        }
        else
        {
            if (Math.Abs(c.Total - (saleValue + c.TaxesTotal)) > SunatTolerance)
            {
                error("total", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.Message025, (object)(c.Total), (object)(saleValue), (object)(c.TaxesTotal)), AppResponseCodes.Messages.DomainTemplates.Message025);
            }
        }

        // ERR-3277 y similares: las bases del comprobante salen de la suma de los ítems, menos el descuento global.
        var itemSum = c.Items.Where(i => IgvAffectationType.IsOnerous(i.IgvAffectationType)).Sum(i => i.SaleValue);
        if (Math.Abs(itemSum - c.GlobalDiscount - saleValue) > SunatTolerance)
        {
            error("totals", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.Message026, (object)(itemSum), (object)(c.GlobalDiscount), (object)(saleValue)), AppResponseCodes.Messages.DomainTemplates.Message026);
        }
    }

    /// <summary>
    /// Valida la información recibida.
    /// </summary>
    /// <param name="c">Valor de entrada 'c'.</param>
    /// <param name="error">Valor de entrada 'error'.</param>
    private static void ValidatePaymentForm(Document c, ValidationErrorHandler error)
    {
        // La forma de pago solo aplica a la factura (ERR-3244); la boleta no la lleva.
        if (c.DocumentType != DocumentType.Invoice)
        {
            return;
        }

        var installments = c.Installments.OrderBy(q => q.Number).ToList();

        if (c.PaymentTerms == PaymentTerms.Cash)
        {
            if (installments.Count > 0)
            {
                error(Installments, AppResponseMessages.DomainValidation.Message040, AppResponseCodes.Messages.DomainValidation.Message040);
            }

            return;
        }

        // ERR-3249: al crédito debe haber al menos una cuota.
        if (installments.Count == 0)
        {
            error(Installments, AppResponseMessages.DomainValidation.Message041, AppResponseCodes.Messages.DomainValidation.Message041);
            return;
        }

        if (!installments.Select(q => q.Number).SequenceEqual(Enumerable.Range(1, installments.Count)))
        {
            error(Installments, AppResponseMessages.DomainValidation.Message042, AppResponseCodes.Messages.DomainValidation.Message042);
        }

        if (installments.Any(q => q.Amount <= 0 || decimal.Round(q.Amount, 2) != q.Amount))
        {
            error(Installments, AppResponseMessages.DomainValidation.Message043, AppResponseCodes.Messages.DomainValidation.Message043);
        }

        // ERR-3265 y ERR-3266: lo pendiente de pago no puede superar el importe total; además, el monto neto
        // pendiente descuenta la detracción y la retención (las paga el cliente al Estado, no al emisor).
        var net = Calculation.TaxOperations.PendingNet(c);
        if (installments.Sum(q => q.Amount) > net)
        {
            var (template, code) = net == c.Total
                ? (AppResponseMessages.DomainTemplates.InstallmentsAboveTotal, AppResponseCodes.Messages.DomainTemplates.InstallmentsAboveTotal)
                : (AppResponseMessages.DomainTemplates.InstallmentsAboveNet, AppResponseCodes.Messages.DomainTemplates.InstallmentsAboveNet);
            error(Installments, string.Format(System.Globalization.CultureInfo.CurrentCulture, template, installments.Sum(q => q.Amount), net), code);
        }

        // ERR-3267: cada cuota vence después de la fecha de emisión.
        var issuance = DateOnly.FromDateTime(c.IssueDate);
        if (installments.Any(q => q.DueDate <= issuance))
        {
            error(Installments, AppResponseMessages.DomainValidation.Message044, AppResponseCodes.Messages.DomainValidation.Message044);
        }
    }

    /// <summary>
    /// Valida la información recibida.
    /// </summary>
    /// <param name="c">Valor de entrada 'c'.</param>
    /// <param name="error">Valor de entrada 'error'.</param>
#pragma warning disable S3776
    private static void ValidateNote(Document c, ValidationErrorHandler error)
#pragma warning restore S3776
    {
        if (!DocumentType.IsNote(c.DocumentType))
        {
            return;
        }

        if (c.ModifiedDocumentId is null
            || c.ModifiedDocumentType is not (DocumentType.Invoice or DocumentType.Receipt)
            || string.IsNullOrWhiteSpace(c.ModifiedDocumentSeries)
            || c.ModifiedDocumentNumber is not > 0)
        {
            error("modifiedDocument", AppResponseMessages.DomainValidation.Message045, AppResponseCodes.Messages.DomainValidation.Message045);
        }

        if (string.IsNullOrWhiteSpace(c.ReasonCode))
        {
#pragma warning disable S1192
            error("reason.code", AppResponseMessages.DomainValidation.Message046, AppResponseCodes.Messages.DomainValidation.Message046);
#pragma warning restore S1192
        }

        if (string.IsNullOrWhiteSpace(c.DescriptionReason)
            || c.DescriptionReason.Length > 500
            || c.DescriptionReason.Any(char.IsControl))
        {
            error("reason.support", AppResponseMessages.DomainValidation.Message047, AppResponseCodes.Messages.DomainValidation.Message047);
        }

        if (c.DocumentType == DocumentType.CreditNote
            && c.ReasonCode is not null
            && !CreditNoteReasons.Contains(c.ReasonCode))
        {
            error("reason.code", AppResponseMessages.DomainValidation.Message048, AppResponseCodes.Messages.DomainValidation.Message048);
        }

        if (c.DocumentType == DocumentType.DebitNote)
        {
            if (c.ReasonCode is not null && !DebitNoteReasons.Contains(c.ReasonCode))
            {
                error("reason.code", AppResponseMessages.DomainValidation.Message049, AppResponseCodes.Messages.DomainValidation.Message049);
            }

            if (c.ReasonCode == DebitNoteReason.Penalties && c.NontaxableTotal <= 0)
            {
                error("reason.code", AppResponseMessages.DomainValidation.Message050, AppResponseCodes.Messages.DomainValidation.Message050);
            }
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [GeneratedRegex("^F[A-Z0-9]{3}$")]
    private static partial Regex SeriesInvoice();

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [GeneratedRegex("^B[A-Z0-9]{3}$")]
    private static partial Regex SeriesReceipt();

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [GeneratedRegex("^[FB][A-Z0-9]{3}$")]
    private static partial Regex SeriesNote();

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [GeneratedRegex("^[A-Z0-9]{2,3}$")]
    private static partial Regex MeasureUnit();
}