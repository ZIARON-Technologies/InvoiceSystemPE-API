using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Localization;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Localization;

/// <summary>
/// Idiomas y textos de la aplicación, leídos de la base a través de <see cref="ITextRepository"/>.
/// </summary>
public sealed class TextService(ITextRepository texts) : ITextService
{
    /// <summary>
    /// Idiomas disponibles, el de por defecto primero.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Los idiomas activos.</returns>
    public async Task<ApiResponse<IReadOnlyList<LanguageOption>>> GetLanguagesAsync(CancellationToken cancellationToken = default)
    {
        return ApiResponse<IReadOnlyList<LanguageOption>>.Ok(await texts.GetLanguagesAsync(cancellationToken));
    }

    /// <summary>
    /// Textos de un área en un idioma.
    /// </summary>
    /// <param name="languageCode">Código BCP 47 del idioma ("es-PE", "en-US").</param>
    /// <param name="area">Área de los textos: <c>api</c>, <c>email</c> o <c>ui</c>.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Los textos con su versión.</returns>
    public async Task<ApiResponse<TextCollection>> GetTextsAsync(string languageCode, string area, CancellationToken cancellationToken = default)
    {
        var normalizedArea = string.IsNullOrWhiteSpace(area) ? TextAreas.Ui : area.Trim().ToLowerInvariant();
        if (!TextAreas.IsValid(normalizedArea))
        {
            return ApiResponse<TextCollection>.Invalid("area", AppResponseMessages.BusinessErrors.Validation142, AppResponseCodes.Messages.BusinessErrors.Validation142);
        }

        var language = await MatchLanguageAsync(languageCode, cancellationToken);
        var collection = language is null ? null : await texts.GetTextsAsync(language, normalizedArea, cancellationToken);

        return collection is null
            ? ApiResponse<TextCollection>.NotFound(AppResponseMessages.BusinessErrors.NotFound042, AppResponseCodes.Messages.BusinessErrors.NotFound042)
            : ApiResponse<TextCollection>.Ok(collection);
    }

    /// <summary>
    /// Idioma activo que corresponde al pedido (código exacto o el mismo idioma de otra región).
    /// </summary>
    /// <param name="requested">Código BCP 47 pedido ("en", "en-GB", "es-PE").</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El código del idioma activo, o <c>null</c> si no hay ninguno del mismo idioma.</returns>
    public async Task<string> MatchLanguageAsync(string requested, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(requested))
        {
            return null;
        }

        var languages = await texts.GetLanguagesAsync(cancellationToken);

        return LanguageCodes.Match(requested, languages.Select(l => l.Code));
    }

    /// <summary>
    /// Traduce un mensaje de la API a otro idioma por su código estable. Si el mensaje no es el texto original del
    /// código (por ejemplo, porque lleva datos insertados) o no hay traducción, lo devuelve sin cambios.
    /// </summary>
    /// <param name="languageCode">Idioma de destino.</param>
    /// <param name="messageCode">Código estable del mensaje ("BusinessErrors.NotFound038").</param>
    /// <param name="message">Mensaje en el idioma por defecto.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El mensaje traducido, o el original.</returns>
    public async Task<string> TranslateAsync(string languageCode, string messageCode, string message, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(messageCode) || string.IsNullOrEmpty(message)
            || !DefaultMessages.All.TryGetValue(messageCode, out var original) || !string.Equals(original, message, StringComparison.Ordinal))
        {
            return message;
        }

        var language = await MatchLanguageAsync(languageCode, cancellationToken);
        var collection = language is null ? null : await texts.GetTextsAsync(language, TextAreas.AreaOf(messageCode), cancellationToken);

        return collection is not null && collection.Texts.TryGetValue(messageCode, out var translated) ? translated : message;
    }
}