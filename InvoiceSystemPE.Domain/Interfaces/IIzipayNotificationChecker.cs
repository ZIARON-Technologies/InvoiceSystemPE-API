using InvoiceSystemPE.Domain.Models;
namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Comprueba la firma de las notificaciones de Izipay y lee solo los datos necesarios (nunca tarjeta ni datos del comprador).</summary>
public interface IIzipayNotificationChecker
{
    /// <summary>Indica si la recepción está habilitada y configurada.</summary>
    /// <returns>Verdadero si se pueden procesar notificaciones.</returns>
    bool Available();

    /// <summary>Verifica la firma (HMAC-SHA256 en Base64 del <c>payloadHttp</c> original con la clave hash) y el comercio.</summary>
    /// <param name="payloadHttp">Texto original firmado por Izipay.</param>
    /// <param name="signature">Firma recibida.</param>
    /// <returns>Los datos si la firma es válida y el comercio es el configurado; null en otro caso.</returns>
    IzipayNotification Verify(string payloadHttp, string signature);
}