using InvoiceSystemPE.Application.Comun;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Envía un único intento recurrente de prueba y verifica el cargo con el proveedor.</summary>
public interface IEnvioRenovacionService
{
    /// <summary>Intenta enviar una reserva una sola vez; falso indica que no quedó un pago verificado.</summary>
    Task<ApiResponse<bool>> EnviarAsync(Guid reservaId, CancellationToken cancellationToken = default);
}