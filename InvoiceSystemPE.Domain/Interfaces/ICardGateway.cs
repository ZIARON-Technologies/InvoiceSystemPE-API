using InvoiceSystemPE.Domain.Models;
namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Registro de clientes y tarjetas tokenizadas en una pasarela de pruebas.</summary>
public interface ICardGateway
{
    /// <summary>Indica si la integración de tarjetas de prueba está habilitada y configurada.</summary>
    bool Available();

    /// <summary>Crea un cliente en la pasarela; una respuesta ambigua requiere conciliación.</summary>
    Task<string> CreateCustomerAsync(GatewayCustomerData data, CancellationToken cancellationToken = default);

    /// <summary>Asocia un token efímero a un cliente; no acepta datos completos de tarjeta.</summary>
    Task<GatewayCard> CreateCardAsync(string customerId, string temporaryToken, CancellationToken cancellationToken = default);

    /// <summary>Solicita al proveedor eliminar una tarjeta de prueba; un fallo puede ser ambiguo.</summary>
    Task DeleteCardAsync(string cardId, CancellationToken cancellationToken = default);

    /// <summary>Consulta una tarjeta de prueba para comprobar su titularidad y estado en la pasarela.</summary>
    Task<GatewayCard> QueryCardAsync(string cardId, CancellationToken cancellationToken = default);
}