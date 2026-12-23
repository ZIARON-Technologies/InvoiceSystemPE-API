using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Reserva, envía y consulta cargos tokenizados en el entorno de prueba.</summary>
public interface ICargosTokenizadosService
{
    /// <summary>Reserva el intento antes de enviar el token temporal, sin reenvíos automáticos.</summary>
    Task<ApiResponse<CargoTokenizadoDetalle>> CrearAsync(int empresaId, Guid usuarioIdPublico, Guid ordenId, SolicitudCargoTokenizado solicitud, CancellationToken cancellationToken = default);

    /// <summary>Consulta el estado y verifica el cargo directamente con el proveedor.</summary>
    /// <summary>
    /// Continúa, una sola vez, un cargo cuyo primer intento quedó en <c>RequiereAutenticacion</c>, con los mismos token y
    /// dispositivo y el resultado de la autenticación 3DS. Deshabilitado mientras el contrato no esté configurado.
    /// </summary>
    Task<ApiResponse<CargoTokenizadoDetalle>> ContinuarAutenticacionAsync(int empresaId, Guid usuarioIdPublico, Guid ordenId, SolicitudAutenticacionCargo solicitud, CancellationToken cancellationToken = default);

    Task<ApiResponse<CargoTokenizadoDetalle>> ConsultarAsync(int empresaId, Guid usuarioIdPublico, Guid ordenId, CancellationToken cancellationToken = default);

    /// <summary>Reconcilia internamente un cargo consultado al proveedor tras recibir un evento.</summary>
    Task<ApiResponse<bool>> ProcesarCargoConsultadoAsync(CargoPasarela cargo, CancellationToken cancellationToken = default);

    /// <summary>Registra una devolución, disputa o reversión verificada directamente con la pasarela.</summary>
    Task<ApiResponse<bool>> ProcesarIncidenciaAsync(CargoPasarela cargo, CancellationToken cancellationToken = default);
}