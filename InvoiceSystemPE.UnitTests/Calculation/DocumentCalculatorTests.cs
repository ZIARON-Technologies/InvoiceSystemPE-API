using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Domain.Calculation;
using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.UnitTests.Calculation;

/// <summary>
/// Pruebas de document calculator.
/// </summary>
[TestFixture]
public class DocumentCalculatorTests
{

    /// <summary>
    /// Almacena el estado asociado a Igv18.
    /// </summary>
    private static readonly CalculationParameters Igv18 = new(IgvPercentage: 18m, IcbperPerBag: 0.50m);

    /// <summary>
    /// Almacena el estado asociado a ExpectedTotalsByItem.
    /// </summary>
    private static readonly decimal[] ExpectedTotalsByItem = [9.90m, 10.50m, 0.10m, 13.93m];

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="quantity">Valor de entrada 'quantity'.</param>
    /// <param name="price">Valor de entrada 'price'.</param>
    /// <param name="discount">Valor de entrada 'discount'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static SaleItem Taxable(decimal quantity, decimal price, decimal discount = 0m)
    {
        return new(quantity, price, IgvAffectationType.Taxable, discount);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void A_item_taxable_of_118_separates_value_and_igv()
    {
        var result = DocumentCalculator.Calculate([Taxable(1, 118.00m)], Igv18);

        var item = result.Items[0];
        using (Assert.EnterMultipleScope())
        {
            Assert.That(item.UnitValue, Is.EqualTo(100m));
            Assert.That(item.UnitPrice, Is.EqualTo(118.00m));
            Assert.That(item.SaleValue, Is.EqualTo(100.00m));
            Assert.That(item.Igv, Is.EqualTo(18.00m));
            Assert.That(item.Total, Is.EqualTo(118.00m));
            Assert.That(result.Totals.TaxableTotal, Is.EqualTo(100.00m));
            Assert.That(result.Totals.TotalIgv, Is.EqualTo(18.00m));
            Assert.That(result.Totals.Total, Is.EqualTo(118.00m));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void The_total_always_matches_with_it_that_pays_the_customer()
    {
        // Precios que no dividen exacto entre 1.18.
        var result = DocumentCalculator.Calculate(
            [Taxable(1, 9.90m), Taxable(3, 3.50m), Taxable(1, 0.10m), Taxable(7, 1.99m)], Igv18);

        var totals = result.Totals;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Items.Select(i => i.Total), Is.EqualTo(ExpectedTotalsByItem));
            Assert.That(totals.Total, Is.EqualTo(34.43m));
            Assert.That(totals.TaxableTotal + totals.TotalIgv, Is.EqualTo(34.43m));
            Assert.That(totals.TaxableTotal, Is.EqualTo(result.Items.Sum(i => i.SaleValue)));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Meets_the_tolerances_of_sunat_by_item_and_in_totals()
    {
        var items = Enumerable.Range(1, 60).Select(n => Taxable(n % 7 + 1, 0.37m * n + 0.05m)).ToList();

        var result = DocumentCalculator.Calculate(items, Igv18);

        using (Assert.EnterMultipleScope())
        {
            foreach (var (sale, item) in items.Zip(result.Items))
            {
                // ERR-3271: valor de venta = valor unitario × cantidad. ERR-3103: IGV = base × tasa. Tolerancia ± 1.
                Assert.That(item.SaleValue, Is.EqualTo(item.UnitValue * sale.Quantity).Within(0.01m));
                Assert.That(item.Igv, Is.EqualTo(item.SaleValue * 0.18m).Within(0.01m));
            }

            // ERR-3291: IGV total = base gravada × tasa (± 1).
            Assert.That(result.Totals.TotalIgv, Is.EqualTo(result.Totals.TaxableTotal * 0.18m).Within(1m));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Exempt_and_nontaxable_not_carry_igv()
    {
        var result = DocumentCalculator.Calculate(
        [
            new SaleItem(2, 50.00m, IgvAffectationType.Exempt),
            new SaleItem(1, 30.00m, IgvAffectationType.Nontaxable)
        ], Igv18);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Items.All(i => i.Igv == 0m), Is.True);
            Assert.That(result.Items[0].UnitValue, Is.EqualTo(50.00m));
            Assert.That(result.Totals.ExemptTotal, Is.EqualTo(100.00m));
            Assert.That(result.Totals.NontaxableTotal, Is.EqualTo(30.00m));
            Assert.That(result.Totals.TaxableTotal, Is.Zero);
            Assert.That(result.Totals.TotalIgv, Is.Zero);
            Assert.That(result.Totals.Total, Is.EqualTo(130.00m));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Document_mixed_separates_each_type_of_operation()
    {
        var result = DocumentCalculator.Calculate(
        [
            Taxable(1, 118.00m),
            new SaleItem(1, 50.00m, IgvAffectationType.Exempt),
            new SaleItem(1, 20.00m, IgvAffectationType.Nontaxable)
        ], Igv18);

        var totals = result.Totals;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(totals.TaxableTotal, Is.EqualTo(100.00m));
            Assert.That(totals.ExemptTotal, Is.EqualTo(50.00m));
            Assert.That(totals.NontaxableTotal, Is.EqualTo(20.00m));
            Assert.That(totals.SaleValueTotal, Is.EqualTo(170.00m));
            Assert.That(totals.TotalIgv, Is.EqualTo(18.00m));
            Assert.That(totals.SalePriceTotal, Is.EqualTo(188.00m));
            Assert.That(totals.Total, Is.EqualTo(188.00m));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Discount_by_item_reduce_the_base_and_the_igv()
    {
        var result = DocumentCalculator.Calculate([Taxable(2, 118.00m, discount: 10m)], Igv18);

        var item = result.Items[0];
        using (Assert.EnterMultipleScope())
        {
            Assert.That(item.UnitValue, Is.EqualTo(100m));
            Assert.That(item.DiscountBase, Is.EqualTo(200.00m));
            Assert.That(item.Discount, Is.EqualTo(20.00m));
            Assert.That(item.SaleValue, Is.EqualTo(180.00m));
            Assert.That(item.Igv, Is.EqualTo(32.40m));
            Assert.That(item.Total, Is.EqualTo(212.40m));
            Assert.That(item.UnitPrice, Is.EqualTo(106.20m));
            Assert.That(result.Totals.DiscountsTotal, Is.EqualTo(20.00m));
        }
    }

    /// <summary>
    /// Descuento por monto con IGV (como en un ticket de supermercado): el cliente paga exactamente el importe menos el
    /// descuento, y lo guardado permite volver a mostrar el precio de lista y el descuento con IGV.
    /// </summary>
    [Test]
    public void Discount_by_amount_charges_exact_and_can_return_to_show()
    {
        var result = DocumentCalculator.Calculate([new SaleItem(2, 6.90m, IgvAffectationType.Taxable, AmountDiscount: 0.90m)], Igv18);

        var calculated = result.Items[0];
        var saved = new DocumentLine
        {
            Quantity = 2,
            IgvAffectationType = IgvAffectationType.Taxable,
            IgvPercentage = 18m,
            UnitValue = calculated.UnitValue,
            UnitPrice = calculated.UnitPrice,
            Discount = calculated.Discount,
            Total = calculated.Total
        };
        using (Assert.EnterMultipleScope())
        {
            Assert.That(calculated.Total, Is.EqualTo(12.90m), "13.80 menos 0.90.");
            Assert.That(calculated.SaleValue + calculated.Igv, Is.EqualTo(12.90m));
            Assert.That(calculated.Discount, Is.GreaterThan(0m));
            Assert.That(ItemAmounts.ListPrice(saved), Is.EqualTo(6.90m));
            Assert.That(ItemAmounts.DiscountWithIgv(saved), Is.EqualTo(0.90m));
        }
    }

    /// <summary>El descuento por monto no se combina con el porcentaje ni puede dejar la línea en cero.</summary>
    [Test]
    public void Discount_by_amount_not_combines_nor_covers_all_the_item()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(() => DocumentCalculator.Calculate([new SaleItem(1, 10m, IgvAffectationType.Taxable, 5m, AmountDiscount: 1m)], Igv18),
                Throws.ArgumentException);
            Assert.That(() => DocumentCalculator.Calculate([new SaleItem(1, 10m, IgvAffectationType.Taxable, AmountDiscount: 10m)], Igv18),
                Throws.ArgumentException);
            Assert.That(DocumentCalculator.Calculate([new SaleItem(1, 10m, IgvAffectationType.Exempt, AmountDiscount: 2.5m)], Igv18).Items[0].Total,
                Is.EqualTo(7.50m));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Discount_global_reduce_all_the_bases_and_recalculates_the_igv()
    {
        var result = DocumentCalculator.Calculate(
            [Taxable(1, 118.00m), new SaleItem(1, 100.00m, IgvAffectationType.Exempt)],
            Igv18 with
            {
                PercentageGlobalDiscount = 10m
            });

        var totals = result.Totals;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(totals.GlobalDiscountBase, Is.EqualTo(200.00m));
            Assert.That(totals.GlobalDiscount, Is.EqualTo(20.00m));
            Assert.That(totals.TaxableTotal, Is.EqualTo(90.00m));
            Assert.That(totals.ExemptTotal, Is.EqualTo(90.00m));
            Assert.That(totals.TotalIgv, Is.EqualTo(16.20m));
            Assert.That(totals.Total, Is.EqualTo(196.20m));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void One_bonus_free_reports_but_not_charges()
    {
        var result = DocumentCalculator.Calculate(
            [Taxable(1, 118.00m), new SaleItem(2, 10.00m, "15")], Igv18);

        var free = result.Items[1];
        var totals = result.Totals;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(free.UnitValue, Is.Zero);
            Assert.That(free.UnitReferentialValue, Is.EqualTo(10.00m));
            Assert.That(free.SaleValue, Is.EqualTo(20.00m));
            Assert.That(free.Igv, Is.EqualTo(3.60m));
            Assert.That(free.Total, Is.Zero);
            Assert.That(totals.FreeTotal, Is.EqualTo(20.00m));
            Assert.That(totals.FreeIgv, Is.EqualTo(3.60m));
            Assert.That(totals.TaxableTotal, Is.EqualTo(100.00m));
            Assert.That(totals.TotalIgv, Is.EqualTo(18.00m));
            Assert.That(totals.Total, Is.EqualTo(118.00m));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void One_transfer_free_nontaxable_not_reports_igv()
    {
        var result = DocumentCalculator.Calculate([Taxable(1, 11.80m), new SaleItem(1, 25.00m, "32")], Igv18);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Items[1].Igv, Is.Zero);
            Assert.That(result.Totals.FreeTotal, Is.EqualTo(25.00m));
            Assert.That(result.Totals.FreeIgv, Is.Zero);
            Assert.That(result.Totals.Total, Is.EqualTo(11.80m));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void The_bags_plastic_sum_icbper()
    {
        var result = DocumentCalculator.Calculate(
            [Taxable(1, 59.00m), new SaleItem(3, 0.10m, IgvAffectationType.Taxable, IcbperTaxable: true)], Igv18);

        var bags = result.Items[1];
        var totals = result.Totals;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(bags.Icbper, Is.EqualTo(1.50m));
            Assert.That(bags.Total, Is.EqualTo(1.80m));
            Assert.That(totals.TotalIcbper, Is.EqualTo(1.50m));
            Assert.That(totals.TaxesTotal, Is.EqualTo(totals.TotalIgv + 1.50m));
            Assert.That(totals.Total, Is.EqualTo(60.80m));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Calculates_with_the_rate_of_igv_that_receives()
    {
        var result = DocumentCalculator.Calculate([Taxable(1, 110.50m)], new CalculationParameters(IgvPercentage: 10.5m));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Items[0].SaleValue, Is.EqualTo(100.00m));
            Assert.That(result.Items[0].Igv, Is.EqualTo(10.50m));
            Assert.That(result.Totals.Total, Is.EqualTo(110.50m));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Accepts_quantities_with_decimals()
    {
        var result = DocumentCalculator.Calculate([Taxable(0.375m, 23.90m)], Igv18);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Items[0].Total, Is.EqualTo(8.96m));
            Assert.That(result.Items[0].SaleValue + result.Items[0].Igv, Is.EqualTo(8.96m));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Rejects_data_invalid_with_a_message_light()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(() => DocumentCalculator.Calculate([], Igv18),
                Throws.ArgumentException.With.Message.Contains("al menos un ítem"));
            Assert.That(() => DocumentCalculator.Calculate([Taxable(0, 10m)], Igv18),
                Throws.ArgumentException.With.Message.Contains("Ítem 1: la cantidad"));
            Assert.That(() => DocumentCalculator.Calculate([Taxable(1, 10m), Taxable(1, 0m)], Igv18),
                Throws.ArgumentException.With.Message.Contains("Ítem 2: el precio"));
            Assert.That(() => DocumentCalculator.Calculate([Taxable(1, 10m, discount: 100m)], Igv18),
                Throws.ArgumentException.With.Message.Contains("descuento"));
            Assert.That(() => DocumentCalculator.Calculate([new SaleItem(1, 10m, "99")], Igv18),
                Throws.ArgumentException.With.Message.Contains("no está soportado"));
            Assert.That(() => DocumentCalculator.Calculate([new SaleItem(1, 10m, IgvAffectationType.IvapTaxable)], Igv18),
                Throws.ArgumentException.With.Message.Contains("no está soportado"));
            Assert.That(() => DocumentCalculator.Calculate([new SaleItem(1, 10m, "15", PercentageDiscount: 5m)], Igv18),
                Throws.ArgumentException.With.Message.Contains("gratuita"));
        }
    }
}