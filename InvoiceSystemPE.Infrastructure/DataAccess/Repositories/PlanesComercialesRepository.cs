using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Text.Json;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>Actualiza planes bajo bloqueo y conserva una fotografía auditada.</summary>
public sealed class PlanesComercialesRepository(AppDbContext db) : IRepositorioPlanesComerciales
{
    /// <inheritdoc />
    public async Task<bool> ActualizarBeneficiosAsync(string codigo, CambiosBeneficiosPlan cambios, Auditoria auditoria, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException("La administración de planes requiere SQL Server.");
        }

        await using var transaccion = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken) : null;
        if (!await AutorizadoAsync(auditoria, cancellationToken))
        {
            return false;
        }

        var plan = db.Database.IsSqlServer()
            ? await db.Planes.FromSqlInterpolated($"SELECT * FROM [Plan] WITH (UPDLOCK, HOLDLOCK) WHERE [Codigo] = {codigo}").SingleOrDefaultAsync(cancellationToken)
            : await db.Planes.SingleOrDefaultAsync(x => x.Codigo == codigo, cancellationToken);
        if (plan is not null)
        {
            await db.Entry(plan).ReloadAsync(cancellationToken);
        }

        if (plan is null || plan.ModificadoEl != cambios.VersionEsperada)
        {
            return false;
        }

        var anteriores = await db.Set<PlanBeneficio>().Where(x => x.PlanId == plan.Id).OrderBy(x => x.Orden).ToListAsync(cancellationToken);
        auditoria.Detalle = JsonSerializer.Serialize(new { anteriores = anteriores.Select(x => x.Texto).ToArray(), nuevos = cambios.Beneficios });
        db.Set<PlanBeneficio>().RemoveRange(anteriores);
        for (var i = 0; i < cambios.Beneficios.Count; i++)
        {
            db.Set<PlanBeneficio>().Add(new PlanBeneficio { PlanId = plan.Id, Texto = cambios.Beneficios[i], Orden = checked((short)(i + 1)) });
        }

        db.Entry(plan).Property(x => x.ModificadoEl).IsModified = true;
        db.Auditorias.Add(auditoria);
        await db.SaveChangesAsync(cancellationToken);
        if (transaccion is not null)
        {
            await transaccion.CommitAsync(cancellationToken);
        }

        return true;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Plan>> ListarAsync(CancellationToken cancellationToken = default)
    {
        return await db.Planes.AsNoTracking().Include(x => x.Beneficios).OrderBy(x => x.Orden).ThenBy(x => x.Id).ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> ActualizarAsync(string codigo, CambiosPlanComercial cambios, Auditoria auditoria, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException("La administración de planes requiere SQL Server.");
        }

        await using var transaccion = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken) : null;
        if (!await AutorizadoAsync(auditoria, cancellationToken))
        {
            return false;
        }

        var plan = db.Database.IsSqlServer()
            ? await db.Planes.FromSqlInterpolated($"SELECT * FROM [Plan] WITH (UPDLOCK, HOLDLOCK) WHERE [Codigo] = {codigo}").SingleOrDefaultAsync(cancellationToken)
            : await db.Planes.SingleOrDefaultAsync(x => x.Codigo == codigo, cancellationToken);
        if (plan is not null)
        {
            await db.Entry(plan).ReloadAsync(cancellationToken);
        }

        if (plan is null || plan.ModificadoEl != cambios.VersionEsperada
            || plan.PrecioMensual == 0 && plan.PrecioAnual == 0 && (cambios.PrecioMensual != 0 || cambios.PrecioAnual != 0 || cambios.PermiteApi || !cambios.Activo)
            || (plan.PrecioMensual != 0 || plan.PrecioAnual != 0) && cambios.PrecioMensual == 0 && cambios.PrecioAnual == 0)
        {
            return false;
        }

        var anterior = new { plan.Nombre, plan.Descripcion, plan.PrecioMensual, plan.PrecioAnual, plan.MaxEmpresas, plan.MaxUsuarios, plan.MaxComprobantesMes, plan.PermiteApi, plan.Activo };
        plan.Nombre = cambios.Nombre;
        plan.Descripcion = cambios.Descripcion;
        plan.PrecioMensual = cambios.PrecioMensual;
        plan.PrecioAnual = cambios.PrecioAnual;
        plan.MaxEmpresas = cambios.MaxEmpresas;
        plan.MaxUsuarios = cambios.MaxUsuarios;
        plan.MaxComprobantesMes = cambios.MaxComprobantesMes;
        plan.PermiteApi = cambios.PermiteApi;
        plan.Activo = cambios.Activo;
        auditoria.Detalle = JsonSerializer.Serialize(new { anterior, nuevo = cambios });
        db.Auditorias.Add(auditoria);
        await db.SaveChangesAsync(cancellationToken);
        if (transaccion is not null)
        {
            await transaccion.CommitAsync(cancellationToken);
        }

        return true;
    }
    private Task<bool> AutorizadoAsync(Auditoria auditoria, CancellationToken cancellationToken)
    {
        return db.Set<PermisoPlataformaUsuario>().AnyAsync(x => x.UsuarioId == auditoria.UsuarioId && x.Usuario.Activo && x.Usuario.MfaHabilitado && x.Activo && x.Codigo == PermisosPlataforma.PagosConfigurar && (x.ExpiraEl == null || x.ExpiraEl > DateTime.UtcNow), cancellationToken);
    }
}