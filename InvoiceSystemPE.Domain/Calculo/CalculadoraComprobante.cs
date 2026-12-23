using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Catalogs;

namespace InvoiceSystemPE.Domain.Calculo;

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
public static class CalculadoraComprobante
{

    /// <summary>
    /// Define el valor constante DecimalesUnitarios.
    /// </summary>
    private const int DecimalesUnitarios = 10;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="items">Valor de entrada 'items'.</param>
    /// <param name="parametros">Valor de entrada 'parametros'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static ResultadoCalculo Calcular(IReadOnlyList<ItemVenta> items, ParametrosCalculo parametros)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(parametros);

        if (items.Count == 0)
        {
            throw new ArgumentException(AppResponseMessages.TechnicalErrors.Message015, nameof(items));
        }

        ValidarPorcentaje(parametros.PorcentajeIgv, AppResponseMessages.ValidationFragments.TaxRate);
        ValidarPorcentaje(parametros.DescuentoGlobalPorcentaje, AppResponseMessages.ValidationFragments.GlobalDiscount);

        if (parametros.IcbperPorBolsa < 0)
        {
            throw new ArgumentException(AppResponseMessages.TechnicalErrors.Message016, nameof(parametros));
        }

        var tasa = parametros.PorcentajeIgv / 100m;
        var calculados = items.Select((item, indice) => CalcularItem(item, indice + 1, tasa, parametros.IcbperPorBolsa)).ToList();

        return new ResultadoCalculo(calculados, CalcularTotales(items, calculados, tasa, parametros.DescuentoGlobalPorcentaje));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="item">Valor de entrada 'item'.</param>
    /// <param name="numero">Valor de entrada 'numero'.</param>
    /// <param name="tasa">Valor de entrada 'tasa'.</param>
    /// <param name="icbperPorBolsa">Valor de entrada 'icbperPorBolsa'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static ItemCalculado CalcularItem(ItemVenta item, int numero, decimal tasa, decimal icbperPorBolsa)
    {
        if (item.Cantidad <= 0)
        {
            throw new ArgumentException(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.TechnicalTemplates.Message001, (object)(numero)));
        }

        if (item.PrecioUnitario <= 0)
        {
            throw new ArgumentException(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.TechnicalTemplates.Message002, (object)(numero)));
        }

        ValidarPorcentaje(item.DescuentoPorcentaje, string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.ValidationFragments.ItemDiscount, numero));

        var afectacion = item.TipoAfectacionIgv;
        var icbper = item.AfectoIcbper ? Redondear(item.Cantidad * icbperPorBolsa) : 0m;

        if (TipoAfectacionIgv.EsGratuita(afectacion))
        {
            if (item.DescuentoPorcentaje != 0)
            {
                throw new ArgumentException(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.TechnicalTemplates.Message003, (object)(numero)));
            }

            // No se cobra: el valor unitario va en 0 y el precio ingresado es el valor referencial.
            var valorReferencial = Redondear(item.Cantidad * item.PrecioUnitario);
            var igvInformado = TipoAfectacionIgv.EsGravado(afectacion) ? Redondear(valorReferencial * tasa) : 0m;

            return new ItemCalculado(0m, 0m, item.PrecioUnitario, 0m, 0m, valorReferencial, igvInformado, icbper, icbper);
        }

        if (!TipoAfectacionIgv.EsOnerosa(afectacion) || afectacion == TipoAfectacionIgv.GravadoIvap)
        {
            throw new ArgumentException(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.TechnicalTemplates.Message004, (object)(numero), (object)(afectacion)));
        }

        var factorDescuento = item.DescuentoPorcentaje / 100m;
        var tasaItem = afectacion == TipoAfectacionIgv.Gravado ? tasa : 0m;

        var valorUnitario = Math.Round(item.PrecioUnitario / (1m + tasaItem), DecimalesUnitarios, MidpointRounding.AwayFromZero);
        var cobrado = Redondear(item.Cantidad * item.PrecioUnitario * (1m - factorDescuento));
        var valorVenta = Redondear(cobrado / (1m + tasaItem));
        var igv = cobrado - valorVenta;

        var baseDescuento = factorDescuento == 0 ? 0m : Redondear(item.Cantidad * valorUnitario);
        var descuento = factorDescuento == 0 ? 0m : baseDescuento - valorVenta;
        var precioUnitario = factorDescuento == 0
            ? item.PrecioUnitario
            : Math.Round(cobrado / item.Cantidad, DecimalesUnitarios, MidpointRounding.AwayFromZero);

        return new ItemCalculado(valorUnitario, precioUnitario, 0m, baseDescuento, descuento, valorVenta, igv, icbper, cobrado + icbper);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="items">Valor de entrada 'items'.</param>
    /// <param name="calculados">Valor de entrada 'calculados'.</param>
    /// <param name="tasa">Valor de entrada 'tasa'.</param>
    /// <param name="descuentoGlobalPorcentaje">Valor de entrada 'descuentoGlobalPorcentaje'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static TotalesCalculados CalcularTotales(IReadOnlyList<ItemVenta> items, IReadOnlyList<ItemCalculado> calculados, decimal tasa, decimal descuentoGlobalPorcentaje)
    {
        /// <summary>
        /// Suma el valor indicado para los ítems cuya afectación cumple el filtro.
        /// </summary>
        /// <param name="filtro">Regla que determina los ítems a incluir.</param>
        /// <param name="valor">Selector del importe que se sumará.</param>
        /// <returns>La suma de los importes seleccionados.</returns>
        decimal Sumar(Func<string, bool> filtro, Func<ItemCalculado, decimal> valor)
        {
            return items.Zip(calculados).Where(par => filtro(par.First.TipoAfectacionIgv)).Sum(par => valor(par.Second));
        }
        /// <summary>
        /// Comprueba que una afectación coincide con el código esperado.
        /// </summary>
        /// <param name="afectacion">Código de afectación del ítem.</param>
        /// <param name="esperada">Código de afectación que se espera encontrar.</param>
        /// <returns><see langword="true"/> cuando ambos códigos coinciden.</returns>
        static bool Cobrada(string afectacion, string esperada)
        {
            return afectacion == esperada;
        }
        var gravadoBruto = Sumar(a => Cobrada(a, TipoAfectacionIgv.Gravado), i => i.ValorVenta);
        var exoneradoBruto = Sumar(a => Cobrada(a, TipoAfectacionIgv.Exonerado), i => i.ValorVenta);
        var inafectoBruto = Sumar(a => Cobrada(a, TipoAfectacionIgv.Inafecto), i => i.ValorVenta);
        var exportacionBruto = Sumar(a => Cobrada(a, TipoAfectacionIgv.Exportacion), i => i.ValorVenta);
        var igvItems = Sumar(a => Cobrada(a, TipoAfectacionIgv.Gravado), i => i.Igv);

        var factor = 1m - (descuentoGlobalPorcentaje / 100m);
        var gravado = Redondear(gravadoBruto * factor);
        var exonerado = Redondear(exoneradoBruto * factor);
        var inafecto = Redondear(inafectoBruto * factor);
        var exportacion = Redondear(exportacionBruto * factor);

        var baseDescuentoGlobal = descuentoGlobalPorcentaje == 0 ? 0m : gravadoBruto + exoneradoBruto + inafectoBruto + exportacionBruto;
        var valorVenta = gravado + exonerado + inafecto + exportacion;
        var descuentoGlobal = descuentoGlobalPorcentaje == 0 ? 0m : baseDescuentoGlobal - valorVenta;

        // Sin descuento global, el IGV es la suma de los ítems (cuadra con lo cobrado por línea).
        // Con descuento global hay que recalcularlo sobre la base ya descontada.
        var igv = descuentoGlobalPorcentaje == 0 ? igvItems : Redondear(gravado * tasa);

        var icbper = calculados.Sum(i => i.Icbper);
        var impuestos = igv + icbper;

        return new TotalesCalculados(
            TotalGravado: gravado,
            TotalExonerado: exonerado,
            TotalInafecto: inafecto,
            TotalExportacion: exportacion,
            TotalGratuito: Sumar(TipoAfectacionIgv.EsGratuita, i => i.ValorVenta),
            IgvGratuito: Sumar(TipoAfectacionIgv.EsGratuita, i => i.Igv),
            BaseDescuentoGlobal: baseDescuentoGlobal,
            DescuentoGlobal: descuentoGlobal,
            TotalDescuentos: calculados.Sum(i => i.Descuento) + descuentoGlobal,
            TotalIgv: igv,
            TotalIcbper: icbper,
            TotalImpuestos: impuestos,
            TotalValorVenta: valorVenta,
            TotalPrecioVenta: valorVenta + impuestos,
            Total: valorVenta + impuestos);
    }

    /// <summary>
    /// Valida la información recibida.
    /// </summary>
    /// <param name="porcentaje">Valor de entrada 'porcentaje'.</param>
    /// <param name="nombre">Valor de entrada 'nombre'.</param>
    private static void ValidarPorcentaje(decimal porcentaje, string nombre)
    {
        if (porcentaje is < 0m or >= 100m)
        {
            throw new ArgumentException(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.TechnicalTemplates.Message005, (object)(nombre)));
        }
    }

    /// <summary>
    /// Redondeo comercial a 2 decimales (la mitad hacia arriba).
    /// </summary>
    /// <param name="importe">Valor de entrada 'importe'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static decimal Redondear(decimal importe)
    {
        return Math.Round(importe, 2, MidpointRounding.AwayFromZero);
    }
}