namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Datos de una notificación de Izipay cuya firma ya se comprobó.</summary>
/// <param name="Codigo">Código de respuesta (<c>00</c> = autorizado).</param>
/// <param name="Transaccion">Identificador de la transacción generado por el comercio.</param>
/// <param name="NumeroOrden">Número de orden enviado al pedir la sesión.</param>
/// <param name="Moneda">Moneda.</param>
/// <param name="Importe">Importe.</param>
public sealed record NotificacionIzipay(string Codigo, string Transaccion, string NumeroOrden, string Moneda, decimal Importe);

/// <summary>Comprueba la firma de las notificaciones de Izipay y lee solo los datos necesarios (nunca tarjeta ni datos del comprador).</summary>
public interface IVerificadorNotificacionIzipay
{
    /// <summary>Indica si la recepción está habilitada y configurada.</summary>
    /// <returns>Verdadero si se pueden procesar notificaciones.</returns>
    bool Disponible();

    /// <summary>Verifica la firma (HMAC-SHA256 en Base64 del <c>payloadHttp</c> original con la clave hash) y el comercio.</summary>
    /// <param name="payloadHttp">Texto original firmado por Izipay.</param>
    /// <param name="firma">Firma recibida.</param>
    /// <returns>Los datos si la firma es válida y el comercio es el configurado; null en otro caso.</returns>
    NotificacionIzipay Verificar(string payloadHttp, string firma);
}