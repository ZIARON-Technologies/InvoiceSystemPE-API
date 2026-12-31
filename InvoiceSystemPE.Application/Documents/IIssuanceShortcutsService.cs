using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Documents;

/// <summary>
/// Atajos para emitir más rápido: repetir los ítems de la última venta a un cliente y proponer los ítems que la empresa
/// vende con más frecuencia. Solo leen ventas ya emitidas (facturas y boletas, sin anticipos, rechazados ni anulados);
/// el usuario revisa y ajusta los datos antes de emitir.
/// </summary>
public interface IIssuanceShortcutsService
{
    /// <summary>Ítems de la última venta al cliente; sin ventas previas responde con valor nulo.</summary>
    /// <param name="customerDocumentNumber">Documento del cliente (DNI, RUC u otro).</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Última venta al cliente.</returns>
    Task<ApiResponse<CustomerLastSale>> LastSaleAsync(string customerDocumentNumber, CancellationToken cancellationToken = default);

    /// <summary>Ítems más vendidos en los últimos 90 días en la moneda indicada, con su último precio.</summary>
    /// <param name="currency">Moneda de la venta (PEN por defecto).</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Ítems frecuentes, del más vendido al menos vendido.</returns>
    Task<ApiResponse<IReadOnlyList<FrequentItem>>> FrequentAsync(string currency, CancellationToken cancellationToken = default);
}