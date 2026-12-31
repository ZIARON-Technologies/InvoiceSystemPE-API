using InvoiceSystemPE.Common;
namespace InvoiceSystemPE.Application.Comprobantes;

/// <summary>Configuración no secreta de los enlaces públicos temporales de comprobantes.</summary>
public sealed class OpcionesCompartirComprobantes
{
    /// <summary>Nombre de la sección de configuración.</summary>
    public const string Seccion = "CompartirComprobantes";

    /// <summary>URL pública del frontend sin barra final.</summary>
    public string UrlAplicacion { get; init; } = string.Empty;

    /// <summary>Ruta del frontend que muestra un comprobante compartido; debe contener <c>{token}</c>.</summary>
    public string RutaComprobante { get; init; } = "/comprobantes-compartidos/{token}";

    /// <summary>Base de WhatsApp para mensajes prellenados.</summary>
    public string UrlWhatsApp { get; init; } = string.Empty;

    /// <summary>Minutos que dura un enlace compartido.</summary>
    public int MinutosVigencia { get; init; } = 10080;

    /// <summary>Valida los valores antes de habilitar la generación de enlaces.</summary>
    public void Validar()
    {
        if (!Uri.TryCreate(UrlAplicacion, UriKind.Absolute, out var aplicacion) || aplicacion.Scheme is not ("https" or "http") || UrlAplicacion.EndsWith('/'))
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message009);
        }

        if (!RutaComprobante.Contains("{token}", StringComparison.Ordinal) || !RutaComprobante.StartsWith('/'))
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message010);
        }

        if (!Uri.TryCreate(UrlWhatsApp, UriKind.Absolute, out var whatsapp) || whatsapp.Scheme != "https")
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message011);
        }

        if (MinutosVigencia is < 5 or > 43200)
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message012);
        }
    }
}