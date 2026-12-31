using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Domain.Calculation;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Sunat;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Documents;

/// <summary>
/// Atajos para emitir más rápido: repetir los ítems de la última venta a un cliente y proponer los ítems que la empresa
/// vende con más frecuencia. Solo leen ventas ya emitidas (facturas y boletas, sin anticipos, rechazados ni anulados);
/// el usuario revisa y ajusta los datos antes de emitir.
/// </summary>
public sealed class IssuanceShortcutsService(IDocumentRepository documentRepository, TimeProvider clock) : IIssuanceShortcutsService
{
    /// <summary>Días hacia atrás que se miran para los ítems frecuentes.</summary>
    public const int FrequentDays = 90;

    /// <summary>Ítems frecuentes que se devuelven como máximo.</summary>
    public const int MaxFrequent = 8;

    /// <summary>Ítems de la última venta al cliente; sin ventas previas responde con valor nulo.</summary>
    /// <param name="customerDocumentNumber">Documento del cliente (DNI, RUC u otro).</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Última venta al cliente.</returns>
    public async Task<ApiResponse<CustomerLastSale>> LastSaleAsync(string customerDocumentNumber, CancellationToken cancellationToken = default)
    {
        var document = TextHelper.Clean(customerDocumentNumber)?.ToUpperInvariant();
        if (document is null || document.Length > 15)
        {
            return ApiResponse<CustomerLastSale>.Ok(null, AppResponseMessages.DocumentOperations.LastSaleQueried, AppResponseCodes.Messages.DocumentOperations.LastSaleQueried);
        }

        var sale = await documentRepository.CustomerLastSaleAsync(document, cancellationToken);
        var result = sale is null
            ? null
            : new CustomerLastSale(DocumentFiles.SeriesNumber(sale.Series, sale.Number), sale.IssueDate, sale.Currency,
                [.. sale.Items.OrderBy(i => i.Order).Select(i => new LastSaleItem(i.Description, i.Quantity, ItemAmounts.ListPrice(i), i.IgvAffectationType))]);
        return ApiResponse<CustomerLastSale>.Ok(result, AppResponseMessages.DocumentOperations.LastSaleQueried, AppResponseCodes.Messages.DocumentOperations.LastSaleQueried);
    }

    /// <summary>Ítems más vendidos en los últimos 90 días en la moneda indicada, con su último precio.</summary>
    /// <param name="currency">Moneda de la venta (PEN por defecto).</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Ítems frecuentes, del más vendido al menos vendido.</returns>
    public async Task<ApiResponse<IReadOnlyList<FrequentItem>>> FrequentAsync(string currency, CancellationToken cancellationToken = default)
    {
        var currencyCode = TextHelper.Clean(currency)?.ToUpperInvariant() ?? Currency.Soles;
        var from = PeruTime.Now(clock).AddDays(-FrequentDays);
        var items = await documentRepository.FrequentItemsAsync(currencyCode, from, MaxFrequent, cancellationToken);
        return ApiResponse<IReadOnlyList<FrequentItem>>.Ok(items, AppResponseMessages.DocumentOperations.FrequentItemsListed, AppResponseCodes.Messages.DocumentOperations.FrequentItemsListed);
    }
}