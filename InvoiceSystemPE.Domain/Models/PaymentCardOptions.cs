using System.Security.Cryptography;
using System.Text;

namespace InvoiceSystemPE.Domain.Models;

/// <summary>Versión publicada de las condiciones para guardar tarjetas.</summary>
public sealed class PaymentCardOptions
{
    /// <summary>Sección de configuración.</summary>
    public const string Section = "Payments:Cards";

    /// <summary>Versión vigente de las condiciones publicadas; sin valor se bloquea el registro.</summary>
    public string TermsVersion { get; set; }

    /// <summary>Dirección HTTPS del texto publicado para guardar tarjetas.</summary>
    public string TermsUrl { get; set; }

    /// <summary>Texto exacto de las condiciones para registrar una tarjeta.</summary>
    public string TermsText { get; set; }

    /// <summary>Calcula la huella SHA-256 del texto en UTF-8.</summary>
    public string ConditionFingerprint()
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(TermsText)));
    }

    /// <summary>Versión publicada para renovación; sin valor se bloquea la autorización.</summary>
    public string RenewalTermsVersion { get; set; }

    /// <summary>Dirección HTTPS del texto publicado de condiciones de renovación.</summary>
    public string RenewalTermsUrl { get; set; }

    /// <summary>Texto exacto de las condiciones de renovación.</summary>
    public string RenewalTermsText { get; set; }

    /// <summary>Calcula la huella SHA-256 del texto de renovación en UTF-8.</summary>
    public string RenewalConditionFingerprint()
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(RenewalTermsText)));
    }

    /// <summary>Indica si el titular puede consultar las condiciones para guardar una tarjeta.</summary>
    public bool PublishedCards()
    {
        return !string.IsNullOrWhiteSpace(TermsText) && TermsText.Length <= 20000
            && !string.IsNullOrWhiteSpace(TermsVersion) && TermsVersion.Length <= 40
            && TermsUrl?.Length <= 2048 && Uri.TryCreate(TermsUrl, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps
            && !string.IsNullOrWhiteSpace(uri.Host) && string.IsNullOrEmpty(uri.UserInfo);
    }

    /// <summary>Indica si se puede presentar al titular una versión y una dirección seguras.</summary>
    public bool PublishedRenewal()
    {
        return !string.IsNullOrWhiteSpace(RenewalTermsText) && RenewalTermsText.Length <= 20000
            && !string.IsNullOrWhiteSpace(RenewalTermsVersion) && RenewalTermsVersion.Length <= 40
            && RenewalTermsUrl?.Length <= 2048 && Uri.TryCreate(RenewalTermsUrl, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps
            && !string.IsNullOrWhiteSpace(uri.Host) && string.IsNullOrEmpty(uri.UserInfo);
    }
}