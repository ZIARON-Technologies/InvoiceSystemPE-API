using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>Clientes de la empresa activa: el filtro por empresa de <see cref="AppDbContext"/> se aplica solo.</summary>
public sealed class ClientesRepository(AppDbContext db) : IRepositorioClientes
{
    private const string SinTildes = "Latin1_General_CI_AI";

    public async Task<(List<Cliente> Items, int Total)> BuscarAsync(string? texto, bool incluirInactivos, int pagina, int tamano, CancellationToken cancellationToken = default)
    {
        var consulta = db.Clientes.AsNoTracking();
        if (!incluirInactivos)
        {
            consulta = consulta.Where(c => c.Activo);
        }

        if (!string.IsNullOrWhiteSpace(texto))
        {
            var patron = $"%{texto.Trim().Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]")}%";
            var buscado = texto.Trim().ToUpperInvariant();
            // La intercalación sin tildes es de SQL Server; la base en memoria de las pruebas compara en mayúsculas.
            consulta = db.Database.IsRelational()
                ? consulta.Where(c =>
                    EF.Functions.Like(c.NumeroDocumento, patron)
                    || EF.Functions.Like(EF.Functions.Collate(c.Nombre, SinTildes), patron))
                : consulta.Where(c => c.NumeroDocumento.Contains(buscado) || c.Nombre.ToUpper().Contains(buscado));
        }

        var total = await consulta.CountAsync(cancellationToken);
        var items = await consulta.OrderBy(c => c.Nombre).ThenBy(c => c.Id)
            .Skip((pagina - 1) * tamano).Take(tamano)
            .ToListAsync(cancellationToken);
        return (items, total);
    }

    public Task<Cliente?> ObtenerAsync(Guid idPublico, CancellationToken cancellationToken = default) =>
        db.Clientes.FirstOrDefaultAsync(c => c.IdPublico == idPublico, cancellationToken);

    public Task<bool> ExisteDocumentoAsync(string tipoDocumento, string numero, int? excepto, CancellationToken cancellationToken = default) =>
        db.Clientes.AnyAsync(c => c.TipoDocumentoIdentidad == tipoDocumento && c.NumeroDocumento == numero && c.Id != excepto, cancellationToken);

    public Task<Cliente?> ObtenerPorDocumentoAsync(string tipoDocumento, string numero, CancellationToken cancellationToken = default) =>
        db.Clientes.FirstOrDefaultAsync(c => c.TipoDocumentoIdentidad == tipoDocumento && c.NumeroDocumento == numero, cancellationToken);

    public void Agregar(Cliente cliente) => db.Clientes.Add(cliente);

    public Task GuardarCambiosAsync(CancellationToken cancellationToken = default) => db.SaveChangesAsync(cancellationToken);
}