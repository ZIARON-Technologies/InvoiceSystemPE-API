using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>
/// Acceso a guías de remisión; el contexto restringe automáticamente la empresa activa.
/// </summary>
public sealed class GuiasRemisionRepository(AppDbContext db) : IRepositorioGuiasRemision
{
    /// <inheritdoc />
    public async Task<(List<GuiaRemision> Items, int Total)> BuscarAsync(TipoGuiaRemision? tipo, EstadoGuiaRemision? estado, DateOnly? desde, DateOnly? hasta, string buscar, int pagina, int tamano, CancellationToken cancellationToken = default)
    {
        var consulta = db.GuiasRemision.AsNoTracking();
        if (tipo is not null)
        {
            consulta = consulta.Where(x => x.Tipo == tipo);
        }

        if (estado is not null)
        {
            consulta = consulta.Where(x => x.Estado == estado);
        }

        if (desde is not null)
        {
            consulta = consulta.Where(x => x.FechaInicioTraslado >= desde.Value.ToDateTime(TimeOnly.MinValue));
        }

        if (hasta is not null)
        {
            consulta = consulta.Where(x => x.FechaInicioTraslado < hasta.Value.AddDays(1).ToDateTime(TimeOnly.MinValue));
        }
        if (!string.IsNullOrWhiteSpace(buscar))
        {
            var texto = buscar.Trim().ToUpperInvariant();
            consulta = consulta.Where(x => x.Serie.Contains(texto) || x.DestinatarioNumeroDocumento.Contains(texto) || x.DestinatarioNombre.Contains(texto, StringComparison.CurrentCultureIgnoreCase));
        }

        var total = await consulta.CountAsync(cancellationToken);
        var items = await consulta.OrderByDescending(x => x.FechaInicioTraslado).ThenByDescending(x => x.Id).Skip((pagina - 1) * tamano).Take(tamano).ToListAsync(cancellationToken);
        return (items, total);
    }

    /// <inheritdoc />
    public Task<GuiaRemision> ObtenerAsync(Guid idPublico, CancellationToken cancellationToken = default)
    {
        return db.GuiasRemision.Include(x => x.Items).Include(x => x.Documentos).AsSplitQuery().FirstOrDefaultAsync(x => x.IdPublico == idPublico, cancellationToken);
    }

    /// <inheritdoc />
    public Task<GuiaRemision> ObtenerPorClaveAsync(string claveIdempotencia, CancellationToken cancellationToken = default)
    {
        return db.GuiasRemision.Include(x => x.Items).Include(x => x.Documentos).AsSplitQuery().FirstOrDefaultAsync(x => x.ClaveIdempotencia == claveIdempotencia, cancellationToken);
    }

    /// <inheritdoc />
    public Task<GuiaRemision> ObtenerParaEnviarAsync(Guid idPublico, CancellationToken cancellationToken = default)
    {
        return db.GuiasRemision.Include(x => x.Empresa).ThenInclude(x => x.Credencial).Include(x => x.Items).Include(x => x.Documentos).AsSplitQuery().FirstOrDefaultAsync(x => x.IdPublico == idPublico, cancellationToken);
    }

    public Task<List<Guid>> ListarPorEnviarAsync(DateTime ahoraUtc, int maximo, CancellationToken cancellationToken = default)
    {
        return db.GuiasRemision.IgnoreQueryFilters().Where(x => x.Estado == EstadoGuiaRemision.PendienteEnvio || ((x.Estado == EstadoGuiaRemision.ErrorEnvio || x.Estado == EstadoGuiaRemision.Enviada) && x.ProximoIntento != null && x.ProximoIntento <= ahoraUtc))
            .OrderBy(x => x.Id).Select(x => x.IdPublico).Take(maximo).ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public void Agregar(GuiaRemision guia)
    {
        db.GuiasRemision.Add(guia);
    }

    /// <inheritdoc />
    public async Task<bool> GuardarCambiosAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);

            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }
}