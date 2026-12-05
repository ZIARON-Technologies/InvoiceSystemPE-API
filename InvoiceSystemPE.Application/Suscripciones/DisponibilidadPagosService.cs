using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Informa al titular qué medios están configurados sin iniciar pagos.</summary>
public sealed class DisponibilidadPagosService(InformacionTransferenciaService transferencia, IPasarelaOrdenes ordenes, IPasarelaCargos cargos, OpcionesCheckout opciones, IPasarelaSesionIzipay izipay = null)
{
    /// <summary>Comprueba la configuración local sin consultar a proveedores.</summary>
    public async Task<Resultado<DisponibilidadPagos>> ObtenerAsync(int empresaId, Guid usuarioId, CancellationToken cancellationToken = default)
    {
        var datos = await transferencia.ObtenerAsync(empresaId, usuarioId, cancellationToken);
        if (!datos.Exito)
        {
            return Resultado<DisponibilidadPagos>.Prohibido("Solo el propietario de la cuenta puede consultar los medios de pago.");
        }

        var vigenciaConfigurada = opciones.MinutosVigencia > 0;
        return Resultado<DisponibilidadPagos>.Ok(new DisponibilidadPagos(vigenciaConfigurada && ordenes.Disponible(), vigenciaConfigurada && cargos.Disponible(), datos.Valor.Configurada, vigenciaConfigurada && izipay?.Disponible() == true, vigenciaConfigurada && cargos.AutenticacionDisponible()));
    }
}