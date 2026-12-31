using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Calculation;

/// <summary>
/// Importes de las operaciones tributarias de una factura: anticipos descontados, detracción, percepción y retención
/// del IGV, según la hoja "Factura2_0" de las reglas de validación de SUNAT. Se aplican después de calcular los totales
/// de los ítems (<see cref="CalculatedDocument"/>).
/// </summary>
public static class TaxOperations
{
    /// <summary>
    /// Tasa de la retención del IGV (3 %).
    /// </summary>
    public const decimal WithholdingRate = 3m;

    /// <summary>
    /// La retención solo aplica a operaciones de más de S/ 700.
    /// </summary>
    public const decimal MinSoleWithholding = 700m;

    /// <summary>
    /// Tasa de la percepción según el régimen (catálogo 53).
    /// </summary>
    /// <param name="code">51, 52 o 53.</param>
    /// <returns>Porcentaje, o null si el régimen no existe.</returns>
    public static decimal? PerceptionRate(string code)
    {
        return code switch
        {
            DiscountCharge.InternalSalePerception => 2m,
            DiscountCharge.FuelPerception => 1m,
            DiscountCharge.SpecialRatePerception => 0.5m,
            _ => null
        };
    }

    /// <summary>
    /// Convierte un importe a soles con el tipo de cambio (los importes en soles se devuelven tal cual).
    /// </summary>
    /// <param name="amount">Importe en la moneda del comprobante.</param>
    /// <param name="currency">Moneda del comprobante.</param>
    /// <param name="exchangeRate">Tipo de cambio (soles por unidad de moneda).</param>
    /// <returns>Importe en soles, o null si falta el tipo de cambio.</returns>
    public static decimal? EnSoles(decimal amount, string currency, decimal? exchangeRate)
    {
        if (currency == Currency.Soles)
        {
            return amount;
        }

        if (exchangeRate is > 0)
        {
            return Round(amount * exchangeRate.Value);
        }

        return null;
    }

    /// <summary>
    /// Fija el total precio de venta y descuenta los anticipos: el IGV se calcula sobre la base gravada menos los
    /// anticipos gravados (SUNAT ERR-3277/3291) y el importe a pagar es el precio de venta menos el total de anticipos
    /// (ERR-3280).
    /// </summary>
    /// <param name="document">Comprobante con los totales de sus ítems y, si corresponde, sus anticipos.</param>
    public static void ApplyPrepayments(Document document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var saleValue = document.TaxableTotal + document.ExemptTotal + document.NontaxableTotal + document.ExportTotal;
        document.SalePriceTotal = saleValue + document.TaxesTotal;

        if (document.Prepayments.Count == 0)
        {
            document.PrepaymentsTotal = 0m;
            document.TaxablePrepayments = 0m;
            document.ExemptPrepayments = 0m;
            document.NontaxablePrepayments = 0m;
            return;
        }

        document.TaxablePrepayments = document.Prepayments.Sum(a => a.Taxable);
        document.ExemptPrepayments = document.Prepayments.Sum(a => a.Exempt);
        document.NontaxablePrepayments = document.Prepayments.Sum(a => a.Nontaxable);
        document.PrepaymentsTotal = document.Prepayments.Sum(a => a.Total);

        var taxableBase = Math.Max(0m, document.TaxableTotal - document.TaxablePrepayments);
        document.TotalIgv = Round(taxableBase * document.IgvPercentage / 100m);
        document.TaxesTotal = document.TotalIgv + document.TotalIcbper;
        document.Total = document.SalePriceTotal - document.PrepaymentsTotal;
        document.AmountInWords = AmountInWords.Convert(Math.Max(0m, document.Total), document.Currency);
    }

    /// <summary>
    /// Calcula la detracción: porcentaje del importe total en soles, redondeado sin decimales (así se deposita en el
    /// Banco de la Nación).
    /// </summary>
    /// <param name="document">Factura con su importe total.</param>
    /// <param name="code">Catálogo 54.</param>
    /// <param name="percentage">Porcentaje de detracción.</param>
    /// <param name="account">Cuenta de detracciones del emisor.</param>
    /// <param name="paymentMethod">Catálogo 59.</param>
    public static void ApplyDetraction(Document document, string code, decimal percentage, string account, string paymentMethod)
    {
        ArgumentNullException.ThrowIfNull(document);
        document.DetractionCode = code;
        document.DetractionPercentage = percentage;
        document.AccountDetraction = account;
        document.DetractionPaymentMethod = paymentMethod;
        var enSoles = EnSoles(document.Total, document.Currency, document.ExchangeRate);
        document.DetractionAmount = enSoles is null ? null : Math.Round(enSoles.Value * percentage / 100m, 0, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Calcula la percepción sobre el importe total en soles.
    /// </summary>
    /// <param name="document">Factura con su importe total.</param>
    /// <param name="code">Régimen: 51, 52 o 53.</param>
    public static void ApplyPerception(Document document, string code)
    {
        ArgumentNullException.ThrowIfNull(document);
        document.PerceptionCode = code;
        var rate = PerceptionRate(code);
        var baseSoles = EnSoles(document.Total, document.Currency, document.ExchangeRate);
        document.PerceptionPercentage = rate;
        if (rate is null || baseSoles is null)
        {
            document.PerceptionBase = null;
            document.PerceptionAmount = null;
            document.TotalPerception = null;
            return;
        }

        document.PerceptionBase = baseSoles;
        document.PerceptionAmount = Round(baseSoles.Value * rate.Value / 100m);
        document.TotalPerception = baseSoles + document.PerceptionAmount;
    }

    /// <summary>
    /// Calcula la retención del IGV (3 % del importe total, en la moneda del comprobante).
    /// </summary>
    /// <param name="document">Factura con su importe total.</param>
    public static void ApplyWithholding(Document document)
    {
        ArgumentNullException.ThrowIfNull(document);
        document.WithholdingPercentage = WithholdingRate;
        document.WithholdingBase = document.Total;
        document.WithholdingAmount = Round(document.Total * WithholdingRate / 100m);
    }

    /// <summary>
    /// Monto neto pendiente de pago de una factura al crédito: el importe total menos la detracción y la retención
    /// (en la moneda del comprobante).
    /// </summary>
    /// <param name="document">Factura.</param>
    /// <returns>Monto neto pendiente.</returns>
    public static decimal PendingNet(Document document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var detraction = document.DetractionAmount ?? 0m;
        if (detraction > 0 && document.Currency != Currency.Soles)
        {
            detraction = document.ExchangeRate is > 0 ? Round(detraction / document.ExchangeRate.Value) : 0m;
        }

        return document.Total - detraction - (document.WithholdingAmount ?? 0m);
    }

    private static decimal Round(decimal amount)
    {
        return Math.Round(amount, 2, MidpointRounding.AwayFromZero);
    }
}