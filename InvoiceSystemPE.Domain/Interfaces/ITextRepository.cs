using InvoiceSystemPE.Domain.Models;
namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Consulta de los idiomas y textos guardados en la base (esquema <c>Localization</c>).
/// </summary>
public interface ITextRepository
{
    /// <summary>
    /// Idiomas activos, el de por defecto primero.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Los idiomas disponibles.</returns>
    Task<IReadOnlyList<LanguageOption>> GetLanguagesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Textos de un área en un idioma activo.
    /// </summary>
    /// <param name="languageCode">Código BCP 47 del idioma.</param>
    /// <param name="area">Área de los textos (<c>api</c>, <c>email</c> o <c>ui</c>).</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Los textos, o <c>null</c> si el idioma no existe o no está activo.</returns>
    Task<TextCollection> GetTextsAsync(string languageCode, string area, CancellationToken cancellationToken = default);
}