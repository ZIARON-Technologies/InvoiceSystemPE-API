using InvoiceSystemPE.Application.Shared;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Expone únicamente al titular los destinos configurados para transferencias.</summary>
public interface ITransferInformationService
{
    /// <summary>Consulta destinos sin registrar ni aprobar pagos.</summary>
    Task<ApiResponse<TransferInformation>> GetAsync(int companyId, Guid userId, CancellationToken cancellationToken = default);
}