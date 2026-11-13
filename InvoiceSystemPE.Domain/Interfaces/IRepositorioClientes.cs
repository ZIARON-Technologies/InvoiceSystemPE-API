using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Clientes de la empresa activa (el filtro por empresa lo aplica el contexto de datos).</summary>
public interface IRepositorioClientes
{
    /// <summary>Por documento o nombre (sin distinguir tildes ni mayúsculas), ordenados por nombre.</summary>
    Task<(List<Cliente> Items, int Total)> BuscarAsync(string? texto, bool incluirInactivos, int pagina, int tamano, CancellationToken cancellationToken = default);

    Task<Cliente?> ObtenerAsync(Guid idPublico, CancellationToken cancellationToken = default);

    Task<bool> ExisteDocumentoAsync(string tipoDocumento, string numero, int? excepto, CancellationToken cancellationToken = default);

    /// <summary>El cliente de la empresa activa con ese documento (con seguimiento de cambios), o <c>null</c>.</summary>
    Task<Cliente?> ObtenerPorDocumentoAsync(string tipoDocumento, string numero, CancellationToken cancellationToken = default);

    void Agregar(Cliente cliente);

    Task GuardarCambiosAsync(CancellationToken cancellationToken = default);
}