using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Persiste reglas promocionales y sus cambios auditados.</summary>
public interface IRepositorioCupones
{
    /// <summary>Lista promociones, incluso desactivadas.</summary>
    Task<IReadOnlyList<CuponPromocional>> ListarAsync(CancellationToken cancellationToken = default);

    /// <summary>Consulta una regla elegible y con cupos; no reserva una redención.</summary>
    Task<CuponPromocional> ObtenerDisponibleAsync(string codigo, int cuentaId, string codigoPlan, DateTime ahoraUtc, CancellationToken cancellationToken = default);

    /// <summary>Reserva un uso y crea su orden atómicamente o devuelve la reserva idempotente.</summary>
    Task<RedencionCupon> ReservarOrdenAsync(SolicitudReservaCupon solicitud, CancellationToken cancellationToken = default);

    /// <summary>Libera una reserva propia solo si no existe intento de pago ni voucher.</summary>
    Task<bool> LiberarReservaAsync(int cuentaId, Guid propietarioId, Guid ordenId, DateTime ahoraUtc, CancellationToken cancellationToken = default);

    /// <summary>
    /// Libera reservas vencidas antes de <paramref name="vencidasAntesDe"/> cuyas órdenes no tienen pagos en curso (sin
    /// intentos o solo cerrados sin pago) ni vouchers pendientes o aprobados, para devolver el cupo del cupón.
    /// </summary>
    /// <returns>Cantidad de reservas liberadas.</returns>
    Task<int> LiberarReservasVencidasAsync(DateTime vencidasAntesDe, int maximo, DateTime ahoraUtc, CancellationToken cancellationToken = default);

    /// <summary>Indica si la orden tiene una reserva promocional, incluso si se liberó.</summary>
    Task<bool> OrdenTieneCuponAsync(long ordenId, CancellationToken cancellationToken = default);

    /// <summary>Obtiene el desglose de una reserva de una cuenta y orden.</summary>
    Task<RedencionCupon> ObtenerReservaAsync(int cuentaId, long ordenId, CancellationToken cancellationToken = default);

    /// <summary>Busca la promoción aplicada al período y sus renovaciones consecutivas del mismo plan.</summary>
    Task<PromocionPeriodo> ObtenerPromocionPeriodoAsync(int cuentaId, long periodoId, CancellationToken cancellationToken = default);

    /// <summary>Crea un cupón y registra la auditoría; devuelve falso ante código repetido o destino inválido.</summary>
    Task<bool> CrearAsync(CuponPromocional cupon, string codigoPlan, Guid? cuentaPublica, Auditoria auditoria, CancellationToken cancellationToken = default);

    /// <summary>Desactiva sin eliminar el historial.</summary>
    Task<bool> DesactivarAsync(Guid idPublico, Auditoria auditoria, CancellationToken cancellationToken = default);
}