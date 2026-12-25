using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Aplica un pago a la cuenta con una transición transaccional e idempotente.</summary>
public interface IRepositorioAplicacionPagos
{
    /// <summary>Aplica una propuesta gratuita aceptada sin registrar un pago.</summary>
    Task<PeriodoContratado> AplicarPropuestaGratuitaAsync(int cuentaId, Guid ordenId, Guid propietarioId, DateTime ahoraUtc, CancellationToken cancellationToken = default);

    /// <summary>Activa un período desde prueba o devuelve el período ya aplicado; null si requiere conciliación.</summary>
    Task<PeriodoContratado> AplicarDesdePruebaAsync(int cuentaId, long pagoId, DateTime inicioUtc, CancellationToken cancellationToken = default);

    /// <summary>Aplica un pago verificado a un cambio aceptado o lo deja para conciliación.</summary>
    Task<PeriodoContratado> AplicarCambioAsync(int cuentaId, long pagoId, DateTime ahoraUtc, CancellationToken cancellationToken = default);

    /// <summary>Aplica de forma idempotente un cambio aceptado cuyo importe sea cero.</summary>
    Task<PeriodoContratado> AplicarCambioSinCobroAsync(int cuentaId, Guid ordenId, Guid propietarioId, DateTime ahoraUtc, CancellationToken cancellationToken = default);

    /// <summary>Activa de forma idempotente una orden cuyo cupón cubre el importe íntegro.</summary>
    Task<PeriodoContratado> AplicarCuponSinCobroAsync(int cuentaId, Guid ordenId, Guid propietarioId, DateTime ahoraUtc, CancellationToken cancellationToken = default);

    /// <summary>Registra una incidencia confirmada por el proveedor y suspende el período si corresponde.</summary>
    Task<bool> RegistrarIncidenciaAsync(CargoPasarela cargo, DateTime ahoraUtc, CancellationToken cancellationToken = default);

    /// <summary>Registra la revisión administrativa sin alterar el bloqueo del período.</summary>
    Task<bool> RegistrarRevisionAsync(Guid pagoId, int operadorId, string motivo, DateTime ahoraUtc, CancellationToken cancellationToken = default);

    /// <summary>
    /// Levanta el bloqueo de los períodos vigentes de una cuenta cuando todas sus incidencias de pago ya fueron
    /// revisadas. Devuelve cuántos períodos se rehabilitaron (cero si no correspondía).
    /// </summary>
    Task<int> RehabilitarPeriodosAsync(Guid cuentaId, int operadorId, string motivo, DateTime ahoraUtc, CancellationToken cancellationToken = default);
}