using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Calculation;
using InvoiceSystemPE.Domain.Entities;
using System.Text.RegularExpressions;

namespace InvoiceSystemPE.Domain.Validation;

/// <summary>
/// Reglas de las operaciones tributarias de la factura: exportación, detracción, percepción, retención del IGV y
/// anticipos (hoja "Factura2_0" de SUNAT).
/// </summary>
public static partial class DocumentValidator
{
    /// <summary>Campo de validación correspondiente a los anticipos.</summary>
    private const string PrepaymentField = "prepayments";

    /// <summary>
    /// Catálogo 54: bienes y servicios sujetos a detracción.
    /// </summary>
    public const string DetractionCatalog = "54";

    /// <summary>
    /// Catálogo 59: medios de pago.
    /// </summary>
    public const string PaymentMethodCatalog = "59";

    /// <summary>
    /// Tipos de operación que admite el sistema en una factura.
    /// </summary>
    public static readonly IReadOnlySet<string> InvoiceOperations = new HashSet<string>
    {
        OperationType.InternalSale, OperationType.WellExport, OperationType.ServiceExport,
        OperationType.DetractionSubject, OperationType.PerceptionSubject
    };

    private static void ValidateOperation(Document c, ValidationErrorHandler error)
    {
        var hasDetraction = !string.IsNullOrWhiteSpace(c.DetractionCode);
        var hasPerception = !string.IsNullOrWhiteSpace(c.PerceptionCode);
        var hasWithholding = c.WithholdingAmount is not null;
        var hasPrepayments = c.Prepayments.Count > 0;

        if (c.DocumentType != DocumentType.Invoice)
        {
            // La boleta y las notas no llevan estas operaciones (las notas solo heredan el tipo de operación).
            if (c.DocumentType == DocumentType.Receipt && c.OperationType != OperationType.InternalSale)
            {
                error("operationType", AppResponseMessages.DomainValidation.Message001, AppResponseCodes.Messages.DomainValidation.Message001);
            }

            if (hasDetraction || hasPerception || hasWithholding || hasPrepayments || c.IsPrepayment)
            {
                error("operationType", AppResponseMessages.DomainValidation.Message002, AppResponseCodes.Messages.DomainValidation.Message002);
            }

            return;
        }

        if (!InvoiceOperations.Contains(c.OperationType))
        {
            error("operationType", AppResponseMessages.DomainValidation.Message003, AppResponseCodes.Messages.DomainValidation.Message003);
            return;
        }

        var export = OperationType.IsExport(c.OperationType);
        foreach (var item in c.Items.OrderBy(i => i.Order))
        {
            // ERR-2642: en una exportación todos los ítems son de exportación (40); y solo ahí.
            if (export && item.IgvAffectationType != IgvAffectationType.Export)
            {
                error($"items[{item.Order}].igvAffectationType", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.Message001, (object)(item.Order)), AppResponseCodes.Messages.DomainTemplates.Message001);
            }
            else if (!export && item.IgvAffectationType == IgvAffectationType.Export)
            {
                error($"items[{item.Order}].igvAffectationType", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.Message002, (object)(item.Order)), AppResponseCodes.Messages.DomainTemplates.Message002);
            }
        }

        ValidateDetraction(c, hasDetraction, error);
        ValidatePerception(c, hasPerception, error);
        ValidateWithholding(c, hasWithholding, export, error);
        ValidatePrepayments(c, hasPrepayments, error);
    }

    private static void ValidateDetraction(Document c, bool hasDetraction, ValidationErrorHandler error)
    {
        // ERR-3127 y ERR-3128: el tipo de operación 1001 y la detracción van juntos.
        if (c.OperationType == OperationType.DetractionSubject && !hasDetraction)
        {
            error("detraction.code", AppResponseMessages.DomainValidation.Message004, AppResponseCodes.Messages.DomainValidation.Message004);
            return;
        }

        if (c.OperationType != OperationType.DetractionSubject)
        {
            if (hasDetraction)
            {
                error("detraction", AppResponseMessages.DomainValidation.Message005, AppResponseCodes.Messages.DomainValidation.Message005);
            }

            return;
        }

        if (c.DetractionPercentage is not (> 0 and <= 100))
        {
            error("detraction.percentage", AppResponseMessages.DomainValidation.Message006, AppResponseCodes.Messages.DomainValidation.Message006);
        }

        // ERR-3034: la cuenta en el Banco de la Nación es obligatoria.
        if (string.IsNullOrWhiteSpace(c.AccountDetraction) || !BankAccount().IsMatch(c.AccountDetraction))
        {
            error("detraction.account", AppResponseMessages.DomainValidation.Message007, AppResponseCodes.Messages.DomainValidation.Message007);
        }

        if (c.DetractionAmount is null)
        {
            error("exchangeRate", AppResponseMessages.DomainValidation.Message008, AppResponseCodes.Messages.DomainValidation.Message008);
        }
        else if (c.DetractionAmount <= 0)
        {
            error("detraction.percentage", AppResponseMessages.DomainValidation.Message009, AppResponseCodes.Messages.DomainValidation.Message009);
        }
    }

    private static void ValidatePerception(Document c, bool hasPerception, ValidationErrorHandler error)
    {
        // ERR-3093, ERR-3308 y ERR-3330: el tipo de operación 2001 y la percepción van juntos, y solo al contado.
        if (c.OperationType == OperationType.PerceptionSubject && !hasPerception)
        {
            error("perception.code", AppResponseMessages.DomainValidation.Message010, AppResponseCodes.Messages.DomainValidation.Message010);
            return;
        }

        if (c.OperationType != OperationType.PerceptionSubject)
        {
            if (hasPerception)
            {
                error("perception", AppResponseMessages.DomainValidation.Message011, AppResponseCodes.Messages.DomainValidation.Message011);
            }

            return;
        }

        if (TaxOperations.PerceptionRate(c.PerceptionCode) is null)
        {
            error("perception.code", AppResponseMessages.DomainValidation.Message012, AppResponseCodes.Messages.DomainValidation.Message012);
        }

        if (c.PaymentTerms != PaymentTerms.Cash)
        {
            error("paymentTerms", AppResponseMessages.DomainValidation.Message013, AppResponseCodes.Messages.DomainValidation.Message013);
        }

        if (c.PerceptionAmount is null)
        {
            error("exchangeRate", AppResponseMessages.DomainValidation.Message014, AppResponseCodes.Messages.DomainValidation.Message014);
        }
    }

    private static void ValidateWithholding(Document c, bool hasWithholding, bool export, ValidationErrorHandler error)
    {
        if (!hasWithholding)
        {
            return;
        }

        if (export || c.OperationType is OperationType.DetractionSubject or OperationType.PerceptionSubject)
        {
            error("withholding", AppResponseMessages.DomainValidation.Message015, AppResponseCodes.Messages.DomainValidation.Message015);
            return;
        }

        // ERR-3262: el cliente debe tener RUC (y ser agente de retención).
        if (c.CustomerDocumentType != IdentityDocumentType.Ruc)
        {
            error("withholding", AppResponseMessages.DomainValidation.Message016, AppResponseCodes.Messages.DomainValidation.Message016);
        }

        var enSoles = TaxOperations.EnSoles(c.Total, c.Currency, c.ExchangeRate);
        if (enSoles is null)
        {
            error("exchangeRate", AppResponseMessages.DomainValidation.Message017, AppResponseCodes.Messages.DomainValidation.Message017);
        }
        else if (enSoles <= TaxOperations.MinSoleWithholding)
        {
            error("withholding", AppResponseMessages.DomainValidation.Message018, AppResponseCodes.Messages.DomainValidation.Message018);
        }
    }

    private static void ValidatePrepayments(Document c, bool hasPrepayments, ValidationErrorHandler error)
    {
        if (!hasPrepayments)
        {
            return;
        }

        if (c.IsPrepayment)
        {
            error(PrepaymentField, AppResponseMessages.DomainValidation.Message019, AppResponseCodes.Messages.DomainValidation.Message019);
        }

        if (c.TaxablePrepayments > c.TaxableTotal + SunatTolerance
            || c.ExemptPrepayments > c.ExemptTotal + SunatTolerance
            || c.NontaxablePrepayments > c.NontaxableTotal + SunatTolerance)
        {
            error(PrepaymentField, AppResponseMessages.DomainValidation.Message020, AppResponseCodes.Messages.DomainValidation.Message020);
        }

        if (c.Total < 0)
        {
            error(PrepaymentField, AppResponseMessages.DomainValidation.Message021, AppResponseCodes.Messages.DomainValidation.Message021);
        }

        if (c.PrepaymentsTotal > 0 && c.Prepayments.Any(a => a.Total <= 0))
        {
            error(PrepaymentField, AppResponseMessages.DomainValidation.Message022, AppResponseCodes.Messages.DomainValidation.Message022);
        }
    }

    [GeneratedRegex("^[0-9][0-9-]{4,29}$")]
    private static partial Regex BankAccount();
}