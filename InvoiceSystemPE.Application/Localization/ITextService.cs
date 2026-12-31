using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Localization;

/// <summary>
/// Casos de uso de los idiomas y textos de la aplicación (decisión 29: los textos viven en la base).
/// </summary>
public interface ITextService
{
    /// <summary>
    /// Idiomas disponibles, el de por defecto primero.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Los idiomas activos.</returns>
    Task<ApiResponse<IReadOnlyList<LanguageOption>>> GetLanguagesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Textos de un área en un idioma.
    /// </summary>
    /// <param name="languageCode">Código BCP 47 del idioma ("es-PE", "en-US").</param>
    /// <param name="area">Área de los textos: <c>api</c>, <c>email</c> o <c>ui</c>.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Los textos con su versión.</returns>
    Task<ApiResponse<TextCollection>> GetTextsAsync(string languageCode, string area, CancellationToken cancellationToken = default);

    /// <summary>
    /// Idioma activo que corresponde al pedido (código exacto o el mismo idioma de otra región).
    /// </summary>
    /// <param name="requested">Código BCP 47 pedido ("en", "en-GB", "es-PE").</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El código del idioma activo, o <c>null</c> si no hay ninguno del mismo idioma.</returns>
    Task<string> MatchLanguageAsync(string requested, CancellationToken cancellationToken = default);

    /// <summary>
    /// Traduce un mensaje de la API a otro idioma por su código estable. Si el mensaje no es el texto original del
    /// código (por ejemplo, porque lleva datos insertados) o no hay traducción, lo devuelve sin cambios.
    /// </summary>
    /// <param name="languageCode">Idioma de destino.</param>
    /// <param name="messageCode">Código estable del mensaje ("BusinessErrors.NotFound038").</param>
    /// <param name="message">Mensaje en el idioma por defecto.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El mensaje traducido, o el original.</returns>
    Task<string> TranslateAsync(string languageCode, string messageCode, string message, CancellationToken cancellationToken = default);
}