using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Calculo;

/// <summary>
/// Importes de un ítem emitido para mostrarlos al cliente (PDF, ticket y detalle): el precio antes del descuento y el
/// descuento con IGV, que es lo que el cliente dejó de pagar. Se obtienen de lo guardado, sin recalcular la venta.
/// </summary>
public static class ImportesItem
{
    /// <summary>Precio unitario con IGV antes del descuento.</summary>
    /// <param name="item">Ítem emitido.</param>
    /// <returns>El precio de lista; en operaciones gratuitas, el valor referencial guardado.</returns>
    public static decimal PrecioLista(ComprobanteItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (item.Descuento == 0 || TipoAfectacionIgv.EsGratuita(item.TipoAfectacionIgv))
        {
            return item.PrecioUnitario;
        }

        var tasa = item.TipoAfectacionIgv == TipoAfectacionIgv.Gravado ? item.PorcentajeIgv / 100m : 0m;
        return Math.Round(item.ValorUnitario * (1m + tasa), 4, MidpointRounding.AwayFromZero);
    }

    /// <summary>Descuento del ítem con IGV: lo que el cliente dejó de pagar por la línea.</summary>
    /// <param name="item">Ítem emitido.</param>
    /// <returns>El descuento, o 0 si no tiene.</returns>
    public static decimal DescuentoConIgv(ComprobanteItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (item.Descuento == 0)
        {
            return 0m;
        }

        var bruto = Math.Round(item.Cantidad * PrecioLista(item), 2, MidpointRounding.AwayFromZero);
        return Math.Max(0m, bruto - (item.Total - item.Icbper));
    }
}