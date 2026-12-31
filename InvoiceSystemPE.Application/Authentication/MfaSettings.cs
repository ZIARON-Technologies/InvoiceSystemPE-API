namespace InvoiceSystemPE.Application.Authentication;

/// <summary>Datos para agregar la cuenta a la aplicación autenticadora.</summary>
/// <param name="UriOtpauth">URI <c>otpauth://totp/…</c> que se muestra como código QR.</param>
/// <param name="QrPng">El mismo QR como imagen PNG en data URI, generado en el servidor (nunca por un servicio externo).</param>
/// <param name="ManualPassword">La misma clave en grupos de cuatro, para escribirla si no se puede escanear el QR.</param>
/// <param name="Expires">Hasta cuándo (UTC) se puede confirmar el primer código.</param>
public sealed record MfaSettings(string UriOtpauth, string QrPng, string ManualPassword, DateTime Expires);