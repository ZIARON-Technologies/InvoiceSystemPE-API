using InvoiceSystemPE.Application.Localization;
using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common.Localization;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.IntegrationTests.TestDoubles;

/// <summary>
/// Servicio de textos con los idiomas es-PE y en-US y sin traducciones, para las pruebas que crean servicios sin HTTP.
/// </summary>
internal sealed class FixedTextService : ITextService
{
    /// <summary>
    /// Idiomas disponibles en las pruebas.
    /// </summary>
    private static readonly string[] Languages = ["es-PE", "en-US"];

    /// <summary>
    /// Idiomas disponibles, el de por defecto primero.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Los idiomas.</returns>
    public Task<ApiResponse<IReadOnlyList<LanguageOption>>> GetLanguagesAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<LanguageOption> options = [new("es-PE", "Español (Perú)", true), new("en-US", "English (United States)", false)];

        return Task.FromResult(ApiResponse<IReadOnlyList<LanguageOption>>.Ok(options));
    }

    /// <summary>
    /// No se usa en estas pruebas.
    /// </summary>
    /// <param name="languageCode">Código del idioma.</param>
    /// <param name="area">Área de los textos.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Nunca devuelve: lanza <see cref="NotSupportedException"/>.</returns>
    public Task<ApiResponse<TextCollection>> GetTextsAsync(string languageCode, string area, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException();
    }

    /// <summary>
    /// Idioma disponible que corresponde al pedido.
    /// </summary>
    /// <param name="requested">Código pedido.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El código disponible, o <c>null</c>.</returns>
    public Task<string> MatchLanguageAsync(string requested, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(LanguageCodes.Match(requested, Languages));
    }

    /// <summary>
    /// Devuelve el mensaje sin traducir.
    /// </summary>
    /// <param name="languageCode">Idioma de destino.</param>
    /// <param name="messageCode">Código del mensaje.</param>
    /// <param name="message">Mensaje original.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El mismo mensaje.</returns>
    public Task<string> TranslateAsync(string languageCode, string messageCode, string message, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(message);
    }
}