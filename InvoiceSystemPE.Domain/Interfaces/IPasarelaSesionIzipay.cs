namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Datos públicos que el formulario de Izipay necesita además del token (nunca claves secretas).</summary>
/// <param name="CodigoComercio">Código del comercio (<c>merchantCode</c>).</param>
/// <param name="ClaveRsa">Clave pública del panel del comercio (<c>keyRSA</c>), si está configurada.</param>
/// <param name="UrlNotificacion">URL pública de notificaciones, si está configurada.</param>
public sealed record DatosPublicosIzipay(string CodigoComercio, string ClaveRsa, string UrlNotificacion);

/// <summary>Prepara una sesión de checkout sin acreditar ni registrar un pago.</summary>
public interface IPasarelaSesionIzipay
{
    /// <summary>Indica si el adaptador está configurado para pruebas.</summary>
    bool Disponible();

    /// <summary>Datos públicos para inicializar el formulario de pago.</summary>
    /// <returns>Los datos configurados.</returns>
    DatosPublicosIzipay DatosPublicos();

    /// <summary>Solicita un token temporal de sesión; nunca repetir una respuesta ambigua automáticamente.</summary>
    Task<string> GenerarAsync(string transaccion, string orden, decimal importe, CancellationToken cancellationToken = default);
}