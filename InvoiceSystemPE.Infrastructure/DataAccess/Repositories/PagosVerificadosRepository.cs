using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>Registro idempotente de pagos verificados con el proveedor.</summary>
public sealed class PagosVerificadosRepository(AppDbContext db) : IRepositorioPagosVerificados
{
    /// <inheritdoc />
    public Task<PagoVerificado> ObtenerAsync(long intentoId, CancellationToken cancellationToken = default)
    {
        return db.Set<PagoVerificado>().AsNoTracking().FirstOrDefaultAsync(x => x.IntentoPagoId == intentoId, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<PagoVerificado> RegistrarAsync(PagoVerificado pago, CancellationToken cancellationToken = default)
    {
        db.Set<PagoVerificado>().Add(pago);
        // La auditoría se guarda en el mismo SaveChanges: si el pago ya existía (reintento), tampoco se duplica.
        var intento = await db.Set<IntentoPago>().AsNoTracking().Where(x => x.Id == pago.IntentoPagoId).Select(x => new { x.Orden.CuentaId, x.Medio, x.Estado }).FirstOrDefaultAsync(cancellationToken);
        if (intento?.Estado == EstadoIntentoPago.CerradoSinPago)
        {
            // Llegó un cobro después de cerrar el intento: se conserva para revisión (devolución o aplicación manual) y no activa nada.
            pago.RevisionRequerida = true;
        }

        var auditoria = new Auditoria
        {
            CuentaId = intento?.CuentaId,
            Accion = AccionesAuditoria.PagoVerificadoRegistrado,
            Entidad = nameof(PagoVerificado),
            EntidadId = pago.IdPublico.ToString(),
            Fecha = pago.VerificadoEl,
            Detalle = JsonSerializer.Serialize(new { Medio = intento?.Medio.ToString(), pago.Importe, pago.Moneda, pago.RevisionRequerida })
        };
        db.Auditorias.Add(auditoria);
        try
        {
            await db.SaveChangesAsync(cancellationToken);

            return pago;
        }
        catch (DbUpdateException)
        {
            db.Entry(pago).State = EntityState.Detached;
            db.Entry(auditoria).State = EntityState.Detached;
            var existente = await ObtenerAsync(pago.IntentoPagoId, cancellationToken);
            if (existente is null)
            {
                throw;
            }

            return existente;
        }
    }
}