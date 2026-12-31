using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Bitácora de acciones relevantes (<see cref="AuditLog"/>): solo se inserta, nunca se edita ni se borra. El detalle
/// no lleva secretos ni datos personales completos.
/// </summary>
public interface IAuditLog
{
    /// <summary>Guarda el registro de inmediato.</summary>
    /// <param name="audit">Registro a guardar.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Una tarea que termina al guardarlo.</returns>
    Task RegisterAsync(AuditLog audit, CancellationToken cancellationToken = default);

    /// <summary>Últimos eventos de seguridad de un usuario (los que lo tienen como protagonista).</summary>
    /// <param name="userId">Usuario.</param>
    /// <param name="prefix">Prefijo de las acciones a listar.</param>
    /// <param name="top">Cantidad máxima.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Los eventos, del más reciente al más antiguo.</returns>
    Task<IReadOnlyList<AuditLog>> RecentAsync(int userId, string prefix, int top, CancellationToken cancellationToken = default);

    /// <summary>Indica si ya hay un registro de la acción para la empresa desde una fecha (evita avisos repetidos).</summary>
    /// <param name="companyId">Empresa.</param>
    /// <param name="action">Acción.</param>
    /// <param name="from">Desde cuándo (UTC).</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns><see langword="true"/> si existe.</returns>
    Task<bool> ExistsAsync(int companyId, string action, DateTime from, CancellationToken cancellationToken = default);
}