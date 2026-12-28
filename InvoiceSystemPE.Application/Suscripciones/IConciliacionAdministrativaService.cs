using InvoiceSystemPE.Application.Comun;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Consulta una referencia de prueba al proveedor antes de intentar aplicarla.</summary>
public interface IConciliacionAdministrativaService
{
    /// <summary>Conciliación administrativa auditada sin reenviar ni crear cargos.</summary>
    Task<ApiResponse<bool>> ConciliarAsync(Guid operadorId, Guid ordenId, SolicitudConciliacionAdministrativa solicitud, CancellationToken cancellationToken = default);

    /// <summary>
    /// Cierra sin cobro el intento vencido de una orden para que deje de bloquear nuevos pagos. Nunca reenvía ni anula un
    /// cobro: exige que el operador confirme que revisó el proveedor y, si el intento tiene referencia de Culqi y la
    /// pasarela está disponible, la consulta primero y se niega si el proveedor informa pago o no responde. Un cobro que
    /// llegue después queda para revisión y no activa nada.
    /// </summary>
    /// <param name="operadorId">Operador de plataforma (permiso de resolver pagos y MFA).</param>
    /// <param name="ordenId">Orden del intento.</param>
    /// <param name="solicitud">Motivo y confirmación.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Verdadero si quedó cerrado.</returns>
    Task<ApiResponse<bool>> CerrarSinPagoAsync(Guid operadorId, Guid ordenId, SolicitudCierreIntento solicitud, CancellationToken cancellationToken = default);
}