using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>
/// Lecturas agregadas para el panel. Aunque se desactiva el filtro global para la vista multiempresa,
/// la consulta siempre se restringe a una relación activa <c>EmpresaUsuario</c> del usuario autenticado.
/// </summary>
public sealed class PanelRepository(AppDbContext db) : IRepositorioPanel
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<FilaReporteComprobante>> ListarComprobantesAsync(int empresaId, DateTime desde, DateTime hastaExclusiva, CancellationToken cancellationToken = default)
    {
        return await db.Comprobantes.AsNoTracking()
            .Where(c => c.EmpresaId == empresaId && c.FechaEmision >= desde && c.FechaEmision < hastaExclusiva)
            .OrderByDescending(c => c.FechaEmision).ThenByDescending(c => c.Id)
            .Select(c => new FilaReporteComprobante(c.IdPublico, c.TipoDocumento, c.Serie, c.Numero,
                c.FechaEmision, c.ClienteNombre, c.ClienteNumeroDocumento, c.Moneda, c.Total, c.Estado, c.SunatMensaje)
            {
                Id = c.Id,
                DocumentoModificado = c.DocModificadoSerie != null && c.DocModificadoNumero != null
                    ? c.DocModificadoSerie + "-" + c.DocModificadoNumero.Value.ToString("D8")
                    : null
            })
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<FilaRegistroVentas>> ListarRegistroVentasAsync(int empresaId, DateTime desde, DateTime hastaExclusiva, CancellationToken cancellationToken = default)
    {
        string[] tipos = [TipoDocumento.Factura, TipoDocumento.Boleta, TipoDocumento.NotaCredito, TipoDocumento.NotaDebito];
        return await db.Comprobantes.AsNoTracking()
            .Where(c => c.EmpresaId == empresaId && c.FechaEmision >= desde && c.FechaEmision < hastaExclusiva && tipos.Contains(c.TipoDocumento))
            .OrderBy(c => c.FechaEmision.Date).ThenBy(c => c.TipoDocumento).ThenBy(c => c.Serie).ThenBy(c => c.Numero)
            .Select(c => new FilaRegistroVentas(c.TipoDocumento, c.Serie, c.Numero, c.FechaEmision,
                c.ClienteTipoDocumento, c.ClienteNumeroDocumento, c.ClienteNombre, c.TotalExportacion,
                c.TotalGravado - c.AnticiposGravado, c.TotalIgv, c.TotalExonerado - c.AnticiposExonerado,
                c.TotalInafecto - c.AnticiposInafecto, c.TotalIcbper, c.Total, c.Moneda, c.TipoCambio, c.Estado,
                c.DocModificadoTipo, c.DocModificadoSerie, c.DocModificadoNumero,
                c.DocumentoModificado != null ? c.DocumentoModificado.FechaEmision : null))
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<FilaResumenMultiempresa>> ListarResumenMultiempresaAsync(Guid usuarioIdPublico, DateTime desde, DateTime hastaExclusiva, CancellationToken cancellationToken = default)
    {
        var empresas = await db.Empresas.AsNoTracking()
            .Where(e => e.Activo && e.Usuarios.Any(a => a.Activo && a.Usuario.IdPublico == usuarioIdPublico))
            .Select(e => new
            {
                e.Id,
                e.IdPublico,
                e.Ruc,
                e.RazonSocial,
                e.Credencial.CertificadoVence
            })
            .ToListAsync(cancellationToken);

        var ids = empresas.Select(e => e.Id).ToList();
        var comprobantes = await db.Comprobantes.IgnoreQueryFilters().AsNoTracking()
            .Where(c => ids.Contains(c.EmpresaId) && c.FechaEmision >= desde && c.FechaEmision < hastaExclusiva)
            .GroupBy(c => c.EmpresaId)
            .Select(g => new
            {
                EmpresaId = g.Key,
                // Ventas en soles aceptadas: la nota de crédito resta.
                TotalVentas = g.Where(c => (c.Estado == Common.Enums.EstadoComprobante.Aceptado || c.Estado == Common.Enums.EstadoComprobante.AceptadoConObservaciones) && c.Moneda == Moneda.Soles)
                    .Sum(c => (decimal?)(c.TipoDocumento == TipoDocumento.NotaCredito ? -c.Total : c.Total)) ?? 0m,
                Emitidos = g.Count(),
                Pendientes = g.Count(c => c.Estado == Common.Enums.EstadoComprobante.PendienteEnvio || c.Estado == Common.Enums.EstadoComprobante.Enviado || c.Estado == Common.Enums.EstadoComprobante.ErrorEnvio),
                Rechazados = g.Count(c => c.Estado == Common.Enums.EstadoComprobante.Rechazado)
            })
            .ToDictionaryAsync(x => x.EmpresaId, cancellationToken);

        return [.. empresas.Select(e =>
        {
            var datos = comprobantes.GetValueOrDefault(e.Id);
            return new FilaResumenMultiempresa(e.IdPublico, e.Ruc, e.RazonSocial, datos?.TotalVentas ?? 0m,
                datos?.Emitidos ?? 0, datos?.Pendientes ?? 0, datos?.Rechazados ?? 0, e.CertificadoVence);
        }).OrderByDescending(e => e.TotalVentas).ThenBy(e => e.RazonSocial)];
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<CertificadoPorVencer>> CertificadosPorVencerAsync(DateTime desde, DateTime hasta, CancellationToken cancellationToken = default)
    {
        var filas = await db.Empresas.AsNoTracking()
            .Where(e => e.Activo && e.Credencial != null && e.Credencial.CertificadoVence >= desde && e.Credencial.CertificadoVence < hasta)
            .Select(e => new
            {
                e.Id,
                e.CuentaId,
                e.RazonSocial,
                Vence = e.Credencial.CertificadoVence.Value,
                Administradores = e.Usuarios
                    .Where(a => a.Activo && a.BajaEl == null && a.Usuario.Activo && a.Perfil.EsAdministrador)
                    .Select(a => new { a.Usuario.Correo, a.Usuario.Nombres })
                    .ToList()
            })
            .ToListAsync(cancellationToken);

        return [.. filas.Select(f => new CertificadoPorVencer(f.Id, f.CuentaId, f.RazonSocial, f.Vence,
            f.Administradores.Select(a => (a.Correo, a.Nombres)).ToList()))];
    }
}