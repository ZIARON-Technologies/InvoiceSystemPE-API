using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Administra condiciones del catálogo y registra la auditoría de modificaciones.</summary>
public interface ICommercialPlanRepository
{
    /// <summary>Lista planes, incluso los desactivados.</summary>
    Task<IReadOnlyList<SubscriptionPlan>> ListAsync(CancellationToken cancellationToken = default);

    /// <summary>Actualiza si la versión observada coincide, junto con su auditoría.</summary>
    Task<bool> UpdateAsync(string code, CommercialPlanChanges changes, AuditLog audit, CancellationToken cancellationToken = default);

    /// <summary>Reemplaza los beneficios si la versión del plan coincide.</summary>
    Task<bool> UpdateBenefitsAsync(string code, PlanBenefitChanges changes, AuditLog audit, CancellationToken cancellationToken = default);

    /// <summary>
    /// Crea o reemplaza la traducción del plan a un idioma si la versión del plan coincide, junto con su auditoría.
    /// </summary>
    /// <param name="code">Código del plan.</param>
    /// <param name="language">Código BCP 47 del idioma (activo y distinto del idioma por defecto).</param>
    /// <param name="changes">Textos traducidos y versión observada.</param>
    /// <param name="audit">Registro de auditoría que se guarda con el cambio.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns><c>true</c> si se guardó; <c>false</c> si el plan o el idioma no existen, o la versión cambió.</returns>
    Task<bool> UpdateTranslationAsync(string code, string language, PlanTranslationChanges changes, AuditLog audit, CancellationToken cancellationToken = default);
}