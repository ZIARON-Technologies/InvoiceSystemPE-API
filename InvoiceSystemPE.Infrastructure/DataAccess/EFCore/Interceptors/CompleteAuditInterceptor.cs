using InvoiceSystemPE.Common.Security;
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
public sealed class CompleteAuditInterceptor(ICurrentClient client) : SaveChangesInterceptor
{
    /// <summary>
    /// Completa los datos de auditoría (quién y cuándo) antes de guardar.
    /// </summary>
    /// <param name="eventData">Datos del evento de guardado.</param>
    /// <param name="result">Resultado de la intercepción.</param>
    /// <returns>El resultado de la intercepción.</returns>
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Complete(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    /// <summary>
    /// Completa los datos de auditoría (quién y cuándo) antes de guardar.
    /// </summary>
    /// <param name="eventData">Datos del evento de guardado.</param>
    /// <param name="result">Resultado de la intercepción.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la intercepción.</returns>
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Complete(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    /// <summary>
    /// Completa los registros de auditoría agregados en este guardado.
    /// </summary>
    /// <param name="context">Contexto que se está guardando.</param>
    private void Complete(DbContext context)
    {
        if (context is null)
        {
            return;
        }

        foreach (var audit in context.ChangeTracker.Entries<AuditLog>().Where(e => e.State == EntityState.Added).Select(e => e.Entity))
        {
            audit.Result ??= AuditResults.Success;
            audit.Correlation ??= Trim(client.Correlation, 64);
            audit.Ip ??= Trim(client.Ip, 45);
        }
    }

    /// <summary>
    /// Recorta un texto a su largo máximo.
    /// </summary>
    /// <param name="text">Texto (puede ser null).</param>
    /// <param name="max">Largo máximo.</param>
    /// <returns>El texto recortado.</returns>
    private static string Trim(string text, int max)
    {
        if (text is null || text.Length <= max)
        {
            return text;
        }

        return text[..max];
    }
}