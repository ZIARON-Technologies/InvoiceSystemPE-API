namespace InvoiceSystemPE.Domain.Models;

/// <summary>Datos públicos que el formulario de Izipay necesita además del token (nunca claves secretas).</summary>
/// <param name="MerchantCode">Código del comercio (<c>merchantCode</c>).</param>
/// <param name="RsaKey">Clave pública del panel del comercio (<c>keyRSA</c>), si está configurada.</param>
/// <param name="NotificationUrl">URL pública de notificaciones, si está configurada.</param>
public sealed record IzipayPublicData(string MerchantCode, string RsaKey, string NotificationUrl);