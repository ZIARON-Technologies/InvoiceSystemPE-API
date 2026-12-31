using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Calculation;

/// <summary>Lleva el resultado del cálculo a las entidades <see cref="Document"/> y <see cref="DocumentLine"/>.</summary>
public static class CalculatedDocument
{
    /// <summary>
    /// Calcula las líneas y deja en el comprobante sus ítems, totales, tasa del IGV y monto en letras.
    /// Reemplaza los ítems que tuviera. La moneda del comprobante debe estar definida antes.
    /// </summary>
    /// <remarks>
    /// En una operación gratuita, <see cref="DocumentLine.UnitPrice"/> guarda el valor referencial
    /// unitario y <see cref="DocumentLine.UnitValue"/> queda en 0.
    /// </remarks>
    /// <param name="document">Valor de entrada 'document'.</param>
    /// <param name="lines">Valor de entrada 'lines'.</param>
    /// <param name="parameters">Valor de entrada 'parameters'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static CalculationResult Apply(Document document, IReadOnlyList<SaleLine> lines, CalculationParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(lines);

        var result = DocumentCalculator.Calculate([.. lines.Select(l => l.Sale)], parameters);

        document.Items.Clear();
        for (var i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            var calculated = result.Items[i];
            var affectation = line.Sale.IgvAffectationType;
            var isFree = IgvAffectationType.IsFree(affectation);

            document.Items.Add(new DocumentLine
            {
                CompanyId = document.CompanyId,
                Order = i + 1,
                ProductId = line.ProductId,
                Code = line.Code,
                Description = line.Description,
                UnitOfMeasure = line.UnitOfMeasure,
                SunatProductCode = line.SunatProductCode,
                Quantity = line.Sale.Quantity,
                UnitValue = calculated.UnitValue,
                UnitPrice = isFree ? calculated.UnitReferentialValue : calculated.UnitPrice,
                IgvAffectationType = affectation,
                IgvPercentage = IgvAffectationType.IsTaxable(affectation) ? parameters.IgvPercentage : 0m,
                Discount = calculated.Discount,
                SaleValue = calculated.SaleValue,
                Igv = calculated.Igv,
                Icbper = calculated.Icbper,
                Total = calculated.Total
            });
        }

        var totals = result.Totals;
        document.TaxableTotal = totals.TaxableTotal;
        document.ExemptTotal = totals.ExemptTotal;
        document.NontaxableTotal = totals.NontaxableTotal;
        document.ExportTotal = totals.ExportTotal;
        document.FreeTotal = totals.FreeTotal;
        document.GlobalDiscount = totals.GlobalDiscount;
        document.DiscountsTotal = totals.DiscountsTotal;
        document.TotalIgv = totals.TotalIgv;
        document.TotalIcbper = totals.TotalIcbper;
        document.TaxesTotal = totals.TaxesTotal;
        document.IgvPercentage = parameters.IgvPercentage;
        document.Total = totals.Total;
        document.AmountInWords = AmountInWords.Convert(totals.Total, document.Currency);

        return result;
    }
}