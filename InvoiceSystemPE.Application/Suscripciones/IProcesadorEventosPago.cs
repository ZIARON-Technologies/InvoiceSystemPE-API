using InvoiceSystemPE.Application.Comun;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Procesa notificaciones de pago sin confiar en el contenido recibido del navegador o webhook.</summary>
public interface IProcesadorEventosPago
{
    /// <summary>Consulta el evento y el pago al proveedor antes de aplicar cambios.</summary>
    Task<ApiResponse<bool>> ProcesarAsync(string eventoId, CancellationToken cancellationToken = default);
}