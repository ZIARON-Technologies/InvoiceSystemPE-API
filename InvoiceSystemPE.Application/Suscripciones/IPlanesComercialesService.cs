using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>Consulta y modifica condiciones comerciales del catálogo.</summary>
public interface IPlanesComercialesService
{
    /// <summary>Lista planes vigentes y desactivados.</summary>
    Task<ApiResponse<IReadOnlyList<PlanComercialDetalle>>> ListarAsync(CancellationToken cancellationToken = default);

    /// <summary>Actualiza una versión observada y registra la acción del operador.</summary>
    Task<ApiResponse<bool>> ActualizarAsync(Guid operadorId, string codigo, CambiosPlanComercial cambios, CancellationToken cancellationToken = default);

    /// <summary>Actualiza la lista ordenada de beneficios con control de versión.</summary>
    Task<ApiResponse<bool>> ActualizarBeneficiosAsync(Guid operadorId, string codigo, CambiosBeneficiosPlan cambios, CancellationToken cancellationToken = default);
}