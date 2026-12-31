using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Catálogo de entidades donde se reciben transferencias.</summary>
public interface IFinancialInstitutionRepository
{
    /// <summary>Busca una entidad activa por código estable.</summary>
    Task<FinancialInstitution> GetActiveAsync(string code, CancellationToken cancellationToken = default);

    /// <summary>Busca una entidad por su código estable, incluso si fue desactivada.</summary>
    Task<FinancialInstitution> GetByCodeAsync(string code, CancellationToken cancellationToken = default);

    /// <summary>Lista las entidades del catálogo.</summary>
    Task<IReadOnlyList<FinancialInstitution>> ListAsync(CancellationToken cancellationToken = default);

    /// <summary>Agrega una entidad y registra la acción en una sola operación.</summary>
    Task<bool> CreateAsync(FinancialInstitution entity, AuditLog audit, CancellationToken cancellationToken = default);

    /// <summary>Cambia el nombre o la disponibilidad sin modificar el código estable.</summary>
    Task<bool> UpdateAsync(Guid publicId, string name, bool active, AuditLog audit, CancellationToken cancellationToken = default);
}