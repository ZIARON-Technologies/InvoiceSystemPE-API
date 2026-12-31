using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Domain.Calculo;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Sunat;

namespace InvoiceSystemPE.Application.Comprobantes;

/// <summary>
/// Atajos para emitir más rápido: repetir los ítems de la última venta a un cliente y proponer los ítems que la empresa
/// vende con más frecuencia. Solo leen ventas ya emitidas (facturas y boletas, sin anticipos, rechazados ni anulados);
/// el usuario revisa y ajusta los datos antes de emitir.
/// </summary>
public interface IAtajosEmisionService
{
    /// <summary>Ítems de la última venta al cliente; sin ventas previas responde con valor nulo.</summary>
    /// <param name="clienteNumeroDocumento">Documento del cliente (DNI, RUC u otro).</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Última venta al cliente.</returns>
    Task<ApiResponse<UltimaVentaCliente>> UltimaVentaAsync(string clienteNumeroDocumento, CancellationToken cancellationToken = default);

    /// <summary>Ítems más vendidos en los últimos 90 días en la moneda indicada, con su último precio.</summary>
    /// <param name="moneda">Moneda de la venta (PEN por defecto).</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Ítems frecuentes, del más vendido al menos vendido.</returns>
    Task<ApiResponse<IReadOnlyList<ItemFrecuente>>> FrecuentesAsync(string moneda, CancellationToken cancellationToken = default);
}

/// <inheritdoc />
public sealed class AtajosEmisionService(IRepositorioComprobantes comprobantes, TimeProvider reloj) : IAtajosEmisionService
{
    /// <summary>Días hacia atrás que se miran para los ítems frecuentes.</summary>
    public const int DiasFrecuentes = 90;

    /// <summary>Ítems frecuentes que se devuelven como máximo.</summary>
    public const int MaximoFrecuentes = 8;

    /// <inheritdoc />
    public async Task<ApiResponse<UltimaVentaCliente>> UltimaVentaAsync(string clienteNumeroDocumento, CancellationToken cancellationToken = default)
    {
        var documento = TextHelper.Clean(clienteNumeroDocumento)?.ToUpperInvariant();
        if (documento is null || documento.Length > 15)
        {
            return ApiResponse<UltimaVentaCliente>.Ok(null, AppResponseMessages.DocumentOperations.LastSaleQueried, AppResponseCodes.Messages.DocumentOperations.LastSaleQueried);
        }

        var venta = await comprobantes.UltimaVentaClienteAsync(documento, cancellationToken);
        var resultado = venta is null
            ? null
            : new UltimaVentaCliente(ArchivosComprobante.SerieNumero(venta.Serie, venta.Numero), venta.FechaEmision, venta.Moneda,
                [.. venta.Items.OrderBy(i => i.Orden).Select(i => new ItemUltimaVenta(i.Descripcion, i.Cantidad, ImportesItem.PrecioLista(i), i.TipoAfectacionIgv))]);
        return ApiResponse<UltimaVentaCliente>.Ok(resultado, AppResponseMessages.DocumentOperations.LastSaleQueried, AppResponseCodes.Messages.DocumentOperations.LastSaleQueried);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<ItemFrecuente>>> FrecuentesAsync(string moneda, CancellationToken cancellationToken = default)
    {
        var codigoMoneda = TextHelper.Clean(moneda)?.ToUpperInvariant() ?? Moneda.Soles;
        var desde = HoraPeru.Ahora(reloj).AddDays(-DiasFrecuentes);
        var items = await comprobantes.ItemsFrecuentesAsync(codigoMoneda, desde, MaximoFrecuentes, cancellationToken);
        return ApiResponse<IReadOnlyList<ItemFrecuente>>.Ok(items, AppResponseMessages.DocumentOperations.FrequentItemsListed, AppResponseCodes.Messages.DocumentOperations.FrequentItemsListed);
    }
}

/// <summary>Última venta (factura o boleta) a un cliente, para repetir sus ítems.</summary>
/// <param name="SerieNumero">Serie y número del comprobante.</param>
/// <param name="FechaEmision">Fecha de emisión (hora de Perú).</param>
/// <param name="Moneda">Moneda de la venta.</param>
/// <param name="Items">Ítems en el orden en que se emitieron.</param>
public sealed record UltimaVentaCliente(string SerieNumero, DateTime FechaEmision, string Moneda, IReadOnlyList<ItemUltimaVenta> Items);

/// <summary>Ítem de la última venta.</summary>
/// <param name="Descripcion">Descripción emitida.</param>
/// <param name="Cantidad">Cantidad.</param>
/// <param name="PrecioUnitario">Precio unitario con impuestos, antes del descuento que haya tenido esa venta.</param>
/// <param name="TipoAfectacionIgv">Afectación del IGV (catálogo 07).</param>
public sealed record ItemUltimaVenta(string Descripcion, decimal Cantidad, decimal PrecioUnitario, string TipoAfectacionIgv);