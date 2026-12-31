using InvoiceSystemPE.Common;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Datos mínimos de un cargo tokenizado; no contiene números de tarjeta ni códigos de seguridad.</summary>
public sealed class SolicitudCargoPasarela(Guid ordenId, decimal importe, string correo, string token, string dispositivoId = null)
{
    /// <summary>Orden comercial asociada.</summary>
    public Guid OrdenId { get; } = ordenId;

    /// <summary>Importe en soles calculado por el servidor.</summary>
    public decimal Importe { get; } = importe;

    /// <summary>Correo del titular.</summary>
    public string Correo { get; } = correo;

    /// <summary>Token temporal del proveedor; nunca debe guardarse ni registrarse.</summary>
    public string Token { get; } = token;

    /// <summary>
    /// Identificador del dispositivo que genera la librería Culqi3DS (<c>generateDevice</c>); se envía como
    /// <c>antifraud_details.device_finger_print_id</c>. Opcional mientras la integración 3DS no esté validada.
    /// </summary>
    public string DispositivoId { get; } = dispositivoId;

    /// <summary>Representación segura para diagnósticos.</summary>
    public override string ToString()
    {
        return string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.ProtectedDescriptions.PaymentRequest, OrdenId, Importe);
    }
}