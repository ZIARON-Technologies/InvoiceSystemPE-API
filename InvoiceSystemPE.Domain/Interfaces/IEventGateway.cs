using InvoiceSystemPE.Domain.Models;
namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Consulta eventos directamente en la pasarela configurada.</summary>
public interface IEventGateway
{
    /// <summary>Recupera un evento autenticado con las credenciales del comercio.</summary>
    Task<GatewayEvent> QueryEventAsync(string id, CancellationToken cancellationToken = default);
}