namespace InvoiceSystemPE.Application.Localization;

/// <summary>
/// Idioma de la solicitud en curso: el de la cabecera <c>Accept-Language</c>; si no viene o no está disponible, el del
/// perfil del usuario; y si no, el idioma por defecto.
/// </summary>
public interface IRequestLanguage
{
    /// <summary>
    /// Código BCP 47 del idioma de la solicitud, siempre uno de los idiomas activos.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El código del idioma.</returns>
    Task<string> GetAsync(CancellationToken cancellationToken = default);
}