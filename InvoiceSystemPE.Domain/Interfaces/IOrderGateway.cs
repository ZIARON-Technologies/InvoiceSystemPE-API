using InvoiceSystemPE.Domain.Models;
namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Preparación de órdenes en una pasarela externa, sin procesar información de tarjeta.</summary>
public interface IOrderGateway
{
    /// <summary>Indica si la pasarela de pruebas tiene la configuración necesaria para iniciar un checkout.</summary>
    bool Available();

    /// <summary>Clave pública de pruebas que necesita el checkout, sin exponer credenciales privadas.</summary>
    string PublicKey();

    /// <summary>Crea una orden externa aún no pagada.</summary>
    Task<GatewayOrder> CreateAsync(GatewayOrderRequest request, CancellationToken cancellationToken = default);

    /// <summary>Consulta el estado de una orden directamente en el proveedor.</summary>
    Task<GatewayOrder> QueryAsync(string reference, CancellationToken cancellationToken = default);
}