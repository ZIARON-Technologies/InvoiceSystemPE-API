using InvoiceSystemPE.Application.Shared;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Catálogo de entidades financieras bajo autorización de plataforma.</summary>
public interface IFinancialInstitutionService
{
    /// <summary>Lista las entidades registradas.</summary>
    Task<ApiResponse<IReadOnlyList<FinancialInstitutionDetail>>> ListAsync(CancellationToken cancellationToken = default);

    /// <summary>Agrega una entidad con código permanente y auditoría.</summary>
    Task<ApiResponse<FinancialInstitutionDetail>> CreateAsync(Guid operatorId, FinancialInstitutionRequest request, CancellationToken cancellationToken = default);

    /// <summary>Actualiza una entidad existente sin modificar su código.</summary>
    Task<ApiResponse<bool>> UpdateAsync(Guid operatorId, Guid publicId, FinancialInstitutionUpdate request, CancellationToken cancellationToken = default);
}