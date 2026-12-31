namespace InvoiceSystemPE.Domain.Models;

/// <summary>Datos mínimos para un cargo de prueba con tarjeta tokenizada guardada.</summary>
public sealed class GatewayRecurringChargeRequest(Guid orderId, decimal amount, string email, string card)
{
    /// <summary>Orden local que respalda el cargo.</summary>
    public Guid OrderId { get; } = orderId;

    /// <summary>Importe en soles validado en el servidor.</summary>
    public decimal Amount { get; } = amount;

    /// <summary>Correo de contacto del titular.</summary>
    public string Email { get; } = email;

    /// <summary>Referencia de tarjeta de prueba, recuperada solo para el envío.</summary>
    public string Card { get; } = card;

    /// <summary>Evita revelar la referencia en diagnósticos.</summary>
    public override string ToString()
    {
        return nameof(GatewayRecurringChargeRequest);
    }
}