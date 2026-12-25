using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>Consulta las suscripciones por vencer y registra sus avisos en la auditoría.</summary>
public sealed class AvisosRenovacionRepository(AppDbContext db) : IRepositorioAvisosRenovacion
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<SuscripcionPorVencer>> PorVencerAsync(DateTime desde, DateTime hasta, CancellationToken cancellationToken = default)
    {
        var filas = await db.Suscripciones.AsNoTracking()
            .Where(s => s.Estado == EstadoSuscripcion.Activa && s.FechaFin != null && s.FechaFin >= desde && s.FechaFin < hasta
                && s.Cuenta.Activo && s.PeriodoContratado != null && !s.PeriodoContratado.BloqueadoPorPago
                && !db.Suscripciones.Any(x => x.CuentaId == s.CuentaId && x.Id != s.Id && x.FechaInicio >= s.FechaFin))
            .Select(s => new
            {
                s.CuentaId,
                Nombre = s.PeriodoContratado.NombrePlan,
                Vence = s.FechaFin.Value,
                Propietarios = db.CuentasUsuarios
                    .Where(c => c.CuentaId == s.CuentaId && c.EsPropietario && c.Usuario.Activo)
                    .Select(c => new { c.Usuario.Correo, c.Usuario.Nombres })
                    .ToList()
            })
            .ToListAsync(cancellationToken);

        return [.. filas.Select(f => new SuscripcionPorVencer(f.CuentaId, f.Nombre, f.Vence, [.. f.Propietarios.Select(p => (p.Correo, p.Nombres))]))];
    }

    /// <inheritdoc />
    public Task<bool> AvisoRegistradoAsync(int cuentaId, string accion, DateTime desde, CancellationToken cancellationToken = default)
    {
        return db.Auditorias.AnyAsync(a => a.CuentaId == cuentaId && a.EmpresaId == null && a.Accion == accion && a.Fecha >= desde, cancellationToken);
    }

    /// <inheritdoc />
    public async Task RegistrarAvisoAsync(int cuentaId, string accion, DateTime fechaUtc, CancellationToken cancellationToken = default)
    {
        db.Auditorias.Add(new Auditoria { CuentaId = cuentaId, Accion = accion, Entidad = nameof(Suscripcion), Fecha = fechaUtc });
        await db.SaveChangesAsync(cancellationToken);
    }
}