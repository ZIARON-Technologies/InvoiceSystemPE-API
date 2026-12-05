using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>Clientes de la empresa activa: el filtro por empresa de <see cref="AppDbContext"/> se aplica solo.</summary>
public sealed class ClientesRepository(AppDbContext db) : IRepositorioClientes
{

    /// <summary>
    /// Define el valor constante SinTildes.
    /// </summary>
    private const string SinTildes = "Latin1_General_CI_AI";

    /// <summary>
    /// Busca la información que cumple los criterios indicados.
    /// </summary>
    /// <param name="texto">Texto que se utilizará en la operación.</param>
    /// <param name="incluirInactivos">Valor de entrada 'incluirInactivos'.</param>
    /// <param name="pagina">Valor de entrada 'pagina'.</param>
    /// <param name="tamano">Valor de entrada 'tamano'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<(List<Cliente> Items, int Total)> BuscarAsync(string texto, bool incluirInactivos, int pagina, int tamano, CancellationToken cancellationToken = default)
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
                : consulta.Where(c => c.NumeroDocumento.Contains(buscado) || c.Nombre.Contains(buscado, StringComparison.CurrentCultureIgnoreCase));
        }

        var total = await consulta.CountAsync(cancellationToken);
        var items = await consulta.OrderBy(c => c.Nombre).ThenBy(c => c.Id)
            .Skip((pagina - 1) * tamano).Take(tamano)
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<Cliente> ObtenerAsync(Guid idPublico, CancellationToken cancellationToken = default)
    {
        return db.Clientes.FirstOrDefaultAsync(c => c.IdPublico == idPublico, cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="tipoDocumento">Valor de entrada 'tipoDocumento'.</param>
    /// <param name="numero">Valor de entrada 'numero'.</param>
    /// <param name="excepto">Valor de entrada 'excepto'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<bool> ExisteDocumentoAsync(string tipoDocumento, string numero, int? excepto, CancellationToken cancellationToken = default)
    {
        return db.Clientes.AnyAsync(c => c.TipoDocumentoIdentidad == tipoDocumento && c.NumeroDocumento == numero && c.Id != excepto, cancellationToken);
    }

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="tipoDocumento">Valor de entrada 'tipoDocumento'.</param>
    /// <param name="numero">Valor de entrada 'numero'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<Cliente> ObtenerPorDocumentoAsync(string tipoDocumento, string numero, CancellationToken cancellationToken = default)
    {
        return db.Clientes.FirstOrDefaultAsync(c => c.TipoDocumentoIdentidad == tipoDocumento && c.NumeroDocumento == numero, cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cliente">Datos del cliente que realiza la solicitud.</param>
    public void Agregar(Cliente cliente)
    {
        db.Clientes.Add(cliente);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task GuardarCambiosAsync(CancellationToken cancellationToken = default)
    {
        return db.SaveChangesAsync(cancellationToken);
    }
}