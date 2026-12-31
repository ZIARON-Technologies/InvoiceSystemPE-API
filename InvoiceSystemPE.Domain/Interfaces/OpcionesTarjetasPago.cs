using System.Security.Cryptography;
using System.Text;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Versión publicada de las condiciones para guardar tarjetas.</summary>
public sealed class OpcionesTarjetasPago
{
    /// <summary>Sección de configuración.</summary>
    public const string Seccion = "Pagos:Tarjetas";

    /// <summary>Versión vigente de las condiciones publicadas; sin valor se bloquea el registro.</summary>
    public string VersionCondiciones { get; set; }

    /// <summary>Dirección HTTPS del texto publicado para guardar tarjetas.</summary>
    public string UrlCondiciones { get; set; }

    /// <summary>Texto exacto de las condiciones para registrar una tarjeta.</summary>
    public string TextoCondiciones { get; set; }

    /// <summary>Calcula la huella SHA-256 del texto en UTF-8.</summary>
    public string HuellaCondiciones()
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(TextoCondiciones)));
    }

    /// <summary>Versión publicada para renovación; sin valor se bloquea la autorización.</summary>
    public string VersionCondicionesRenovacion { get; set; }

    /// <summary>Dirección HTTPS del texto publicado de condiciones de renovación.</summary>
    public string UrlCondicionesRenovacion { get; set; }

    /// <summary>Texto exacto de las condiciones de renovación.</summary>
    public string TextoCondicionesRenovacion { get; set; }

    /// <summary>Calcula la huella SHA-256 del texto de renovación en UTF-8.</summary>
    public string HuellaCondicionesRenovacion()
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(TextoCondicionesRenovacion)));
    }

    /// <summary>Indica si el titular puede consultar las condiciones para guardar una tarjeta.</summary>
    public bool TarjetasPublicadas()
    {
        return !string.IsNullOrWhiteSpace(TextoCondiciones) && TextoCondiciones.Length <= 20000
            && !string.IsNullOrWhiteSpace(VersionCondiciones) && VersionCondiciones.Length <= 40
            && UrlCondiciones?.Length <= 2048 && Uri.TryCreate(UrlCondiciones, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps
            && !string.IsNullOrWhiteSpace(uri.Host) && string.IsNullOrEmpty(uri.UserInfo);
    }

    /// <summary>Indica si se puede presentar al titular una versión y una dirección seguras.</summary>
    public bool RenovacionPublicada()
    {
        return !string.IsNullOrWhiteSpace(TextoCondicionesRenovacion) && TextoCondicionesRenovacion.Length <= 20000
            && !string.IsNullOrWhiteSpace(VersionCondicionesRenovacion) && VersionCondicionesRenovacion.Length <= 40
            && UrlCondicionesRenovacion?.Length <= 2048 && Uri.TryCreate(UrlCondicionesRenovacion, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps
            && !string.IsNullOrWhiteSpace(uri.Host) && string.IsNullOrEmpty(uri.UserInfo);
    }
}