namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Datos efímeros de una sesión de prueba; el token no se conserva en la base de datos.</summary>
public sealed class IzipayCheckoutSession
{
    /// <summary>Token de un solo uso que se entrega una sola vez al propietario.</summary>
    public string Token { get; init; }

    /// <summary>Identificador de transacción generado por el servidor.</summary>
    public string Transaction { get; init; }

    /// <summary>Número de orden utilizado por la pasarela.</summary>
    public string OrderNumber { get; init; }

    /// <summary>Vencimiento UTC de la sesión.</summary>
    public DateTime ExpiresAt { get; init; }

    /// <summary>Código del comercio (<c>merchantCode</c>).</summary>
    public string MerchantCode { get; init; }

    /// <summary>Importe de la orden, el mismo enviado al pedir el token.</summary>
    public decimal Amount { get; init; }

    /// <summary>Moneda (siempre PEN).</summary>
    public string Currency { get; init; }

    /// <summary>Clave pública RSA del comercio (<c>keyRSA</c>), si está configurada.</summary>
    public string RsaKey { get; init; }

    /// <summary>URL de notificaciones (<c>urlIPN</c>), si está configurada.</summary>
    public string NotificationUrl { get; init; }
}