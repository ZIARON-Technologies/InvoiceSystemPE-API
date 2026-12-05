using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>
/// Guarda la auditoría con el mismo contexto de la operación: si se llama dentro de una transacción de negocio, el
/// registro se confirma o se deshace junto con ella. Completa lo que falte desde la solicitud actual (IP, seguimiento,
/// usuario del token y fecha) sin confiar en datos enviados por el cliente.
/// </summary>
public sealed class RegistroAuditoriaRepository(AppDbContext db, IClienteActual cliente, TimeProvider reloj) : IRegistroAuditoria
{
    /// <inheritdoc />
    public async Task RegistrarAsync(Auditoria auditoria, CancellationToken cancellationToken = default)
    {
        auditoria.Ip ??= cliente.Ip is { Length: > 45 } ip ? ip[..45] : cliente.Ip;
        auditoria.Correlacion ??= cliente.Correlacion is { Length: > 64 } correlacion ? correlacion[..64] : cliente.Correlacion;
        auditoria.Resultado ??= ResultadosAuditoria.Exito;
        if (auditoria.Fecha == default)
        {
            auditoria.Fecha = reloj.GetUtcNow().UtcDateTime;
        }

        if (auditoria.UsuarioId is null && cliente.UsuarioIdPublico is { } usuarioIdPublico)
        {
            auditoria.UsuarioId = await db.Usuarios.AsNoTracking()
                .Where(u => u.IdPublico == usuarioIdPublico)
                .Select(u => (int?)u.Id)
                .FirstOrDefaultAsync(cancellationToken);
        }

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