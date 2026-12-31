using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Comprueba una tarjeta de prueba con el proveedor antes de asociarla a una cuenta.</summary>
public sealed class CardReconciliationService(IUserRepository userRepository, IPaymentCardRepository paymentCardRepository, IAuditLog audit, ICardGateway gateway, ICardReferenceProtector protector, TimeProvider clock) : ICardReconciliationService
{
    /// <summary>Consulta una eliminación pendiente sin deducir la eliminación de una tarjeta inactiva o no encontrada.</summary>
    public async Task<ApiResponse<CardDeletionStatus>> QueryDeletionAsync(Guid operatorId, Guid cardId, string reason, CancellationToken cancellationToken = default)
    {
        reason = reason?.Trim();
        if (cardId == Guid.Empty || string.IsNullOrWhiteSpace(reason) || reason.Length > 500)
        {
            return ApiResponse<CardDeletionStatus>.Invalid("reason", AppResponseMessages.BusinessErrors.Validation081, AppResponseCodes.Messages.BusinessErrors.Validation081);
        }

        var operatorName = await userRepository.GetByPublicIdAsync(operatorId, cancellationToken);
        if (operatorName is not { Active: true, MfaEnabled: true })
        {
            return ApiResponse<CardDeletionStatus>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden021, AppResponseCodes.Messages.BusinessErrors.Forbidden021);
        }

        var card = await paymentCardRepository.GetPendingDeletionAsync(cardId, cancellationToken);
        if (card is null)
        {
            return ApiResponse<CardDeletionStatus>.NotFound(AppResponseMessages.BusinessErrors.NotFound025, AppResponseCodes.Messages.BusinessErrors.NotFound025);
        }

        if (!gateway.Available())
        {
            return ApiResponse<CardDeletionStatus>.Conflict(AppResponseMessages.BusinessErrors.Conflict075, AppResponseCodes.Messages.BusinessErrors.Conflict075);
        }

        await audit.RegisterAsync(new AuditLog { AccountId = card.AccountId, UserId = operatorName.Id, Action = "platform.cards.query-deletion", Entity = nameof(PaymentCard), EntityId = cardId.ToString(), Detail = System.Text.Json.JsonSerializer.Serialize(new { reason }), Date = clock.GetUtcNow().UtcDateTime }, cancellationToken);
        try
        {
            var reference = protector.Unprotect(card.AccountId, card.PublicId, false, card.ProtectedCard);
            var customer = protector.Unprotect(card.AccountId, card.PublicId, true, card.ProtectedCustomer);
            var queried = await gateway.QueryCardAsync(reference, cancellationToken);
            if (queried is null || queried.Id != reference || queried.CustomerId != customer)
            {
                return ApiResponse<CardDeletionStatus>.Conflict(AppResponseMessages.BusinessErrors.Conflict083, AppResponseCodes.Messages.BusinessErrors.Conflict083);
            }

            return ApiResponse<CardDeletionStatus>.Ok(new CardDeletionStatus(queried.Active, clock.GetUtcNow().UtcDateTime), AppResponseMessages.EndpointOperations.PlatformPanelQueryDeletionCard, AppResponseCodes.Messages.EndpointOperations.PlatformPanelQueryDeletionCard);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or InvalidOperationException or ArgumentException or System.Security.Cryptography.CryptographicException)
        {
            return ApiResponse<CardDeletionStatus>.Conflict(AppResponseMessages.BusinessErrors.Conflict084, AppResponseCodes.Messages.BusinessErrors.Conflict084);
        }
    }

    /// <summary>Consulta la tarjeta y solo concilia cuando pertenece al cliente cifrado original.</summary>
    public async Task<ApiResponse<bool>> ReconcileRecordAsync(Guid operatorId, Guid cardId, CardReconciliationRequest request, CancellationToken cancellationToken = default)
    {
        var reference = request?.ProviderReference?.Trim();
        var reason = request?.Reason?.Trim();
        if (cardId == Guid.Empty || string.IsNullOrWhiteSpace(reason) || reason.Length > 500 || reference?.StartsWith("crd_test_", StringComparison.Ordinal) != true || reference.Length <= 9 || reference.Length > 100 || reference.Any(x => !char.IsAsciiLetterOrDigit(x) && x != '_'))
        {
            return ApiResponse<bool>.Invalid("request", AppResponseMessages.BusinessErrors.Validation082, AppResponseCodes.Messages.BusinessErrors.Validation082);
        }

        var operatorName = await userRepository.GetByPublicIdAsync(operatorId, cancellationToken);
        if (operatorName is not { Active: true, MfaEnabled: true })
        {
            return ApiResponse<bool>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden021, AppResponseCodes.Messages.BusinessErrors.Forbidden021);
        }

        var card = await paymentCardRepository.GetPendingAsync(cardId, cancellationToken);
        if (card is null)
        {
            return ApiResponse<bool>.NotFound(AppResponseMessages.BusinessErrors.NotFound026, AppResponseCodes.Messages.BusinessErrors.NotFound026);
        }

        if (!gateway.Available())
        {
            return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict075, AppResponseCodes.Messages.BusinessErrors.Conflict075);
        }

        await audit.RegisterAsync(new AuditLog { AccountId = card.AccountId, UserId = operatorName.Id, Action = "platform.cards.query-provider", Entity = nameof(PaymentCard), EntityId = cardId.ToString(), Detail = System.Text.Json.JsonSerializer.Serialize(new { reason }), Date = clock.GetUtcNow().UtcDateTime }, cancellationToken);
        try
        {
            var customer = protector.Unprotect(card.AccountId, card.PublicId, true, card.ProtectedCustomer);
            var queried = await gateway.QueryCardAsync(reference, cancellationToken);
            if (queried is null || !queried.Active || queried.Id != reference || queried.CustomerId != customer || string.IsNullOrWhiteSpace(queried.Brand) || queried.Brand.Length > 40 || queried.LastFour?.Length != 4 || !queried.LastFour.All(char.IsAsciiDigit))
            {
                return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict085, AppResponseCodes.Messages.BusinessErrors.Conflict085);
            }

            var protectedValue = protector.Protect(card.AccountId, card.PublicId, false, queried.Id);
            var reconciled = await paymentCardRepository.ReconcileRecordAsync(cardId, card.ProtectedCustomer, protectedValue, queried.Brand, queried.LastFour, operatorName.Id, reason, clock.GetUtcNow().UtcDateTime, cancellationToken);
            return reconciled ? ApiResponse<bool>.Ok(true, AppResponseMessages.EndpointOperations.PlatformPanelReconcileCard, AppResponseCodes.Messages.EndpointOperations.PlatformPanelReconcileCard) : ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict086, AppResponseCodes.Messages.BusinessErrors.Conflict086);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or InvalidOperationException or ArgumentException or System.Security.Cryptography.CryptographicException)
        {
            return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict087, AppResponseCodes.Messages.BusinessErrors.Conflict087);
        }
    }
}