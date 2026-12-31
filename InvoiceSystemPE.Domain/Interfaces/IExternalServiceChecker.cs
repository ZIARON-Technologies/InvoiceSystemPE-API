using InvoiceSystemPE.Domain.Models;
namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Comprueba si responden los servicios externos que usa la aplicación (SUNAT, pasarelas de pago, correo y consulta de
/// documentos). Es solo informativo: no afecta la verificación de preparación ni el tráfico.
/// </summary>
public interface IExternalServiceChecker
{
    /// <summary>
    /// Comprueba cada servicio con una petición liviana (sin emitir, cobrar ni enviar credenciales). El resultado se
    /// guarda un tiempo en caché para no saturar a los proveedores.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>La hora de la comprobación y el estado de cada servicio.</returns>
    Task<ExternalServicesCheck> VerifyAsync(CancellationToken cancellationToken = default);
}