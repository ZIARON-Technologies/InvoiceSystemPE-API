using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Observability;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using System.Text.RegularExpressions;

namespace InvoiceSystemPE.Application.Traceability;

/// <summary>Recepción de errores del navegador: valida, depura y encola sin bloquear.</summary>
public sealed partial class ClientErrorService(ITechnicalEventLog events, TimeProvider clock) : IClientErrorService
{
    /// <summary>Clases de error admitidas.</summary>
    public static readonly IReadOnlyList<string> Types = ["error", "promesa", "http"];

    /// <summary>Valida y encola el error.</summary>
    /// <param name="error">Error reportado.</param>
    /// <param name="userPublicId">Usuario del token (no del cuerpo), o null.</param>
    /// <param name="companyPublicId">Empresa activa del token, o null.</param>
    /// <returns>Verdadero si se aceptó; un error de validación si no.</returns>
    public ApiResponse<object> Receive(ClientError error, Guid? userPublicId, Guid? companyPublicId)
    {
        var type = error?.Type?.Trim();
        var message = Purge(error?.Message, 500);
        if (type is null || !Types.Contains(type) || string.IsNullOrEmpty(message))
        {
            return ApiResponse<object>.Invalid("error", AppResponseMessages.BusinessErrors.Validation138, AppResponseCodes.Messages.BusinessErrors.Validation138);
        }

        var correlation = error.Correlation?.Trim();
        if (correlation is { Length: > 64 } || correlation?.Any(c => !(char.IsAsciiLetterOrDigit(c) || c is '-' or ':' or '.' or '|')) == true)
        {
            correlation = null;
        }

        var version = Purge(error.Version, 30);
        events.Register(new TechnicalEvent
        {
            Date = clock.GetUtcNow().UtcDateTime,
            Source = TechnicalEvents.BrowserSource,
            Type = TechnicalEvents.ClientError,
            Path = PathWithoutParameters(error.Path),
            Method = type,
            Message = message,
            Detail = Purge(error.Stack, 4000) is { } stack && version is not null ? $"v{version}\n{stack}" : Purge(error.Stack, 4000),
            Correlation = correlation,
            UserPublicId = userPublicId,
            CompanyPublicId = companyPublicId
        });

        // Aunque la cola esté llena, el navegador no tiene nada que hacer: se responde igual.
        return ApiResponse<object>.Ok(null, AppResponseMessages.EndpointOperations.TelemetryReceived, AppResponseCodes.Messages.EndpointOperations.TelemetryReceived);
    }

    /// <summary>
    /// Ruta de la pantalla sin consulta ni fragmento (pueden llevar tokens de enlaces) y acotada.
    /// </summary>
    /// <param name="path">Ruta reportada.</param>
    /// <returns>La ruta depurada, o null.</returns>
    public static string PathWithoutParameters(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        var clean = path.Trim();
        var cut = clean.IndexOfAny(['?', '#']);
        if (cut >= 0)
        {
            clean = clean[..cut];
        }

        return Purge(clean, 200);
    }

    /// <summary>
    /// Quita caracteres de control, oculta lo que parezca un secreto (tokens, correos, números largos como los de una
    /// tarjeta) y recorta el texto.
    /// </summary>
    /// <param name="text">Texto recibido.</param>
    /// <param name="max">Largo máximo.</param>
    /// <returns>El texto depurado, o null si queda vacío.</returns>
    public static string Purge(string text, int max)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var clean = new string([.. text.Where(c => c is '\n' || !char.IsControl(c))]).Trim();
        clean = Jwt().Replace(clean, "[token]");
        clean = Bearer().Replace(clean, "Bearer [token]");
        clean = Email().Replace(clean, "[email]");
        clean = LongNumber().Replace(clean, "[número]");
        clean = LongPassword().Replace(clean, "[value]");
        if (clean.Length > max)
        {
            clean = clean[..max];
        }

        return clean.Length == 0 ? null : clean;
    }

    [GeneratedRegex(@"eyJ[A-Za-z0-9_-]{5,}\.[A-Za-z0-9_-]{5,}\.[A-Za-z0-9_-]*")]
    private static partial Regex Jwt();

    [GeneratedRegex(@"Bearer\s+\S+", RegexOptions.IgnoreCase)]
    private static partial Regex Bearer();

    [GeneratedRegex(@"[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}")]
    private static partial Regex Email();

    [GeneratedRegex(@"\d[\d -]{10,}\d")]
    private static partial Regex LongNumber();

    [GeneratedRegex(@"[A-Za-z0-9+/_=-]{40,}")]
    private static partial Regex LongPassword();
}