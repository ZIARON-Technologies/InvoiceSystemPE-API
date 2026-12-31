namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>
/// Traducción de un plan para la administración de la plataforma.
/// </summary>
/// <param name="Language">Código BCP 47 del idioma.</param>
/// <param name="Name">Nombre del plan en ese idioma.</param>
/// <param name="Description">Descripción del plan en ese idioma.</param>
/// <param name="Benefits">Beneficios en ese idioma, en orden.</param>
public sealed record PlanTranslationDetail(string Language, string Name, string Description, IReadOnlyList<string> Benefits);