using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Productos de la empresa activa.
/// </summary>
public interface IRepositorioProductos
{

    /// <summary>
    /// Busca la información que cumple los criterios indicados.
    /// </summary>
    /// <param name="texto">Texto que se utilizará en la operación.</param>
    /// <param name="incluirInactivos">Valor de entrada 'incluirInactivos'.</param>
    /// <param name="pagina">Valor de entrada 'pagina'.</param>
    /// <param name="tamano">Valor de entrada 'tamano'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<(List<Producto> Items, int Total)> BuscarAsync(string texto, bool incluirInactivos, int pagina, int tamano, CancellationToken cancellationToken = default, string tipoAfectacionIgv = null);

    /// <summary>
    /// Productos (activos o no) que coinciden por código o por descripción con los ítems que se emiten, para vincularlos.
    /// </summary>
    /// <param name="codigos">Códigos escritos en los ítems.</param>
    /// <param name="descripciones">Descripciones de los ítems (se comparan sin distinguir mayúsculas).</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Los productos encontrados (con seguimiento de cambios).</returns>
    Task<List<Producto>> BuscarParaItemsAsync(IReadOnlyCollection<string> codigos, IReadOnlyCollection<string> descripciones, CancellationToken cancellationToken = default);

    /// <summary>Mayor número usado en los códigos automáticos ("PRD-00012" → 12) de la empresa activa.</summary>
    /// <param name="prefijo">Prefijo de los códigos automáticos.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El mayor número, o 0.</returns>
    Task<int> UltimoCodigoAutomaticoAsync(string prefijo, CancellationToken cancellationToken = default);

    /// <summary>Veces que se vendió cada producto (en comprobantes no rechazados) y la fecha de la última venta.</summary>
    /// <param name="ids">Productos.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Por producto: cantidad de comprobantes y última fecha de emisión.</returns>
    Task<Dictionary<int, (int Ventas, DateTime? UltimaVenta)>> VentasAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Producto> ObtenerAsync(Guid idPublico, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="codigo">Valor de entrada 'codigo'.</param>
    /// <param name="exceptoId">Valor de entrada 'exceptoId'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<bool> ExisteCodigoAsync(string codigo, int? exceptoId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="producto">Valor de entrada 'producto'.</param>
    void Agregar(Producto producto);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task GuardarCambiosAsync(CancellationToken cancellationToken = default);
}