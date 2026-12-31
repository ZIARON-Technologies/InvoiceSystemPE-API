using InvoiceSystemPE.Application.Comun;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Administra destinos bancarios sin eliminar registros históricos.</summary>
public interface IDestinosTransferenciaService
{
    /// <summary>Lista destinos para un operador activo con MFA.</summary>
    Task<ApiResponse<IReadOnlyList<DestinoTransferenciaDetalle>>> ListarAsync(Guid operadorId, CancellationToken cancellationToken = default);

    /// <summary>Registra un destino y audita al operador sin guardar el número de cuenta en la auditoría.</summary>
    Task<ApiResponse<DestinoTransferenciaDetalle>> CrearAsync(Guid operadorId, SolicitudDestinoTransferencia solicitud, CancellationToken cancellationToken = default);

    /// <summary>Desactiva un destino sin borrar el registro ni sus auditorías.</summary>
    Task<ApiResponse<bool>> DesactivarAsync(Guid operadorId, Guid destinoId, CancellationToken cancellationToken = default);
}