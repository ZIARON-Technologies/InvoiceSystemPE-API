using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using System.Text.Json;

namespace InvoiceSystemPE.Application.Comun;

/// <summary>
/// Atajo para auditar una operación de negocio. El usuario (del token), la IP, el seguimiento, la fecha y el resultado
/// los completa el registro. El detalle se serializa a JSON y nunca debe llevar secretos, contraseñas, certificados,
/// tokens ni datos de tarjeta.
/// </summary>
public static class AuditoriaOperaciones
{
    /// <summary>
    /// Registra una operación de negocio realizada con éxito.
    /// </summary>
    /// <param name="auditoria">Registro de auditoría.</param>
    /// <param name="accion">Código de la acción (constantes de <c>AccionesAuditoria</c>).</param>
    /// <param name="empresaId">Empresa afectada (o null).</param>
    /// <param name="entidad">Tipo de lo afectado.</param>
    /// <param name="entidadId">Identificador público de lo afectado.</param>
    /// <param name="detalle">Datos no sensibles que ayudan a entender la operación (o null).</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Una tarea que termina al guardar el registro.</returns>
    public static Task RegistrarOperacionAsync(this IRegistroAuditoria auditoria, string accion, int? empresaId, string entidad, string entidadId, object detalle = null, CancellationToken cancellationToken = default)
    {
        return auditoria.RegistrarAsync(new Auditoria
        {
            Accion = accion,
            EmpresaId = empresaId,
            Entidad = entidad,
            EntidadId = entidadId,
            Detalle = detalle is null ? null : JsonSerializer.Serialize(detalle)
        }, cancellationToken);
    }
}