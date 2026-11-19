using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <inheritdoc />
public sealed class RegistroAuditoriaRepository(AppDbContext db, IClienteActual cliente) : IRegistroAuditoria
{
    /// <inheritdoc />
    public async Task RegistrarAsync(Auditoria auditoria, CancellationToken cancellationToken = default)
    {
        auditoria.Ip ??= cliente.Ip is { Length: > 45 } ip ? ip[..45] : cliente.Ip;
        db.Auditorias.Add(auditoria);
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Auditoria>> RecientesAsync(int usuarioId, string prefijo, int top, CancellationToken cancellationToken = default)
    {
        return await db.Auditorias.AsNoTracking()
            .Where(a => a.UsuarioId == usuarioId && a.Accion.StartsWith(prefijo))
            .OrderByDescending(a => a.Fecha)
            .ThenByDescending(a => a.Id)
            .Take(top)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task<bool> ExisteAsync(int empresaId, string accion, DateTime desde, CancellationToken cancellationToken = default)
    {
        return db.Auditorias.AnyAsync(a => a.EmpresaId == empresaId && a.Accion == accion && a.Fecha >= desde, cancellationToken);
    }
}