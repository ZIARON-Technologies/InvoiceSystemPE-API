using InvoiceSystemPE.Application.Localization;
using InvoiceSystemPE.Common.Localization;
using InvoiceSystemPE.Infrastructure.Security;
using Microsoft.Net.Http.Headers;

namespace InvoiceSystemPE.WebAPI.Localization;

/// <summary>
/// Resuelve una sola vez por solicitud el idioma: primero <c>Accept-Language</c> (en orden de preferencia), luego el
/// idioma del perfil del usuario (claim <c>locale</c> del token) y, si no, el idioma por defecto.
/// </summary>
public sealed class RequestLanguage(IHttpContextAccessor accessor, ITextService texts) : IRequestLanguage
{
    /// <summary>
    /// Idioma ya resuelto para esta solicitud.
    /// </summary>
    private string _resolved;

    /// <summary>
    /// Código BCP 47 del idioma de la solicitud, siempre uno de los idiomas activos.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El código del idioma.</returns>
    public async Task<string> GetAsync(CancellationToken cancellationToken = default)
    {
        if (_resolved is not null)
        {
            return _resolved;
        }

        var context = accessor.HttpContext;
        foreach (var candidate in Candidates(context))
        {
            var match = await texts.MatchLanguageAsync(candidate, cancellationToken);
            if (match is not null)
            {
                _resolved = match;

                return match;
            }
        }

        _resolved = LanguageCodes.Default;

        return _resolved;
    }

    /// <summary>
    /// Idiomas candidatos en orden: los de <c>Accept-Language</c> por calidad y luego el del perfil.
    /// </summary>
    /// <param name="context">Contexto HTTP de la solicitud.</param>
    /// <returns>Los códigos candidatos.</returns>
    private static List<string> Candidates(HttpContext context)
    {
        var candidates = new List<string>();
        if (context is null)
        {
            return candidates;
        }

        if (StringWithQualityHeaderValue.TryParseList(context.Request.Headers.AcceptLanguage, out var values))
        {
            candidates.AddRange(values.OrderByDescending(v => v.Quality ?? 1).Select(v => v.Value.Value));
        }

        var profile = context.User.FindFirst(SessionClaims.Language)?.Value;
        if (!string.IsNullOrWhiteSpace(profile))
        {
            candidates.Add(profile);
        }

        return candidates;
    }
}