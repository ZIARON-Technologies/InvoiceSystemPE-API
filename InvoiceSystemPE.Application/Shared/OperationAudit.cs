using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using System.Text.Json;

namespace InvoiceSystemPE.Application.Shared;

/// <summary>
/// Atajo para auditar una operación de negocio. El usuario (del token), la IP, el seguimiento, la fecha y el resultado
/// los completa el registro. El detalle se serializa a JSON y nunca debe llevar secretos, contraseñas, certificados,
/// tokens ni datos de tarjeta.
/// </summary>
public static class OperationAudit
{
    /// <summary>
    /// Registra una operación de negocio realizada con éxito.
    /// </summary>
    /// <param name="audit">Registro de auditoría.</param>
    /// <param name="action">Código de la acción (constantes de <c>AuditActions</c>).</param>
    /// <param name="companyId">Empresa afectada (o null).</param>
    /// <param name="entity">Tipo de lo afectado.</param>
    /// <param name="entityId">Identificador público de lo afectado.</param>
    /// <param name="detail">Datos no sensibles que ayudan a entender la operación (o null).</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Una tarea que termina al guardar el registro.</returns>
    public static Task RegisterOperationAsync(this IAuditLog audit, string action, int? companyId, string entity, string entityId, object detail = null, CancellationToken cancellationToken = default)
    {
        return audit.RegisterAsync(new AuditLog
        {
            Action = action,
            CompanyId = companyId,
            Entity = entity,
            EntityId = entityId,
            Detail = detail is null ? null : JsonSerializer.Serialize(detail)
        }, cancellationToken);
    }
}