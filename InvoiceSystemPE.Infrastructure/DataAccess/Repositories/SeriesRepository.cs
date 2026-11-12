using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>Series de la empresa activa: el filtro por empresa de <see cref="AppDbContext"/> se aplica solo.</summary>
public sealed class SeriesRepository(AppDbContext db) : IRepositorioSeries
{
    /// <inheritdoc />
    public Task<List<Serie>> ListarAsync(string? tipoDocumento, CancellationToken cancellationToken = default)
    {
        var consulta = db.Series.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(tipoDocumento))
        {
            consulta = consulta.Where(s => s.TipoDocumento == tipoDocumento);
        }

        return consulta.OrderBy(s => s.TipoDocumento).ThenBy(s => s.Codigo).ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task<Serie?> ObtenerAsync(string tipoDocumento, string codigo, CancellationToken cancellationToken = default) =>
        db.Series.FirstOrDefaultAsync(s => s.TipoDocumento == tipoDocumento && s.Codigo == codigo, cancellationToken);

    /// <inheritdoc />
    public Task<bool> TieneComprobantesAsync(string tipoDocumento, string codigo, CancellationToken cancellationToken = default) =>
        db.Comprobantes.AnyAsync(c => c.TipoDocumento == tipoDocumento && c.Serie == codigo, cancellationToken);

    /// <inheritdoc />
    /// <remarks>
    /// En SQL Server es una sola instrucción <c>UPDATE … OUTPUT</c>: suma y lee a la vez, y deja la fila bloqueada
    /// hasta que se confirme la transacción. Con el proveedor en memoria de las pruebas (que no tiene SQL ni
    /// bloqueos) se suma sobre la entidad y se guarda con el resto de cambios.
    /// </remarks>
    public async Task<int> TomarSiguienteNumeroAsync(int serieId, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational())
        {
            var numeros = await db.Database
                .SqlQuery<int>($"UPDATE [Serie] SET [UltimoNumero] = [UltimoNumero] + 1 OUTPUT inserted.[UltimoNumero] AS [Value] WHERE [Id] = {serieId}")
                .ToListAsync(cancellationToken);
            return numeros.Count == 1 ? numeros[0] : throw new InvalidOperationException($"No existe la serie {serieId}.");
        }

        var serie = await db.Series.FirstAsync(s => s.Id == serieId, cancellationToken);
        serie.UltimoNumero++;
        return serie.UltimoNumero;
    }

    /// <inheritdoc />
    public void Agregar(Serie serie) => db.Series.Add(serie);

    /// <inheritdoc />
    public Task GuardarCambiosAsync(CancellationToken cancellationToken = default) => db.SaveChangesAsync(cancellationToken);
}