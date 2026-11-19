using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Bitácora de acciones relevantes (<see cref="Auditoria"/>): solo se inserta, nunca se edita ni se borra. El detalle
/// no lleva secretos ni datos personales completos.
/// </summary>
public interface IRegistroAuditoria
{
    /// <summary>Guarda el registro de inmediato.</summary>
    /// <param name="auditoria">Registro a guardar.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Una tarea que termina al guardarlo.</returns>
    Task RegistrarAsync(Auditoria auditoria, CancellationToken cancellationToken = default);

    /// <summary>Últimos eventos de seguridad de un usuario (los que lo tienen como protagonista).</summary>
    /// <param name="usuarioId">Usuario.</param>
    /// <param name="prefijo">Prefijo de las acciones a listar.</param>
    /// <param name="top">Cantidad máxima.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Los eventos, del más reciente al más antiguo.</returns>
    Task<IReadOnlyList<Auditoria>> RecientesAsync(int usuarioId, string prefijo, int top, CancellationToken cancellationToken = default);

    /// <summary>Indica si ya hay un registro de la acción para la empresa desde una fecha (evita avisos repetidos).</summary>
    /// <param name="empresaId">Empresa.</param>
    /// <param name="accion">Acción.</param>
    /// <param name="desde">Desde cuándo (UTC).</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns><see langword="true"/> si existe.</returns>
    Task<bool> ExisteAsync(int empresaId, string accion, DateTime desde, CancellationToken cancellationToken = default);
}