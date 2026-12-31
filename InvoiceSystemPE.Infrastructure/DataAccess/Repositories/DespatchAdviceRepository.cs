using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>
/// Acceso a guías de remisión; el contexto restringe automáticamente la empresa activa.
/// </summary>
public sealed class DespatchAdviceRepository(AppDbContext db) : IDespatchAdviceRepository
{
    /// <summary>Lista GRE de la empresa activa.</summary>
    public async Task<(List<DespatchAdvice> Items, int Total)> SearchAsync(DespatchAdviceType? type, DespatchAdviceStatus? status, DateOnly? from, DateOnly? until, string search, int page, int size, CancellationToken cancellationToken = default)
    {
        var query = db.DespatchAdvices.AsNoTracking();
        if (type is not null)
        {
            query = query.Where(x => x.Type == type);
        }

        if (status is not null)
        {
            query = query.Where(x => x.Status == status);
        }

        if (from is not null)
        {
            query = query.Where(x => x.TransferStartDate >= from.Value.ToDateTime(TimeOnly.MinValue));
        }

        if (until is not null)
        {
            query = query.Where(x => x.TransferStartDate < until.Value.AddDays(1).ToDateTime(TimeOnly.MinValue));
        }
        if (!string.IsNullOrWhiteSpace(search))
        {
            var text = search.Trim().ToUpperInvariant();
            query = query.Where(x => x.Series.Contains(text) || x.RecipientDocumentNumber.Contains(text) || x.RecipientName.Contains(text, StringComparison.CurrentCultureIgnoreCase));
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(x => x.TransferStartDate).ThenByDescending(x => x.Id).Skip((page - 1) * size).Take(size).ToListAsync(cancellationToken);
        return (items, total);
    }

    /// <summary>
    /// Detalle con ítems, cuotas y estado en SUNAT.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<DespatchAdvice> GetAsync(Guid publicId, CancellationToken cancellationToken = default)
    {
        return db.DespatchAdvices.Include(x => x.Items).Include(x => x.Documents).AsSplitQuery().FirstOrDefaultAsync(x => x.PublicId == publicId, cancellationToken);
    }

    /// <summary>Guía de la empresa activa registrada con esa clave de idempotencia, o null.</summary>
    public Task<DespatchAdvice> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken = default)
    {
        return db.DespatchAdvices.Include(x => x.Items).Include(x => x.Documents).AsSplitQuery().FirstOrDefaultAsync(x => x.IdempotencyKey == idempotencyKey, cancellationToken);
    }

    /// <summary>El comprobante con sus ítems, cuotas, empresa y credencial (con seguimiento de cambios), o <c>null</c>.</summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<DespatchAdvice> GetForSendAsync(Guid publicId, CancellationToken cancellationToken = default)
    {
        return db.DespatchAdvices.Include(x => x.Company).ThenInclude(x => x.Credential).Include(x => x.Items).Include(x => x.Documents).AsSplitQuery().FirstOrDefaultAsync(x => x.PublicId == publicId, cancellationToken);
    }

    /// <summary>
    /// Comprobantes (su <c>PublicId</c>) que el Worker debe enviar: pendientes, con error temporal cuyo próximo intento
    /// ya llegó, o cuyo envío quedó interrumpido. Del más antiguo al más reciente.
    /// </summary>
    /// <param name="nowUtc">Valor de entrada 'nowUtc'.</param>
    /// <param name="max">Valor de entrada 'max'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<List<Guid>> ListBySendAsync(DateTime nowUtc, int max, CancellationToken cancellationToken = default)
    {
        return db.DespatchAdvices.IgnoreQueryFilters().Where(x => x.Status == DespatchAdviceStatus.SubmissionPending || ((x.Status == DespatchAdviceStatus.SubmissionError || x.Status == DespatchAdviceStatus.Sent) && x.NextAttemptAt != null && x.NextAttemptAt <= nowUtc))
            .OrderBy(x => x.Id).Select(x => x.PublicId).Take(max).ToListAsync(cancellationToken);
    }

    /// <summary>Agrega una nueva guía.</summary>
    public void Add(DespatchAdvice despatchAdvice)
    {
        db.DespatchAdvices.Add(despatchAdvice);
    }

    /// <summary>
    /// Guarda los cambios. Devuelve <c>false</c> si otro proceso modificó el comprobante al mismo tiempo (por ejemplo,
    /// la API y el Worker intentando enviarlo a la vez); en ese caso no se guardó nada.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<bool> SaveChangesAsync(CancellationToken cancellationToken = default)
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