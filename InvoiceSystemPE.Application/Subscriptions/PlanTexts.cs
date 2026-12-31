using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>
/// Textos de un plan en el idioma pedido: su traducción si existe y está completa, o los del idioma por defecto.
/// El plan debe venir con sus beneficios y traducciones (con idioma y beneficios) cargados.
/// </summary>
public static class PlanTexts
{
    /// <summary>
    /// Nombre, descripción y beneficios del plan en el idioma pedido.
    /// </summary>
    /// <param name="plan">Plan con beneficios y traducciones.</param>
    /// <param name="language">Código BCP 47 del idioma pedido.</param>
    /// <returns>Los textos del plan.</returns>
    public static (string Name, string Description, IReadOnlyList<string> Benefits) For(SubscriptionPlan plan, string language)
    {
        ArgumentNullException.ThrowIfNull(plan);
        var translation = plan.Translations.FirstOrDefault(t => string.Equals(t.Language?.Code, language, StringComparison.OrdinalIgnoreCase));
        if (translation is not null && translation.Benefits.Count == plan.Benefits.Count)
        {
            return (translation.Name, translation.Description, translation.Benefits.OrderBy(b => b.Order).Select(b => b.Text).ToList());
        }

        return (plan.Name, plan.Description, plan.Benefits.OrderBy(b => b.Order).Select(b => b.Text).ToList());
    }

    /// <summary>
    /// Traducciones del plan para la administración.
    /// </summary>
    /// <param name="plan">Plan con traducciones (con idioma y beneficios).</param>
    /// <returns>Las traducciones, por código de idioma.</returns>
    public static IReadOnlyList<PlanTranslationDetail> Translations(SubscriptionPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);

        return [.. plan.Translations
            .OrderBy(t => t.Language?.Code, StringComparer.Ordinal)
            .Select(t => new PlanTranslationDetail(t.Language?.Code, t.Name, t.Description, [.. t.Benefits.OrderBy(b => b.Order).Select(b => b.Text)]))];
    }
}