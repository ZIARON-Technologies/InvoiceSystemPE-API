using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Calculation;

/// <summary>
/// Importes de un ítem emitido para mostrarlos al cliente (PDF, ticket y detalle): el precio antes del descuento y el
/// descuento con IGV, que es lo que el cliente dejó de pagar. Se obtienen de lo guardado, sin recalcular la venta.
/// </summary>
public static class ItemAmounts
{
    /// <summary>Precio unitario con IGV antes del descuento.</summary>
    /// <param name="item">Ítem emitido.</param>
    /// <returns>El precio de lista; en operaciones gratuitas, el valor referencial guardado.</returns>
    public static decimal ListPrice(DocumentLine item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (item.Discount == 0 || IgvAffectationType.IsFree(item.IgvAffectationType))
        {
            return item.UnitPrice;
        }

        var rate = item.IgvAffectationType == IgvAffectationType.Taxable ? item.IgvPercentage / 100m : 0m;
        return Math.Round(item.UnitValue * (1m + rate), 4, MidpointRounding.AwayFromZero);
    }

    /// <summary>Descuento del ítem con IGV: lo que el cliente dejó de pagar por la línea.</summary>
    /// <param name="item">Ítem emitido.</param>
    /// <returns>El descuento, o 0 si no tiene.</returns>
    public static decimal DiscountWithIgv(DocumentLine item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (item.Discount == 0)
        {
            return 0m;
        }

        var gross = Math.Round(item.Quantity * ListPrice(item), 2, MidpointRounding.AwayFromZero);
        return Math.Max(0m, gross - (item.Total - item.Icbper));
    }
}