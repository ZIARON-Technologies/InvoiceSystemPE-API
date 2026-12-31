using InvoiceSystemPE.Common;
namespace InvoiceSystemPE.Application.Documents;

/// <summary>Configuración no secreta de los enlaces públicos temporales de comprobantes.</summary>
public sealed class DocumentSharingOptions
{
    /// <summary>Nombre de la sección de configuración.</summary>
    public const string Section = "ShareDocuments";

    /// <summary>URL pública del frontend sin barra final.</summary>
    public string ApplicationUrl { get; init; } = string.Empty;

    /// <summary>Ruta del frontend que muestra un comprobante compartido; debe contener <c>{token}</c>.</summary>
    public string DocumentPath { get; init; } = "/shared-documents/{token}";

    /// <summary>Base de WhatsApp para mensajes prellenados.</summary>
    public string UrlWhatsApp { get; init; } = string.Empty;

    /// <summary>Minutos que dura un enlace compartido.</summary>
    public int ValidityMinutes { get; init; } = 10080;

    /// <summary>Valida los valores antes de habilitar la generación de enlaces.</summary>
    public void Validate()
    {
        if (!Uri.TryCreate(ApplicationUrl, UriKind.Absolute, out var application) || application.Scheme is not ("https" or "http") || ApplicationUrl.EndsWith('/'))
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message009);
        }

        if (!DocumentPath.Contains("{token}", StringComparison.Ordinal) || !DocumentPath.StartsWith('/'))
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message010);
        }

        if (!Uri.TryCreate(UrlWhatsApp, UriKind.Absolute, out var whatsapp) || whatsapp.Scheme != "https")
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message011);
        }

        if (ValidityMinutes is < 5 or > 43200)
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message012);
        }
    }
}