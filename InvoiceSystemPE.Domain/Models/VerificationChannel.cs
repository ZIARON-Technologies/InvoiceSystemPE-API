namespace InvoiceSystemPE.Domain.Models;

/// <summary>Medio por el que un proveedor externo entrega un código de verificación al teléfono del usuario.</summary>
public enum VerificationChannel
{
    /// <summary>Mensaje de texto.</summary>
    Sms = 1,

    /// <summary>Llamada de voz que dicta el código.</summary>
    Call = 2,

    /// <summary>Mensaje de WhatsApp.</summary>
    WhatsApp = 3
}