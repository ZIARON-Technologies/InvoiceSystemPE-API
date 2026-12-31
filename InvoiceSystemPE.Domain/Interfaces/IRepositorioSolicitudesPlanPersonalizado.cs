using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Registra solicitudes comerciales sin modificar planes ni pagos.</summary>
public interface IRepositorioSolicitudesPlanPersonalizado
{
    /// <summary>Registra una solicitud idempotente para una cuenta activa.</summary>
    Task<SolicitudPlanPersonalizado> RegistrarAsync(SolicitudPlanPersonalizado solicitud, CancellationToken cancellationToken = default);

    /// <summary>Retira una solicitud de la cuenta si no tiene propuestas aceptadas.</summary>
    Task<bool> RetirarAsync(int cuentaId, Guid solicitudId, Guid usuarioId, DateTime ahora, CancellationToken cancellationToken = default);

    /// <summary>Cierra una solicitud sin propuestas aceptadas y registra la acción administrativa.</summary>
    Task<bool> CerrarAsync(Guid solicitudId, Guid operadorId, string motivo, DateTime ahora, CancellationToken cancellationToken = default);

    /// <summary>Publica una versión de propuesta y registra auditoría.</summary>
    Task<PropuestaPlanPersonalizado> ProponerAsync(Guid solicitudId, PropuestaPlanPersonalizado propuesta, CancellationToken cancellationToken = default);

    /// <summary>Consulta una propuesta de la cuenta indicada.</summary>
    Task<PropuestaPlanPersonalizado> ObtenerPropuestaAsync(int cuentaId, Guid solicitudId, CancellationToken cancellationToken = default);

    /// <summary>Lista versiones de una propuesta de la cuenta mediante cursor de versión.</summary>
    Task<IReadOnlyList<PropuestaPlanPersonalizado>> HistorialPropuestasAsync(int cuentaId, Guid solicitudId, int antesVersion, int limite, CancellationToken cancellationToken = default);

    /// <summary>Acepta una propuesta vigente para la cuenta propietaria.</summary>
    Task<PropuestaPlanPersonalizado> AceptarPropuestaAsync(int cuentaId, Guid propuestaId, Guid usuarioId, DateTime ahora, CancellationToken cancellationToken = default);

    /// <summary>Registra una orden idempotente desde una propuesta aceptada de una cuenta en prueba.</summary>
    Task<OrdenContratacion> CrearOrdenAsync(int cuentaId, Guid propuestaId, Guid usuarioId, Guid clave, DateTime ahora, CancellationToken cancellationToken = default);

    /// <summary>Crea una orden inmediata tras recalcular el desglose confirmado bajo bloqueo.</summary>
    Task<OrdenContratacion> CrearOrdenInmediataAsync(SolicitudOrdenPersonalizadaInmediata solicitud, DateTime ahora, CancellationToken cancellationToken = default);

    /// <summary>Lista solicitudes de plataforma mediante cursor descendente.</summary>
    Task<IReadOnlyList<SolicitudPlanPersonalizado>> ListarPlataformaAsync(long antesDe, int limite, CancellationToken cancellationToken = default);

    /// <summary>Lista solicitudes de una cuenta mediante cursor descendente.</summary>
    Task<IReadOnlyList<SolicitudPlanPersonalizado>> ListarAsync(int cuentaId, long antesDe, int limite, CancellationToken cancellationToken = default);
}