using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>
/// Productos de la empresa activa; el filtro global de empresa se aplica desde el contexto.
/// </summary>
public sealed class ProductRepository(AppDbContext db) : IProductRepository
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
    public async Task<(List<Product> Items, int Total)> SearchAsync(string text, bool includeInactive, int page, int size, string igvAffectationType = null, CancellationToken cancellationToken = default)
    {
        var query = db.Products.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(igvAffectationType))
        {
            // "1x" gravado, "2x" exonerado, "3x" inafecto: se filtra por la familia del código.
            var family = igvAffectationType.Trim()[..1];
            query = query.Where(p => p.IgvAffectationType.StartsWith(family));
        }

        if (!includeInactive)
        {
            query = query.Where(p => p.Active);
        }

        if (!string.IsNullOrWhiteSpace(text))
        {
            var pattern = $"%{text.Trim().Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]")}%";
            var searched = text.Trim().ToUpperInvariant();
            query = db.Database.IsRelational()
                ? query.Where(p => EF.Functions.Like(p.Code, pattern) || EF.Functions.Like(p.Description, pattern))
                : query.Where(p => p.Code.Contains(searched, StringComparison.CurrentCultureIgnoreCase) || p.Description.Contains(searched, StringComparison.CurrentCultureIgnoreCase));
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderBy(p => p.Description).ThenBy(p => p.Code)
            .Skip((page - 1) * size).Take(size).ToListAsync(cancellationToken);

        return (items, total);
    }

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<Product> GetAsync(Guid publicId, CancellationToken cancellationToken = default)
    {
        return db.Products.FirstOrDefaultAsync(p => p.PublicId == publicId, cancellationToken);
    }

    /// <summary>
    /// Productos (activos o no) que coinciden por código o por descripción con los ítems que se emiten, para vincularlos.
    /// </summary>
    /// <param name="codes">Códigos escritos en los ítems.</param>
    /// <param name="descriptions">Descripciones de los ítems (se comparan sin distinguir mayúsculas).</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<List<Product>> SearchForItemsAsync(IReadOnlyCollection<string> codes, IReadOnlyCollection<string> descriptions, CancellationToken cancellationToken = default)
    {
        // SQL Server compara sin distinguir mayúsculas; en memoria (pruebas) se normaliza igual que al guardar.
        return db.Products.Where(p => codes.Contains(p.Code) || descriptions.Contains(p.Description)).ToListAsync(cancellationToken);
    }

    /// <summary>Mayor número usado en los códigos automáticos ("PRD-00012" → 12) de la empresa activa.</summary>
    /// <param name="prefix">Prefijo de los códigos automáticos.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El mayor número, o 0.</returns>
    public async Task<int> AutomaticLastCodeAsync(string prefix, CancellationToken cancellationToken = default)
    {
        var codes = await db.Products.AsNoTracking().Where(p => p.Code.StartsWith(prefix)).Select(p => p.Code).ToListAsync(cancellationToken);
        return codes.Select(c => int.TryParse(c[prefix.Length..], out var number) ? number : 0).DefaultIfEmpty(0).Max();
    }

    /// <summary>Veces que se vendió cada producto (en comprobantes no rechazados) y la fecha de la última venta.</summary>
    /// <param name="ids">Productos.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Por producto: cantidad de comprobantes y última fecha de emisión.</returns>
    public async Task<Dictionary<int, (int Sales, DateTime? LastSale)>> SalesAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken = default)
    {
        if (ids.Count == 0)
        {
            return [];
        }

        var rows = await db.Set<DocumentLine>().AsNoTracking()
            .Where(i => i.ProductId != null && ids.Contains(i.ProductId.Value)
                && i.Document.Status != Common.Enums.DocumentStatus.Rejected && i.Document.Status != Common.Enums.DocumentStatus.Voided)
            .GroupBy(i => i.ProductId.Value)
            .Select(g => new { Id = g.Key, Sales = g.Select(i => i.DocumentId).Distinct().Count(), Last = g.Max(i => (DateTime?)i.Document.IssueDate) })
            .ToListAsync(cancellationToken);

        return rows.ToDictionary(f => f.Id, f => (f.Sales, f.Last));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="code">Valor de entrada 'code'.</param>
    /// <param name="exceptId">Valor de entrada 'exceptId'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<bool> ExistsCodeAsync(string code, int? exceptId, CancellationToken cancellationToken = default)
    {
        return db.Products.AnyAsync(p => p.Code == code && p.Id != exceptId, cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="product">Valor de entrada 'product'.</param>
    public void Add(Product product)
    {
        db.Products.Add(product);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return db.SaveChangesAsync(cancellationToken);
    }
}