using InvoiceSystemPE.Application.Comun;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Informa al titular qué medios están configurados sin iniciar pagos.</summary>
public interface IDisponibilidadPagosService
{
    /// <summary>Comprueba la configuración local sin consultar a proveedores.</summary>
    Task<ApiResponse<DisponibilidadPagos>> ObtenerAsync(int empresaId, Guid usuarioId, CancellationToken cancellationToken = default);
}