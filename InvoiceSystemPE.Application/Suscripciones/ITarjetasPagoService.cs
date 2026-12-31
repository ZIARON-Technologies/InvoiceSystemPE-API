using InvoiceSystemPE.Application.Comun;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Registro y consulta de tarjetas tokenizadas de prueba.</summary>
public interface ITarjetasPagoService
{
    /// <summary>Obtiene las condiciones publicadas para guardar tarjetas.</summary>
    Task<ApiResponse<CondicionesTarjetaPublicadas>> CondicionesAsync(int empresaId, Guid usuarioId, CancellationToken cancellationToken = default);

    /// <summary>Registra una única vez una tarjeta para el propietario de la cuenta.</summary>
    Task<ApiResponse<TarjetaPagoDetalle>> RegistrarAsync(int empresaId, Guid usuarioId, SolicitudTarjetaPago solicitud, CancellationToken cancellationToken = default);

    /// <summary>Lista las tarjetas de la cuenta del propietario.</summary>
    Task<ApiResponse<IReadOnlyList<TarjetaPagoDetalle>>> ListarAsync(int empresaId, Guid usuarioId, CancellationToken cancellationToken = default);

    /// <summary>Consulta las condiciones aceptadas por el propietario de la cuenta.</summary>
    Task<ApiResponse<CondicionesTarjetaAceptadas>> AceptacionAsync(int empresaId, Guid usuarioId, Guid tarjetaId, CancellationToken cancellationToken = default);

    /// <summary>Deshabilita localmente la tarjeta sin eliminarla de la pasarela.</summary>
    Task<ApiResponse<TarjetaPagoDetalle>> DeshabilitarAsync(int empresaId, Guid usuarioId, Guid tarjetaId, CancellationToken cancellationToken = default);

    /// <summary>Solicita una sola vez la eliminación de una tarjeta deshabilitada en la pasarela de prueba.</summary>
    Task<ApiResponse<TarjetaPagoDetalle>> EliminarEnProveedorAsync(int empresaId, Guid usuarioId, Guid tarjetaId, CancellationToken cancellationToken = default);
}