using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Interceptors;

/// <summary>
/// Completa cada registro de auditoría nuevo con la IP y el identificador de seguimiento de la solicitud actual, y con el
/// resultado "exito" si no se indicó otro. Cubre también los repositorios que agregan la auditoría directamente al
/// contexto dentro de su propia transacción.
/// </summary>
public sealed class CompletarAuditoriaInterceptor(IClienteActual cliente) : SaveChangesInterceptor
{
    /// <inheritdoc />
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Completar(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    /// <inheritdoc />
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Completar(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    /// <summary>
    /// Completa los registros de auditoría agregados en este guardado.
    /// </summary>
    /// <param name="contexto">Contexto que se está guardando.</param>
    private void Completar(DbContext contexto)
    {
        if (contexto is null)
        {
            return;
        }

        foreach (var auditoria in contexto.ChangeTracker.Entries<Auditoria>().Where(e => e.State == EntityState.Added).Select(e => e.Entity))
        {
            auditoria.Resultado ??= ResultadosAuditoria.Exito;
            auditoria.Correlacion ??= Recortar(cliente.Correlacion, 64);
            auditoria.Ip ??= Recortar(cliente.Ip, 45);
        }
    }

    /// <summary>
    /// Recorta un texto a su largo máximo.
    /// </summary>
    /// <param name="texto">Texto (puede ser null).</param>
    /// <param name="maximo">Largo máximo.</param>
    /// <returns>El texto recortado.</returns>
    private static string Recortar(string texto, int maximo)
    {
        if (texto is null || texto.Length <= maximo)
        {
            return texto;
        }

        return texto[..maximo];
    }
}