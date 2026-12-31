using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Trazabilidad;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>
/// Consultas administrativas de auditoría y eventos técnicos. Sin conteo total: se pide un registro más para saber si
/// hay otra página. El rango de fechas es obligatorio para no recorrer toda la tabla.
/// </summary>
public sealed class ConsultaAuditoriaRepository(AppDbContext db) : IRepositorioConsultaAuditoria
{
    /// <inheritdoc />
    public async Task<PaginaConsulta<RegistroAuditoriaConsulta>> ListarAuditoriaAsync(FiltroAuditoria filtro, CancellationToken cancellationToken = default)
    {
        var consulta = db.Auditorias.AsNoTracking().Where(a => a.Fecha >= filtro.Desde && a.Fecha < filtro.Hasta);
        if (filtro.CuentaId is { } cuentaId)
        {
            consulta = consulta.Where(a => a.CuentaId == cuentaId);
        }

        if (filtro.EmpresaId is { } empresaId)
        {
            consulta = consulta.Where(a => a.EmpresaId == empresaId);
        }

        if (filtro.UsuarioId is { } usuarioId)
        {
            consulta = consulta.Where(a => a.UsuarioId == usuarioId);
        }

        if (!string.IsNullOrEmpty(filtro.AccionPrefijo))
        {
            consulta = consulta.Where(a => a.Accion.StartsWith(filtro.AccionPrefijo));
        }

        if (!string.IsNullOrEmpty(filtro.Resultado))
        {
            consulta = consulta.Where(a => a.Resultado == filtro.Resultado);
        }

        if (!string.IsNullOrEmpty(filtro.Correlacion))
        {
            consulta = consulta.Where(a => a.Correlacion == filtro.Correlacion);
        }

        // Con cuenta, empresa o usuario, los índices (…, Fecha) dan el orden. Sin ellos no hay índice por fecha: se ordena
        // por la clave (creciente al insertar, casi igual al orden por fecha) para recorrer la tabla hacia atrás y
        // detenerse al llenar la página, en lugar de ordenar el rango completo. No se agregó un índice por Fecha para no
        // encarecer cada inserción sin medición real.
        var ordenada = filtro.CuentaId is null && filtro.EmpresaId is null && filtro.UsuarioId is null
            ? consulta.OrderByDescending(a => a.Id)
            : consulta.OrderByDescending(a => a.Fecha).ThenByDescending(a => a.Id);
        var filas = await ordenada
            .Skip((filtro.NumeroPagina - 1) * filtro.Tamano)
            .Take(filtro.Tamano + 1)
            .Select(a => new RegistroAuditoriaConsulta(
                a.Fecha,
                a.Accion,
                a.Resultado,
                a.Entidad,
                a.EntidadId,
                a.Detalle,
                a.Ip,
                a.Correlacion,
                db.Usuarios.Where(u => u.Id == a.UsuarioId).Select(u => (Guid?)u.IdPublico).FirstOrDefault(),
                db.Usuarios.Where(u => u.Id == a.UsuarioId).Select(u => u.Correo).FirstOrDefault(),
                db.Empresas.IgnoreQueryFilters().Where(e => e.Id == a.EmpresaId).Select(e => (Guid?)e.IdPublico).FirstOrDefault(),
                db.Empresas.IgnoreQueryFilters().Where(e => e.Id == a.EmpresaId).Select(e => e.Ruc).FirstOrDefault(),
                db.Cuentas.Where(c => c.Id == a.CuentaId).Select(c => (Guid?)c.IdPublico).FirstOrDefault()))
            .ToListAsync(cancellationToken);

        return new PaginaConsulta<RegistroAuditoriaConsulta>([.. filas.Take(filtro.Tamano)], filtro.NumeroPagina, filtro.Tamano, filas.Count > filtro.Tamano);
    }

    /// <inheritdoc />
    public async Task<PaginaConsulta<EventoTecnico>> ListarEventosAsync(FiltroEventosTecnicos filtro, CancellationToken cancellationToken = default)
    {
        var consulta = db.Set<EventoTecnico>().AsNoTracking().Where(e => e.Fecha >= filtro.Desde && e.Fecha < filtro.Hasta);
        if (!string.IsNullOrEmpty(filtro.Origen))
        {
            consulta = consulta.Where(e => e.Origen == filtro.Origen);
        }

        if (!string.IsNullOrEmpty(filtro.Tipo))
        {
            consulta = consulta.Where(e => e.Tipo == filtro.Tipo);
        }

        if (!string.IsNullOrEmpty(filtro.Correlacion))
        {
            consulta = consulta.Where(e => e.Correlacion == filtro.Correlacion);
        }

        var filas = await consulta
            .OrderByDescending(e => e.Id)
            .Skip((filtro.NumeroPagina - 1) * filtro.Tamano)
            .Take(filtro.Tamano + 1)
            .ToListAsync(cancellationToken);

        return new PaginaConsulta<EventoTecnico>([.. filas.Take(filtro.Tamano)], filtro.NumeroPagina, filtro.Tamano, filas.Count > filtro.Tamano);
    }

    /// <inheritdoc />
    public Task<int?> CuentaIdAsync(Guid idPublico, CancellationToken cancellationToken = default)
    {
        return db.Cuentas.AsNoTracking().Where(c => c.IdPublico == idPublico).Select(c => (int?)c.Id).FirstOrDefaultAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task<int?> EmpresaIdAsync(Guid idPublico, CancellationToken cancellationToken = default)
    {
        return db.Empresas.IgnoreQueryFilters().AsNoTracking().Where(e => e.IdPublico == idPublico).Select(e => (int?)e.Id).FirstOrDefaultAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task<int?> UsuarioIdAsync(Guid idPublico, CancellationToken cancellationToken = default)
    {
        return db.Usuarios.AsNoTracking().Where(u => u.IdPublico == idPublico).Select(u => (int?)u.Id).FirstOrDefaultAsync(cancellationToken);
    }
}