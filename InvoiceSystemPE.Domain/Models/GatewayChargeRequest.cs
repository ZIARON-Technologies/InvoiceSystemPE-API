using InvoiceSystemPE.Common;

namespace InvoiceSystemPE.Domain.Models;

/// <summary>Datos mínimos de un cargo tokenizado; no contiene números de tarjeta ni códigos de seguridad.</summary>
public sealed class GatewayChargeRequest(Guid orderId, decimal amount, string email, string token, string deviceId = null)
{
    /// <summary>Orden comercial asociada.</summary>
    public Guid OrderId { get; } = orderId;

    /// <summary>Importe en soles calculado por el servidor.</summary>
    public decimal Amount { get; } = amount;

    /// <summary>Correo del titular.</summary>
    public string Email { get; } = email;

    /// <summary>Token temporal del proveedor; nunca debe guardarse ni registrarse.</summary>
    public string Token { get; } = token;

    /// <summary>
    /// Identificador del dispositivo que genera la librería Culqi3DS (<c>generateDevice</c>); se envía como
    /// <c>antifraud_details.device_finger_print_id</c>. Opcional mientras la integración 3DS no esté validada.
    /// </summary>
    public string DeviceId { get; } = deviceId;

    /// <summary>Representación segura para diagnósticos.</summary>
    public override string ToString()
    {
        return string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.ProtectedDescriptions.PaymentRequest, OrderId, Amount);
    }
}