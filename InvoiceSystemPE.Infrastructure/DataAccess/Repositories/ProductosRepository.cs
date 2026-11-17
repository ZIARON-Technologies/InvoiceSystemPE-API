using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>Productos de la empresa activa; el filtro global de empresa se aplica desde el contexto.</summary>
public sealed class ProductosRepository(AppDbContext db) : IRepositorioProductos
{
    public async Task<(List<Producto> Items, int Total)> BuscarAsync(string texto, bool incluirInactivos, int pagina, int tamano, CancellationToken cancellationToken = default)
    {
        var consulta = db.Productos.AsNoTracking();
        if (!incluirInactivos)
        {
            consulta = consulta.Where(p => p.Activo);
        }

        if (!string.IsNullOrWhiteSpace(texto))
        {
            var patron = $"%{texto.Trim().Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]")}%";
            var buscado = texto.Trim().ToUpperInvariant();
            consulta = db.Database.IsRelational()
                ? consulta.Where(p => EF.Functions.Like(p.Codigo, patron) || EF.Functions.Like(p.Descripcion, patron))
                : consulta.Where(p => p.Codigo.ToUpper().Contains(buscado) || p.Descripcion.ToUpper().Contains(buscado));
        }

        var total = await consulta.CountAsync(cancellationToken);
        var items = await consulta.OrderBy(p => p.Descripcion).ThenBy(p => p.Codigo)
            .Skip((pagina - 1) * tamano).Take(tamano).ToListAsync(cancellationToken);
        return (items, total);
    }

    public Task<Producto> ObtenerAsync(Guid idPublico, CancellationToken cancellationToken = default) =>
        db.Productos.FirstOrDefaultAsync(p => p.IdPublico == idPublico, cancellationToken);

    public Task<bool> ExisteCodigoAsync(string codigo, int? exceptoId, CancellationToken cancellationToken = default) =>
        db.Productos.AnyAsync(p => p.Codigo == codigo && p.Id != exceptoId, cancellationToken);

    public void Agregar(Producto producto) => db.Productos.Add(producto);

    public Task GuardarCambiosAsync(CancellationToken cancellationToken = default) => db.SaveChangesAsync(cancellationToken);
}