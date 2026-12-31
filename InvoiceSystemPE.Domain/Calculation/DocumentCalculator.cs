using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Catalogs;

namespace InvoiceSystemPE.Domain.Calculation;

/// <summary>
/// Calcula los importes de una factura o boleta a partir de lo que ingresa el usuario
/// (cantidad y precio con IGV), como los valida SUNAT. No depende de la base de datos.
/// Reglas y códigos de error de SUNAT: <c>docs/EMISION-SUNAT.md</c>, sección 1.3.
/// </summary>
/// <remarks>
/// Criterio de redondeo: lo que paga el cliente manda. El total del ítem es precio × cantidad
/// redondeado a 2 decimales; el valor de venta se obtiene quitándole el IGV, y el IGV es la diferencia.
/// Así el total nunca difiere en céntimos del precio que vio el cliente, y la diferencia con
/// "base × tasa" queda muy por debajo de la tolerancia de SUNAT (± 1).
/// </remarks>
public static class DocumentCalculator
{

    /// <summary>
    /// Define el valor constante UnitDecimals.
    /// </summary>
    private const int UnitDecimals = 10;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="items">Valor de entrada 'items'.</param>
    /// <param name="parameters">Valor de entrada 'parameters'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static CalculationResult Calculate(IReadOnlyList<SaleItem> items, CalculationParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(parameters);

        if (items.Count == 0)
        {
            throw new ArgumentException(AppResponseMessages.TechnicalErrors.Message015, nameof(items));
        }

        ValidatePercentage(parameters.IgvPercentage, AppResponseMessages.ValidationFragments.TaxRate);
        ValidatePercentage(parameters.PercentageGlobalDiscount, AppResponseMessages.ValidationFragments.GlobalDiscount);

        if (parameters.IcbperPerBag < 0)
        {
            throw new ArgumentException(AppResponseMessages.TechnicalErrors.Message016, nameof(parameters));
        }

        var rate = parameters.IgvPercentage / 100m;
        var calculatedItems = items.Select((item, index) => CalculateItem(item, index + 1, rate, parameters.IcbperPerBag)).ToList();

        return new CalculationResult(calculatedItems, CalculateTotals(items, calculatedItems, rate, parameters.PercentageGlobalDiscount));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="item">Valor de entrada 'item'.</param>
    /// <param name="number">Valor de entrada 'number'.</param>
    /// <param name="rate">Valor de entrada 'rate'.</param>
    /// <param name="icbperPerBag">Valor de entrada 'icbperPerBag'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static CalculatedItem CalculateItem(SaleItem item, int number, decimal rate, decimal icbperPerBag)
    {
        if (item.Quantity <= 0)
        {
            throw new ArgumentException(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.TechnicalTemplates.Message001, (object)(number)));
        }

        if (item.UnitPrice <= 0)
        {
            throw new ArgumentException(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.TechnicalTemplates.Message002, (object)(number)));
        }

        ValidatePercentage(item.PercentageDiscount, string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.ValidationFragments.ItemDiscount, number));
        var withDiscount = item.PercentageDiscount != 0 || item.AmountDiscount != 0;

        var affectation = item.IgvAffectationType;
        var icbper = item.IcbperTaxable ? Round(item.Quantity * icbperPerBag) : 0m;

        if (IgvAffectationType.IsFree(affectation))
        {
            if (withDiscount)
            {
                throw new ArgumentException(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.TechnicalTemplates.Message003, (object)(number)));
            }

            // No se cobra: el valor unitario va en 0 y el precio ingresado es el valor referencial.
            var referentialValue = Round(item.Quantity * item.UnitPrice);
            var reportedIgv = IgvAffectationType.IsTaxable(affectation) ? Round(referentialValue * rate) : 0m;

            return new CalculatedItem(0m, 0m, item.UnitPrice, 0m, 0m, referentialValue, reportedIgv, icbper, icbper);
        }

        if (!IgvAffectationType.IsOnerous(affectation) || affectation == IgvAffectationType.IvapTaxable)
        {
            throw new ArgumentException(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.TechnicalTemplates.Message004, (object)(number), (object)(affectation)));
        }

        var itemRate = affectation == IgvAffectationType.Taxable ? rate : 0m;

        var unitValue = Math.Round(item.UnitPrice / (1m + itemRate), UnitDecimals, MidpointRounding.AwayFromZero);
        var charged = Charged(item, number);
        var saleValue = Round(charged / (1m + itemRate));
        var igv = charged - saleValue;

        var discountBase = withDiscount ? Round(item.Quantity * unitValue) : 0m;
        var discount = withDiscount ? discountBase - saleValue : 0m;
        var unitPrice = withDiscount
            ? Math.Round(charged / item.Quantity, UnitDecimals, MidpointRounding.AwayFromZero)
            : item.UnitPrice;

        return new CalculatedItem(unitValue, unitPrice, 0m, discountBase, discount, saleValue, igv, icbper, charged + icbper);
    }

    /// <summary>
    /// Lo que se cobra por la línea, con IGV: precio × cantidad menos el descuento, por porcentaje o por monto (uno u
    /// otro). El descuento por monto debe dejar algo por cobrar.
    /// </summary>
    /// <param name="item">Ítem de la venta.</param>
    /// <param name="number">Número del ítem, para el mensaje de error.</param>
    /// <returns>El importe cobrado, redondeado a 2 decimales.</returns>
    private static decimal Charged(SaleItem item, int number)
    {
        if (item.AmountDiscount == 0)
        {
            return Round(item.Quantity * item.UnitPrice * (1m - (item.PercentageDiscount / 100m)));
        }

        var gross = Round(item.Quantity * item.UnitPrice);
        if (item.PercentageDiscount != 0 || item.AmountDiscount < 0 || item.AmountDiscount >= gross)
        {
            throw new ArgumentException(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.TechnicalTemplates.Message020, number));
        }

        return gross - Round(item.AmountDiscount);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="items">Valor de entrada 'items'.</param>
    /// <param name="calculatedItems">Valor de entrada 'calculatedItems'.</param>
    /// <param name="rate">Valor de entrada 'rate'.</param>
    /// <param name="percentageGlobalDiscount">Valor de entrada 'percentageGlobalDiscount'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static CalculatedTotals CalculateTotals(IReadOnlyList<SaleItem> items, IReadOnlyList<CalculatedItem> calculatedItems, decimal rate, decimal percentageGlobalDiscount)
    {
        // <summary>
        // Suma el valor indicado para los ítems cuya afectación cumple el filtro.
        // </summary>
        // <param name="filter">Regla que determina los ítems a incluir.</param>
        // <param name="value">Selector del importe que se sumará.</param>
        // <returns>La suma de los importes seleccionados.</returns>
        decimal Add(Func<string, bool> filter, Func<CalculatedItem, decimal> value)
        {
            return items.Zip(calculatedItems).Where(pair => filter(pair.First.IgvAffectationType)).Sum(pair => value(pair.Second));
        }
        // <summary>
        // Comprueba que una afectación coincide con el código esperado.
        // </summary>
        // <param name="affectation">Código de afectación del ítem.</param>
        // <param name="expected">Código de afectación que se espera encontrar.</param>
        // <returns><see langword="true"/> cuando ambos códigos coinciden.</returns>
        static bool Charged(string affectation, string expected)
        {
            return affectation == expected;
        }
        var grossTaxable = Add(a => Charged(a, IgvAffectationType.Taxable), i => i.SaleValue);
        var grossExempt = Add(a => Charged(a, IgvAffectationType.Exempt), i => i.SaleValue);
        var grossNontaxable = Add(a => Charged(a, IgvAffectationType.Nontaxable), i => i.SaleValue);
        var grossExport = Add(a => Charged(a, IgvAffectationType.Export), i => i.SaleValue);
        var igvItems = Add(a => Charged(a, IgvAffectationType.Taxable), i => i.Igv);

        var factor = 1m - (percentageGlobalDiscount / 100m);
        var taxable = Round(grossTaxable * factor);
        var exempt = Round(grossExempt * factor);
        var nontaxable = Round(grossNontaxable * factor);
        var export = Round(grossExport * factor);

        var globalDiscountBase = percentageGlobalDiscount == 0 ? 0m : grossTaxable + grossExempt + grossNontaxable + grossExport;
        var saleValue = taxable + exempt + nontaxable + export;
        var globalDiscount = percentageGlobalDiscount == 0 ? 0m : globalDiscountBase - saleValue;

        // Sin descuento global, el IGV es la suma de los ítems (cuadra con lo cobrado por línea).
        // Con descuento global hay que recalcularlo sobre la base ya descontada.
        var igv = percentageGlobalDiscount == 0 ? igvItems : Round(taxable * rate);

        var icbper = calculatedItems.Sum(i => i.Icbper);
        var taxes = igv + icbper;

        return new CalculatedTotals(
            TaxableTotal: taxable,
            ExemptTotal: exempt,
            NontaxableTotal: nontaxable,
            ExportTotal: export,
            FreeTotal: Add(IgvAffectationType.IsFree, i => i.SaleValue),
            FreeIgv: Add(IgvAffectationType.IsFree, i => i.Igv),
            GlobalDiscountBase: globalDiscountBase,
            GlobalDiscount: globalDiscount,
            DiscountsTotal: calculatedItems.Sum(i => i.Discount) + globalDiscount,
            TotalIgv: igv,
            TotalIcbper: icbper,
            TaxesTotal: taxes,
            SaleValueTotal: saleValue,
            SalePriceTotal: saleValue + taxes,
            Total: saleValue + taxes);
    }

    /// <summary>
    /// Valida la información recibida.
    /// </summary>
    /// <param name="percentage">Valor de entrada 'percentage'.</param>
    /// <param name="name">Valor de entrada 'name'.</param>
    private static void ValidatePercentage(decimal percentage, string name)
    {
        if (percentage is < 0m or >= 100m)
        {
            throw new ArgumentException(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.TechnicalTemplates.Message005, (object)(name)));
        }
    }

    /// <summary>
    /// Redondeo comercial a 2 decimales (la mitad hacia arriba).
    /// </summary>
    /// <param name="amount">Valor de entrada 'amount'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static decimal Round(decimal amount)
    {
        return Math.Round(amount, 2, MidpointRounding.AwayFromZero);
    }
}