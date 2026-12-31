using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Administra condiciones del catálogo y registra la auditoría de modificaciones.</summary>
public interface IRepositorioPlanesComerciales
{
    /// <summary>Lista planes, incluso los desactivados.</summary>
    Task<IReadOnlyList<Plan>> ListarAsync(CancellationToken cancellationToken = default);

    /// <summary>Actualiza si la versión observada coincide, junto con su auditoría.</summary>
    Task<bool> ActualizarAsync(string codigo, CambiosPlanComercial cambios, Auditoria auditoria, CancellationToken cancellationToken = default);

    /// <summary>Reemplaza los beneficios si la versión del plan coincide.</summary>
    Task<bool> ActualizarBeneficiosAsync(string codigo, CambiosBeneficiosPlan cambios, Auditoria auditoria, CancellationToken cancellationToken = default);
}