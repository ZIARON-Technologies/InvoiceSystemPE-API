using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Informa al titular qué medios están configurados sin iniciar pagos.</summary>
public sealed class DisponibilidadPagosService(IInformacionTransferenciaService transferencia, IPasarelaOrdenes ordenes, IPasarelaCargos cargos, OpcionesCheckout opciones, IPasarelaSesionIzipay izipay = null) : IDisponibilidadPagosService
{
    /// <summary>Comprueba la configuración local sin consultar a proveedores.</summary>
    public async Task<ApiResponse<DisponibilidadPagos>> ObtenerAsync(int empresaId, Guid usuarioId, CancellationToken cancellationToken = default)
    {
        var datos = await transferencia.ObtenerAsync(empresaId, usuarioId, cancellationToken);
        if (!datos.Status)
        {
            return ApiResponse<DisponibilidadPagos>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden026, AppResponseCodes.Messages.BusinessErrors.Forbidden026);
        }

        var vigenciaConfigurada = opciones.MinutosVigencia > 0;
        return ApiResponse<DisponibilidadPagos>.Ok(new DisponibilidadPagos(vigenciaConfigurada && ordenes.Disponible(), vigenciaConfigurada && cargos.Disponible(), datos.Value.Configurada, vigenciaConfigurada && izipay?.Disponible() == true, vigenciaConfigurada && cargos.AutenticacionDisponible()), AppResponseMessages.EndpointOperations.SuscripcionConsultarMediosPago, AppResponseCodes.Messages.EndpointOperations.SuscripcionConsultarMediosPago);
    }
}