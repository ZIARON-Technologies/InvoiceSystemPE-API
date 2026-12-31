using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Productos de la empresa activa.
/// </summary>
public interface IProductRepository
{

    /// <summary>
    /// Busca la información que cumple los criterios indicados.
    /// </summary>
    /// <param name="text">Texto que se utilizará en la operación.</param>
    /// <param name="includeInactive">Valor de entrada 'includeInactive'.</param>
    /// <param name="page">Valor de entrada 'page'.</param>
    /// <param name="size">Valor de entrada 'size'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <param name="igvAffectationType">Tipo de afectación del IGV (catálogo 07).</param>
    /// <returns>El resultado de la operación.</returns>
    Task<(List<Product> Items, int Total)> SearchAsync(string text, bool includeInactive, int page, int size, string igvAffectationType = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Productos (activos o no) que coinciden por código o por descripción con los ítems que se emiten, para vincularlos.
    /// </summary>
    /// <param name="codes">Códigos escritos en los ítems.</param>
    /// <param name="descriptions">Descripciones de los ítems (se comparan sin distinguir mayúsculas).</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Los productos encontrados (con seguimiento de cambios).</returns>
    Task<List<Product>> SearchForItemsAsync(IReadOnlyCollection<string> codes, IReadOnlyCollection<string> descriptions, CancellationToken cancellationToken = default);

    /// <summary>Mayor número usado en los códigos automáticos ("PRD-00012" → 12) de la empresa activa.</summary>
    /// <param name="prefix">Prefijo de los códigos automáticos.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El mayor número, o 0.</returns>
    Task<int> AutomaticLastCodeAsync(string prefix, CancellationToken cancellationToken = default);

    /// <summary>Veces que se vendió cada producto (en comprobantes no rechazados) y la fecha de la última venta.</summary>
    /// <param name="ids">Productos.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Por producto: cantidad de comprobantes y última fecha de emisión.</returns>
    Task<Dictionary<int, (int Sales, DateTime? LastSale)>> SalesAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Product> GetAsync(Guid publicId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="code">Valor de entrada 'code'.</param>
    /// <param name="exceptId">Valor de entrada 'exceptId'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<bool> ExistsCodeAsync(string code, int? exceptId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="product">Valor de entrada 'product'.</param>
    void Add(Product product);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}