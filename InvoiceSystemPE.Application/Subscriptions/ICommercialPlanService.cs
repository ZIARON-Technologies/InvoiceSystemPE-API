using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Consulta y modifica condiciones comerciales del catálogo.</summary>
public interface ICommercialPlanService
{
    /// <summary>Lista planes vigentes y desactivados.</summary>
    Task<ApiResponse<IReadOnlyList<CommercialPlanDetail>>> ListAsync(CancellationToken cancellationToken = default);

    /// <summary>Actualiza una versión observada y registra la acción del operador.</summary>
    Task<ApiResponse<bool>> UpdateAsync(Guid operatorId, string code, CommercialPlanChanges changes, CancellationToken cancellationToken = default);

    /// <summary>Actualiza la lista ordenada de beneficios con control de versión.</summary>
    Task<ApiResponse<bool>> UpdateBenefitsAsync(Guid operatorId, string code, PlanBenefitChanges changes, CancellationToken cancellationToken = default);

    /// <summary>
    /// Crea o reemplaza la traducción de un plan a otro idioma (nombre, descripción y beneficios) con control de versión
    /// y registra la acción del operador.
    /// </summary>
    /// <param name="operatorId">Identificador público del operador de la plataforma.</param>
    /// <param name="code">Código del plan.</param>
    /// <param name="language">Código BCP 47 del idioma de la traducción.</param>
    /// <param name="changes">Textos traducidos y versión observada.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns><c>true</c> si se guardó.</returns>
    Task<ApiResponse<bool>> UpdateTranslationAsync(Guid operatorId, string code, string language, PlanTranslationChanges changes, CancellationToken cancellationToken = default);
}