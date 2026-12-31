using InvoiceSystemPE.Application.Localization;

namespace InvoiceSystemPE.IntegrationTests.TestDoubles;

/// <summary>
/// Idioma de solicitud fijo para las pruebas que crean servicios sin HTTP.
/// </summary>
/// <param name="language">Código BCP 47 que devuelve.</param>
internal sealed class FixedRequestLanguage(string language = "es-PE") : IRequestLanguage
{
    /// <summary>
    /// Devuelve siempre el idioma indicado.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El código del idioma.</returns>
    public Task<string> GetAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult(language);
    }
}