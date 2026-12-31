namespace InvoiceSystemPE.Domain.Models;

/// <summary>
/// Traducción de un plan a un idioma y versión del plan que se observó.
/// </summary>
/// <param name="Name">Nombre del plan en ese idioma.</param>
/// <param name="Description">Descripción del plan en ese idioma.</param>
/// <param name="Benefits">Beneficios en ese idioma, uno por cada beneficio del plan y en el mismo orden.</param>
/// <param name="ExpectedVersion">Versión (fecha de modificación) del plan que se observó.</param>
public sealed record PlanTranslationChanges(string Name, string Description, IReadOnlyList<string> Benefits, DateTime? ExpectedVersion);