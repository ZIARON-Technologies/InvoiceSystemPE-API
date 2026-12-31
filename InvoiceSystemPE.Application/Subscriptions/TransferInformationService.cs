using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Expone únicamente al titular los destinos configurados para transferencias.</summary>
public sealed class TransferInformationService(ICompanyRepository companyRepository, ITransferDestinationRepository transferDestinationRepository, TransferOptions options, IFileScanner scanner) : ITransferInformationService
{
    /// <summary>Consulta destinos sin registrar ni aprobar pagos.</summary>
    public async Task<ApiResponse<TransferInformation>> GetAsync(int companyId, Guid userId, CancellationToken cancellationToken = default)
    {
        if (!await companyRepository.IsOwnerAsync(companyId, userId, cancellationToken))
        {
            return ApiResponse<TransferInformation>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden027, AppResponseCodes.Messages.BusinessErrors.Forbidden027);
        }

        var accounts = (await transferDestinationRepository.ListAsync(false, cancellationToken)).Select(x => new TransferDestinationAccount
        {
            PublicId = x.PublicId,
            EntityCode = x.FinancialInstitution?.Code,
            Entity = x.Entity,
            Holder = x.Holder,
            Currency = x.Currency,
            AccountNumber = x.AccountNumber,
            Cci = x.Cci
        }).Where(Valid).ToList();
        var configured = options.Enabled && options.MaxBytesVoucher > 0 && options.MaxVoucherRequestBytes > options.MaxBytesVoucher && accounts.Count > 0 && scanner.IsConfigured();

        return ApiResponse<TransferInformation>.Ok(new TransferInformation(configured, configured ? options.MaxBytesVoucher : 0, configured ? accounts : []), AppResponseMessages.EndpointOperations.SubscriptionQueryTransfer, AppResponseCodes.Messages.EndpointOperations.SubscriptionQueryTransfer);
    }

    internal static bool Valid(TransferDestinationAccount account)
    {
        return account is not null && ValidText(account.Entity, 150) && ValidText(account.Holder, 200)
            && account.Currency?.Trim().Equals("PEN", StringComparison.OrdinalIgnoreCase) == true
            && ValidNumber(account.AccountNumber, 34) && (string.IsNullOrWhiteSpace(account.Cci) || ValidNumber(account.Cci, 34));
    }

    private static bool ValidText(string value, int max)
    {
        return !string.IsNullOrWhiteSpace(value) && value.Trim().Length <= max && !value.Any(char.IsControl);
    }

    private static bool ValidNumber(string value, int max)
    {
        return !string.IsNullOrWhiteSpace(value) && value.Trim().Length <= max && value.Trim().All(char.IsAsciiDigit);
    }
}