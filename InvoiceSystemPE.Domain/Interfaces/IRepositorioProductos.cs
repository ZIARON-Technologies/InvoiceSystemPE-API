using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Productos de la empresa activa.</summary>
public interface IRepositorioProductos
{
    Task<(List<Producto> Items, int Total)> BuscarAsync(string texto, bool incluirInactivos, int pagina, int tamano, CancellationToken cancellationToken = default);
    Task<Producto> ObtenerAsync(Guid idPublico, CancellationToken cancellationToken = default);
    Task<bool> ExisteCodigoAsync(string codigo, int? exceptoId, CancellationToken cancellationToken = default);
    void Agregar(Producto producto);
    Task GuardarCambiosAsync(CancellationToken cancellationToken = default);
}