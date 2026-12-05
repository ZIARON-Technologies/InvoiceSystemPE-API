namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Datos efímeros de una sesión de prueba; el token no se conserva en la base de datos.</summary>
public sealed class SesionCheckoutIzipay
{
    /// <summary>Token de un solo uso que se entrega una sola vez al propietario.</summary>
    public string Token { get; init; }

    /// <summary>Identificador de transacción generado por el servidor.</summary>
    public string Transaccion { get; init; }

    /// <summary>Número de orden utilizado por la pasarela.</summary>
    public string NumeroOrden { get; init; }

    /// <summary>Vencimiento UTC de la sesión.</summary>
    public DateTime ExpiraEl { get; init; }

    /// <summary>Código del comercio (<c>merchantCode</c>).</summary>
    public string CodigoComercio { get; init; }

    /// <summary>Importe de la orden, el mismo enviado al pedir el token.</summary>
    public decimal Importe { get; init; }

    /// <summary>Moneda (siempre PEN).</summary>
    public string Moneda { get; init; }

    /// <summary>Clave pública RSA del comercio (<c>keyRSA</c>), si está configurada.</summary>
    public string ClaveRsa { get; init; }

    /// <summary>URL de notificaciones (<c>urlIPN</c>), si está configurada.</summary>
    public string UrlNotificacion { get; init; }
}

/// <summary>Estado del intento Izipay de una orden, sin token ni datos del proveedor.</summary>
/// <param name="Estado">preparando, preparado, resultado-desconocido, cerrado-sin-pago, pago-registrado o en-revision.</param>
/// <param name="Transaccion">Identificador de transacción del comercio.</param>
/// <param name="NumeroOrden">Número de orden enviado a Izipay.</param>
/// <param name="SesionExpiraEl">Vencimiento UTC de la sesión.</param>
/// <param name="PagoRegistrado">Hay un pago verificado por notificación firmada.</param>
/// <param name="RevisionRequerida">El pago quedó para revisión (no activa el plan).</param>
public sealed record EstadoSesionIzipay(string Estado, string Transaccion, string NumeroOrden, DateTime SesionExpiraEl, bool PagoRegistrado, bool RevisionRequerida);