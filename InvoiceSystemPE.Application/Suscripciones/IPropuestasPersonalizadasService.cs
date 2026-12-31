using InvoiceSystemPE.Application.Comun;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Publica y acepta propuestas sin modificar suscripciones ni generar cobros.</summary>
public interface IPropuestasPersonalizadasService
{
    /// <summary>Publica una propuesta inmutable para la solicitud indicada.</summary>
    Task<ApiResponse<PropuestaPersonalizadaDetalle>> ProponerAsync(Guid operadorId, Guid solicitudId, PropuestaPersonalizadaEntrada entrada, CancellationToken cancellationToken = default);

    /// <summary>Consulta la propuesta de una solicitud perteneciente a la cuenta.</summary>
    Task<ApiResponse<PropuestaPersonalizadaDetalle>> ObtenerAsync(int empresaId, Guid usuarioId, Guid solicitudId, CancellationToken cancellationToken = default);

    /// <summary>Lista versiones anteriores y vigentes de una solicitud de la cuenta.</summary>
    Task<ApiResponse<IReadOnlyList<PropuestaPersonalizadaDetalle>>> HistorialAsync(int empresaId, Guid usuarioId, Guid solicitudId, int antesVersion, int limite, CancellationToken cancellationToken = default);

    /// <summary>Acepta una propuesta vigente sin contratar ni iniciar un pago.</summary>
    Task<ApiResponse<PropuestaPersonalizadaDetalle>> AceptarAsync(int empresaId, Guid usuarioId, Guid propuestaId, bool acepta, CancellationToken cancellationToken = default);

    /// <summary>Crea una orden desde una propuesta aceptada, sin activar la suscripción.</summary>
    Task<ApiResponse<OrdenContratacionDetalle>> CrearOrdenAsync(int empresaId, Guid usuarioId, Guid propuestaId, Guid clave, CancellationToken cancellationToken = default);

    /// <summary>Crea una orden inmediata tras confirmar y recalcular la cotización.</summary>
    Task<ApiResponse<OrdenContratacionDetalle>> CrearOrdenInmediataAsync(int empresaId, Guid usuarioId, OrdenInmediataPersonalizadaEntrada entrada, CancellationToken cancellationToken = default);

    /// <summary>Aplica una propuesta gratuita aceptada sin crear un pago.</summary>
    Task<ApiResponse<bool>> AplicarGratuitaAsync(int empresaId, Guid usuarioId, Guid ordenId, bool acepta, CancellationToken cancellationToken = default);
}