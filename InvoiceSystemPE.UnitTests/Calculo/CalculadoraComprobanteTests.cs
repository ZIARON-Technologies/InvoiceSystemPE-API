using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Domain.Calculo;
using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.UnitTests.Calculo;

[TestFixture]
public class CalculadoraComprobanteTests
{

    /// <summary>
    /// Almacena el estado asociado a Igv18.
    /// </summary>
    private static readonly ParametrosCalculo Igv18 = new(PorcentajeIgv: 18m, IcbperPorBolsa: 0.50m);

    /// <summary>
    /// Almacena el estado asociado a TotalesEsperadosPorItem.
    /// </summary>
    private static readonly decimal[] TotalesEsperadosPorItem = [9.90m, 10.50m, 0.10m, 13.93m];

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cantidad">Valor de entrada 'cantidad'.</param>
    /// <param name="precio">Valor de entrada 'precio'.</param>
    /// <param name="descuento">Valor de entrada 'descuento'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static ItemVenta Gravado(decimal cantidad, decimal precio, decimal descuento = 0m)
    {
        return new(cantidad, precio, TipoAfectacionIgv.Gravado, descuento);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Un_item_gravado_de_118_separa_valor_e_igv()
    {
        var resultado = CalculadoraComprobante.Calcular([Gravado(1, 118.00m)], Igv18);

        var item = resultado.Items[0];
        using (Assert.EnterMultipleScope())
        {
            Assert.That(item.ValorUnitario, Is.EqualTo(100m));
            Assert.That(item.PrecioUnitario, Is.EqualTo(118.00m));
            Assert.That(item.ValorVenta, Is.EqualTo(100.00m));
            Assert.That(item.Igv, Is.EqualTo(18.00m));
            Assert.That(item.Total, Is.EqualTo(118.00m));
            Assert.That(resultado.Totales.TotalGravado, Is.EqualTo(100.00m));
            Assert.That(resultado.Totales.TotalIgv, Is.EqualTo(18.00m));
            Assert.That(resultado.Totales.Total, Is.EqualTo(118.00m));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void El_total_siempre_coincide_con_lo_que_paga_el_cliente()
    {
        // Precios que no dividen exacto entre 1.18.
        var resultado = CalculadoraComprobante.Calcular(
            [Gravado(1, 9.90m), Gravado(3, 3.50m), Gravado(1, 0.10m), Gravado(7, 1.99m)], Igv18);

        var totales = resultado.Totales;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.Items.Select(i => i.Total), Is.EqualTo(TotalesEsperadosPorItem));
            Assert.That(totales.Total, Is.EqualTo(34.43m));
            Assert.That(totales.TotalGravado + totales.TotalIgv, Is.EqualTo(34.43m));
            Assert.That(totales.TotalGravado, Is.EqualTo(resultado.Items.Sum(i => i.ValorVenta)));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Cumple_las_tolerancias_de_SUNAT_por_item_y_en_totales()
    {
        var items = Enumerable.Range(1, 60).Select(n => Gravado(n % 7 + 1, 0.37m * n + 0.05m)).ToList();

        var resultado = CalculadoraComprobante.Calcular(items, Igv18);

        using (Assert.EnterMultipleScope())
        {
            foreach (var (venta, item) in items.Zip(resultado.Items))
            {
                // ERR-3271: valor de venta = valor unitario × cantidad. ERR-3103: IGV = base × tasa. Tolerancia ± 1.
                Assert.That(item.ValorVenta, Is.EqualTo(item.ValorUnitario * venta.Cantidad).Within(0.01m));
                Assert.That(item.Igv, Is.EqualTo(item.ValorVenta * 0.18m).Within(0.01m));
            }

            // ERR-3291: IGV total = base gravada × tasa (± 1).
            Assert.That(resultado.Totales.TotalIgv, Is.EqualTo(resultado.Totales.TotalGravado * 0.18m).Within(1m));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Exonerado_e_inafecto_no_llevan_igv()
    {
        var resultado = CalculadoraComprobante.Calcular(
        [
            new ItemVenta(2, 50.00m, TipoAfectacionIgv.Exonerado),
            new ItemVenta(1, 30.00m, TipoAfectacionIgv.Inafecto)
        ], Igv18);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.Items.All(i => i.Igv == 0m), Is.True);
            Assert.That(resultado.Items[0].ValorUnitario, Is.EqualTo(50.00m));
            Assert.That(resultado.Totales.TotalExonerado, Is.EqualTo(100.00m));
            Assert.That(resultado.Totales.TotalInafecto, Is.EqualTo(30.00m));
            Assert.That(resultado.Totales.TotalGravado, Is.Zero);
            Assert.That(resultado.Totales.TotalIgv, Is.Zero);
            Assert.That(resultado.Totales.Total, Is.EqualTo(130.00m));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Comprobante_mixto_separa_cada_tipo_de_operacion()
    {
        var resultado = CalculadoraComprobante.Calcular(
        [
            Gravado(1, 118.00m),
            new ItemVenta(1, 50.00m, TipoAfectacionIgv.Exonerado),
            new ItemVenta(1, 20.00m, TipoAfectacionIgv.Inafecto)
        ], Igv18);

        var totales = resultado.Totales;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(totales.TotalGravado, Is.EqualTo(100.00m));
            Assert.That(totales.TotalExonerado, Is.EqualTo(50.00m));
            Assert.That(totales.TotalInafecto, Is.EqualTo(20.00m));
            Assert.That(totales.TotalValorVenta, Is.EqualTo(170.00m));
            Assert.That(totales.TotalIgv, Is.EqualTo(18.00m));
            Assert.That(totales.TotalPrecioVenta, Is.EqualTo(188.00m));
            Assert.That(totales.Total, Is.EqualTo(188.00m));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Descuento_por_item_reduce_la_base_y_el_igv()
    {
        var resultado = CalculadoraComprobante.Calcular([Gravado(2, 118.00m, descuento: 10m)], Igv18);

        var item = resultado.Items[0];
        using (Assert.EnterMultipleScope())
        {
            Assert.That(item.ValorUnitario, Is.EqualTo(100m));
            Assert.That(item.BaseDescuento, Is.EqualTo(200.00m));
            Assert.That(item.Descuento, Is.EqualTo(20.00m));
            Assert.That(item.ValorVenta, Is.EqualTo(180.00m));
            Assert.That(item.Igv, Is.EqualTo(32.40m));
            Assert.That(item.Total, Is.EqualTo(212.40m));
            Assert.That(item.PrecioUnitario, Is.EqualTo(106.20m));
            Assert.That(resultado.Totales.TotalDescuentos, Is.EqualTo(20.00m));
        }
    }

    /// <summary>
    /// Descuento por monto con IGV (como en un ticket de supermercado): el cliente paga exactamente el importe menos el
    /// descuento, y lo guardado permite volver a mostrar el precio de lista y el descuento con IGV.
    /// </summary>
    [Test]
    public void Descuento_por_monto_cobra_exacto_y_se_puede_volver_a_mostrar()
    {
        var resultado = CalculadoraComprobante.Calcular([new ItemVenta(2, 6.90m, TipoAfectacionIgv.Gravado, DescuentoMonto: 0.90m)], Igv18);

        var calculado = resultado.Items[0];
        var guardado = new ComprobanteItem
        {
            Cantidad = 2,
            TipoAfectacionIgv = TipoAfectacionIgv.Gravado,
            PorcentajeIgv = 18m,
            ValorUnitario = calculado.ValorUnitario,
            PrecioUnitario = calculado.PrecioUnitario,
            Descuento = calculado.Descuento,
            Total = calculado.Total
        };
        using (Assert.EnterMultipleScope())
        {
            Assert.That(calculado.Total, Is.EqualTo(12.90m), "13.80 menos 0.90.");
            Assert.That(calculado.ValorVenta + calculado.Igv, Is.EqualTo(12.90m));
            Assert.That(calculado.Descuento, Is.GreaterThan(0m));
            Assert.That(ImportesItem.PrecioLista(guardado), Is.EqualTo(6.90m));
            Assert.That(ImportesItem.DescuentoConIgv(guardado), Is.EqualTo(0.90m));
        }
    }

    /// <summary>El descuento por monto no se combina con el porcentaje ni puede dejar la línea en cero.</summary>
    [Test]
    public void Descuento_por_monto_no_se_combina_ni_cubre_todo_el_item()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(() => CalculadoraComprobante.Calcular([new ItemVenta(1, 10m, TipoAfectacionIgv.Gravado, 5m, DescuentoMonto: 1m)], Igv18),
                Throws.ArgumentException);
            Assert.That(() => CalculadoraComprobante.Calcular([new ItemVenta(1, 10m, TipoAfectacionIgv.Gravado, DescuentoMonto: 10m)], Igv18),
                Throws.ArgumentException);
            Assert.That(() => CalculadoraComprobante.Calcular([new ItemVenta(1, 10m, TipoAfectacionIgv.Exonerado, DescuentoMonto: 2.5m)], Igv18).Items[0].Total,
                Is.EqualTo(7.50m));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Descuento_global_reduce_todas_las_bases_y_recalcula_el_igv()
    {
        var resultado = CalculadoraComprobante.Calcular(
            [Gravado(1, 118.00m), new ItemVenta(1, 100.00m, TipoAfectacionIgv.Exonerado)],
            Igv18 with
            {
                DescuentoGlobalPorcentaje = 10m
            });

        var totales = resultado.Totales;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(totales.BaseDescuentoGlobal, Is.EqualTo(200.00m));
            Assert.That(totales.DescuentoGlobal, Is.EqualTo(20.00m));
            Assert.That(totales.TotalGravado, Is.EqualTo(90.00m));
            Assert.That(totales.TotalExonerado, Is.EqualTo(90.00m));
            Assert.That(totales.TotalIgv, Is.EqualTo(16.20m));
            Assert.That(totales.Total, Is.EqualTo(196.20m));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Una_bonificacion_gratuita_se_informa_pero_no_se_cobra()
    {
        var resultado = CalculadoraComprobante.Calcular(
            [Gravado(1, 118.00m), new ItemVenta(2, 10.00m, "15")], Igv18);

        var gratuito = resultado.Items[1];
        var totales = resultado.Totales;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(gratuito.ValorUnitario, Is.Zero);
            Assert.That(gratuito.ValorReferencialUnitario, Is.EqualTo(10.00m));
            Assert.That(gratuito.ValorVenta, Is.EqualTo(20.00m));
            Assert.That(gratuito.Igv, Is.EqualTo(3.60m));
            Assert.That(gratuito.Total, Is.Zero);
            Assert.That(totales.TotalGratuito, Is.EqualTo(20.00m));
            Assert.That(totales.IgvGratuito, Is.EqualTo(3.60m));
            Assert.That(totales.TotalGravado, Is.EqualTo(100.00m));
            Assert.That(totales.TotalIgv, Is.EqualTo(18.00m));
            Assert.That(totales.Total, Is.EqualTo(118.00m));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Una_transferencia_gratuita_inafecta_no_informa_igv()
    {
        var resultado = CalculadoraComprobante.Calcular([Gravado(1, 11.80m), new ItemVenta(1, 25.00m, "32")], Igv18);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.Items[1].Igv, Is.Zero);
            Assert.That(resultado.Totales.TotalGratuito, Is.EqualTo(25.00m));
            Assert.That(resultado.Totales.IgvGratuito, Is.Zero);
            Assert.That(resultado.Totales.Total, Is.EqualTo(11.80m));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Las_bolsas_plasticas_suman_icbper()
    {
        var resultado = CalculadoraComprobante.Calcular(
            [Gravado(1, 59.00m), new ItemVenta(3, 0.10m, TipoAfectacionIgv.Gravado, AfectoIcbper: true)], Igv18);

        var bolsas = resultado.Items[1];
        var totales = resultado.Totales;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(bolsas.Icbper, Is.EqualTo(1.50m));
            Assert.That(bolsas.Total, Is.EqualTo(1.80m));
            Assert.That(totales.TotalIcbper, Is.EqualTo(1.50m));
            Assert.That(totales.TotalImpuestos, Is.EqualTo(totales.TotalIgv + 1.50m));
            Assert.That(totales.Total, Is.EqualTo(60.80m));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Calcula_con_la_tasa_de_igv_que_recibe()
    {
        var resultado = CalculadoraComprobante.Calcular([Gravado(1, 110.50m)], new ParametrosCalculo(PorcentajeIgv: 10.5m));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.Items[0].ValorVenta, Is.EqualTo(100.00m));
            Assert.That(resultado.Items[0].Igv, Is.EqualTo(10.50m));
            Assert.That(resultado.Totales.Total, Is.EqualTo(110.50m));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Acepta_cantidades_con_decimales()
    {
        var resultado = CalculadoraComprobante.Calcular([Gravado(0.375m, 23.90m)], Igv18);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.Items[0].Total, Is.EqualTo(8.96m));
            Assert.That(resultado.Items[0].ValorVenta + resultado.Items[0].Igv, Is.EqualTo(8.96m));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [Test]
    public void Rechaza_datos_invalidos_con_un_mensaje_claro()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(() => CalculadoraComprobante.Calcular([], Igv18),
                Throws.ArgumentException.With.Message.Contains("al menos un ítem"));
            Assert.That(() => CalculadoraComprobante.Calcular([Gravado(0, 10m)], Igv18),
                Throws.ArgumentException.With.Message.Contains("Ítem 1: la cantidad"));
            Assert.That(() => CalculadoraComprobante.Calcular([Gravado(1, 10m), Gravado(1, 0m)], Igv18),
                Throws.ArgumentException.With.Message.Contains("Ítem 2: el precio"));
            Assert.That(() => CalculadoraComprobante.Calcular([Gravado(1, 10m, descuento: 100m)], Igv18),
                Throws.ArgumentException.With.Message.Contains("descuento"));
            Assert.That(() => CalculadoraComprobante.Calcular([new ItemVenta(1, 10m, "99")], Igv18),
                Throws.ArgumentException.With.Message.Contains("no está soportado"));
            Assert.That(() => CalculadoraComprobante.Calcular([new ItemVenta(1, 10m, TipoAfectacionIgv.GravadoIvap)], Igv18),
                Throws.ArgumentException.With.Message.Contains("no está soportado"));
            Assert.That(() => CalculadoraComprobante.Calcular([new ItemVenta(1, 10m, "15", DescuentoPorcentaje: 5m)], Igv18),
                Throws.ArgumentException.With.Message.Contains("gratuita"));
        }
    }
}