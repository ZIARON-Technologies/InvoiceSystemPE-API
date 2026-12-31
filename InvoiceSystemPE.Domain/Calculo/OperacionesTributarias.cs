using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Calculo;

/// <summary>
/// Importes de las operaciones tributarias de una factura: anticipos descontados, detracción, percepción y retención
/// del IGV, según la hoja "Factura2_0" de las reglas de validación de SUNAT. Se aplican después de calcular los totales
/// de los ítems (<see cref="ComprobanteCalculado"/>).
/// </summary>
public static class OperacionesTributarias
{
    /// <summary>
    /// Tasa de la retención del IGV (3 %).
    /// </summary>
    public const decimal TasaRetencion = 3m;

    /// <summary>
    /// La retención solo aplica a operaciones de más de S/ 700.
    /// </summary>
    public const decimal MinimoRetencionSoles = 700m;

    /// <summary>
    /// Tasa de la percepción según el régimen (catálogo 53).
    /// </summary>
    /// <param name="codigo">51, 52 o 53.</param>
    /// <returns>Porcentaje, o null si el régimen no existe.</returns>
    public static decimal? TasaPercepcion(string codigo)
    {
        return codigo switch
        {
            CargoDescuento.PercepcionVentaInterna => 2m,
            CargoDescuento.PercepcionCombustible => 1m,
            CargoDescuento.PercepcionTasaEspecial => 0.5m,
            _ => null
        };
    }

    /// <summary>
    /// Convierte un importe a soles con el tipo de cambio (los importes en soles se devuelven tal cual).
    /// </summary>
    /// <param name="importe">Importe en la moneda del comprobante.</param>
    /// <param name="moneda">Moneda del comprobante.</param>
    /// <param name="tipoCambio">Tipo de cambio (soles por unidad de moneda).</param>
    /// <returns>Importe en soles, o null si falta el tipo de cambio.</returns>
    public static decimal? EnSoles(decimal importe, string moneda, decimal? tipoCambio)
    {
        if (moneda == Moneda.Soles)
        {
            return importe;
        }

        if (tipoCambio is > 0)
        {
            return Redondear(importe * tipoCambio.Value);
        }

        return null;
    }

    /// <summary>
    /// Fija el total precio de venta y descuenta los anticipos: el IGV se calcula sobre la base gravada menos los
    /// anticipos gravados (SUNAT ERR-3277/3291) y el importe a pagar es el precio de venta menos el total de anticipos
    /// (ERR-3280).
    /// </summary>
    /// <param name="comprobante">Comprobante con los totales de sus ítems y, si corresponde, sus anticipos.</param>
    public static void AplicarAnticipos(Comprobante comprobante)
    {
        ArgumentNullException.ThrowIfNull(comprobante);
        var valorVenta = comprobante.TotalGravado + comprobante.TotalExonerado + comprobante.TotalInafecto + comprobante.TotalExportacion;
        comprobante.TotalPrecioVenta = valorVenta + comprobante.TotalImpuestos;

        if (comprobante.Anticipos.Count == 0)
        {
            comprobante.TotalAnticipos = 0m;
            comprobante.AnticiposGravado = 0m;
            comprobante.AnticiposExonerado = 0m;
            comprobante.AnticiposInafecto = 0m;
            return;
        }

        comprobante.AnticiposGravado = comprobante.Anticipos.Sum(a => a.Gravado);
        comprobante.AnticiposExonerado = comprobante.Anticipos.Sum(a => a.Exonerado);
        comprobante.AnticiposInafecto = comprobante.Anticipos.Sum(a => a.Inafecto);
        comprobante.TotalAnticipos = comprobante.Anticipos.Sum(a => a.Total);

        var baseGravada = Math.Max(0m, comprobante.TotalGravado - comprobante.AnticiposGravado);
        comprobante.TotalIgv = Redondear(baseGravada * comprobante.PorcentajeIgv / 100m);
        comprobante.TotalImpuestos = comprobante.TotalIgv + comprobante.TotalIcbper;
        comprobante.Total = comprobante.TotalPrecioVenta - comprobante.TotalAnticipos;
        comprobante.MontoEnLetras = MontoEnLetras.Convertir(Math.Max(0m, comprobante.Total), comprobante.Moneda);
    }

    /// <summary>
    /// Calcula la detracción: porcentaje del importe total en soles, redondeado sin decimales (así se deposita en el
    /// Banco de la Nación).
    /// </summary>
    /// <param name="comprobante">Factura con su importe total.</param>
    /// <param name="codigo">Catálogo 54.</param>
    /// <param name="porcentaje">Porcentaje de detracción.</param>
    /// <param name="cuenta">Cuenta de detracciones del emisor.</param>
    /// <param name="medioPago">Catálogo 59.</param>
    public static void AplicarDetraccion(Comprobante comprobante, string codigo, decimal porcentaje, string cuenta, string medioPago)
    {
        ArgumentNullException.ThrowIfNull(comprobante);
        comprobante.DetraccionCodigo = codigo;
        comprobante.DetraccionPorcentaje = porcentaje;
        comprobante.DetraccionCuenta = cuenta;
        comprobante.DetraccionMedioPago = medioPago;
        var enSoles = EnSoles(comprobante.Total, comprobante.Moneda, comprobante.TipoCambio);
        comprobante.DetraccionMonto = enSoles is null ? null : Math.Round(enSoles.Value * porcentaje / 100m, 0, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Calcula la percepción sobre el importe total en soles.
    /// </summary>
    /// <param name="comprobante">Factura con su importe total.</param>
    /// <param name="codigo">Régimen: 51, 52 o 53.</param>
    public static void AplicarPercepcion(Comprobante comprobante, string codigo)
    {
        ArgumentNullException.ThrowIfNull(comprobante);
        comprobante.PercepcionCodigo = codigo;
        var tasa = TasaPercepcion(codigo);
        var baseSoles = EnSoles(comprobante.Total, comprobante.Moneda, comprobante.TipoCambio);
        comprobante.PercepcionPorcentaje = tasa;
        if (tasa is null || baseSoles is null)
        {
            comprobante.PercepcionBase = null;
            comprobante.PercepcionMonto = null;
            comprobante.PercepcionTotal = null;
            return;
        }

        comprobante.PercepcionBase = baseSoles;
        comprobante.PercepcionMonto = Redondear(baseSoles.Value * tasa.Value / 100m);
        comprobante.PercepcionTotal = baseSoles + comprobante.PercepcionMonto;
    }

    /// <summary>
    /// Calcula la retención del IGV (3 % del importe total, en la moneda del comprobante).
    /// </summary>
    /// <param name="comprobante">Factura con su importe total.</param>
    public static void AplicarRetencion(Comprobante comprobante)
    {
        ArgumentNullException.ThrowIfNull(comprobante);
        comprobante.RetencionPorcentaje = TasaRetencion;
        comprobante.RetencionBase = comprobante.Total;
        comprobante.RetencionMonto = Redondear(comprobante.Total * TasaRetencion / 100m);
    }

    /// <summary>
    /// Monto neto pendiente de pago de una factura al crédito: el importe total menos la detracción y la retención
    /// (en la moneda del comprobante).
    /// </summary>
    /// <param name="comprobante">Factura.</param>
    /// <returns>Monto neto pendiente.</returns>
    public static decimal NetoPendiente(Comprobante comprobante)
    {
        ArgumentNullException.ThrowIfNull(comprobante);
        var detraccion = comprobante.DetraccionMonto ?? 0m;
        if (detraccion > 0 && comprobante.Moneda != Moneda.Soles)
        {
            detraccion = comprobante.TipoCambio is > 0 ? Redondear(detraccion / comprobante.TipoCambio.Value) : 0m;
        }

        return comprobante.Total - detraccion - (comprobante.RetencionMonto ?? 0m);
    }

    private static decimal Redondear(decimal importe)
    {
        return Math.Round(importe, 2, MidpointRounding.AwayFromZero);
    }
}