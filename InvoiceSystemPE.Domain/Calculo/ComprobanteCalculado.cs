using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Calculo;

/// <summary>
/// Una línea de la venta: lo que se cobra y cómo se describe en el comprobante.
/// </summary>
public sealed record LineaVenta(
    ItemVenta Venta,
    string Descripcion,
    string UnidadMedida = UnidadMedida.Unidad,
    string Codigo = null,
    string CodigoProductoSunat = null,
    int? ProductoId = null);

/// <summary>Lleva el resultado del cálculo a las entidades <see cref="Comprobante"/> y <see cref="ComprobanteItem"/>.</summary>
public static class ComprobanteCalculado
{
    /// <summary>
    /// Calcula las líneas y deja en el comprobante sus ítems, totales, tasa del IGV y monto en letras.
    /// Reemplaza los ítems que tuviera. La moneda del comprobante debe estar definida antes.
    /// </summary>
    /// <remarks>
    /// En una operación gratuita, <see cref="ComprobanteItem.PrecioUnitario"/> guarda el valor referencial
    /// unitario y <see cref="ComprobanteItem.ValorUnitario"/> queda en 0.
    /// </remarks>
    /// <param name="comprobante">Valor de entrada 'comprobante'.</param>
    /// <param name="lineas">Valor de entrada 'lineas'.</param>
    /// <param name="parametros">Valor de entrada 'parametros'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static ResultadoCalculo Aplicar(Comprobante comprobante, IReadOnlyList<LineaVenta> lineas, ParametrosCalculo parametros)
    {
        ArgumentNullException.ThrowIfNull(comprobante);
        ArgumentNullException.ThrowIfNull(lineas);

        var resultado = CalculadoraComprobante.Calcular(lineas.Select(l => l.Venta).ToList(), parametros);

        comprobante.Items.Clear();
        for (var i = 0; i < lineas.Count; i++)
        {
            var linea = lineas[i];
            var calculado = resultado.Items[i];
            var afectacion = linea.Venta.TipoAfectacionIgv;
            var esGratuita = TipoAfectacionIgv.EsGratuita(afectacion);

            comprobante.Items.Add(new ComprobanteItem
            {
                EmpresaId = comprobante.EmpresaId,
                Orden = i + 1,
                ProductoId = linea.ProductoId,
                Codigo = linea.Codigo,
                Descripcion = linea.Descripcion,
                UnidadMedida = linea.UnidadMedida,
                CodigoProductoSunat = linea.CodigoProductoSunat,
                Cantidad = linea.Venta.Cantidad,
                ValorUnitario = calculado.ValorUnitario,
                PrecioUnitario = esGratuita ? calculado.ValorReferencialUnitario : calculado.PrecioUnitario,
                TipoAfectacionIgv = afectacion,
                PorcentajeIgv = TipoAfectacionIgv.EsGravado(afectacion) ? parametros.PorcentajeIgv : 0m,
                Descuento = calculado.Descuento,
                ValorVenta = calculado.ValorVenta,
                Igv = calculado.Igv,
                Icbper = calculado.Icbper,
                Total = calculado.Total
            });
        }

        var totales = resultado.Totales;
        comprobante.TotalGravado = totales.TotalGravado;
        comprobante.TotalExonerado = totales.TotalExonerado;
        comprobante.TotalInafecto = totales.TotalInafecto;
        comprobante.TotalExportacion = totales.TotalExportacion;
        comprobante.TotalGratuito = totales.TotalGratuito;
        comprobante.DescuentoGlobal = totales.DescuentoGlobal;
        comprobante.TotalDescuentos = totales.TotalDescuentos;
        comprobante.TotalIgv = totales.TotalIgv;
        comprobante.TotalIcbper = totales.TotalIcbper;
        comprobante.TotalImpuestos = totales.TotalImpuestos;
        comprobante.PorcentajeIgv = parametros.PorcentajeIgv;
        comprobante.Total = totales.Total;
        comprobante.MontoEnLetras = MontoEnLetras.Convertir(totales.Total, comprobante.Moneda);

        return resultado;
    }
}