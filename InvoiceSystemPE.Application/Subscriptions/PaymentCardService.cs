using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using System.Security.Cryptography;
using System.Text;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Registra referencias tokenizadas de prueba sin conservar el token temporal.</summary>
public sealed class PaymentCardService(ICompanyRepository companyRepository, ISecurityRepository securityRepository, IPaymentCardRepository paymentCardRepository, ICardGateway gateway, ICardReferenceProtector protector, PaymentCardOptions options, TimeProvider clock) : IPaymentCardService
{
    /// <summary>Mensaje de autorización para la operación.</summary>
    private const string OwnerOnlyMessage = AppResponseMessages.SharedErrors.PaymentCardOwnerRequired;

    /// <summary>Presenta el enlace y versión de condiciones antes de solicitar su aceptación.</summary>
    public async Task<ApiResponse<PublishedCardTerms>> TermsAsync(int companyId, Guid userId, CancellationToken cancellationToken = default)
    {
        if (await OwnAccountAsync(companyId, userId, cancellationToken) is null)
        {
            return ApiResponse<PublishedCardTerms>.Forbidden(OwnerOnlyMessage, AppResponseCodes.Messages.SharedErrors.PaymentCardOwnerRequired);
        }

        if (!options.PublishedCards())
        {
            return ApiResponse<PublishedCardTerms>.Conflict(AppResponseMessages.BusinessErrors.Conflict163, AppResponseCodes.Messages.BusinessErrors.Conflict163);
        }

        return ApiResponse<PublishedCardTerms>.Ok(new PublishedCardTerms(options.TermsVersion, options.TermsUrl, gateway.Available(), options.TermsText, options.ConditionFingerprint()), AppResponseMessages.EndpointOperations.PaymentCardsTerms, AppResponseCodes.Messages.EndpointOperations.PaymentCardsTerms);
    }

    /// <summary>Registra una única vez una tarjeta para el propietario de la cuenta.</summary>
#pragma warning disable S3776
    public async Task<ApiResponse<PaymentCardDetail>> RegisterAsync(int companyId, Guid userId, PaymentCardRequest request, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (request is null || request.IdempotencyKey == Guid.Empty || !request.AcceptsTerms || string.IsNullOrWhiteSpace(request.TermsVersion) || request.TermsVersion.Length > 40)
        {
            return ApiResponse<PaymentCardDetail>.Invalid("terms", AppResponseMessages.BusinessErrors.Validation126, AppResponseCodes.Messages.BusinessErrors.Validation126);
        }

        var token = request.Token?.Trim();
        if (token is null || !token.StartsWith("tkn_test_", StringComparison.Ordinal) || token.Length <= 9 || token.Length > 100 || token.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_'))
        {
            return ApiResponse<PaymentCardDetail>.Invalid("token", AppResponseMessages.BusinessErrors.Validation127, AppResponseCodes.Messages.BusinessErrors.Validation127);
        }

        var contact = request.Contact;
        if (contact is null || new[] { contact.Names, contact.Surnames, contact.Email, contact.Address, contact.City, contact.CountryCode, contact.Phone }.Any(x => string.IsNullOrWhiteSpace(x) || x.Length > 200))
        {
            return ApiResponse<PaymentCardDetail>.Invalid("contact", AppResponseMessages.BusinessErrors.Validation128, AppResponseCodes.Messages.BusinessErrors.Validation128);
        }

        var account = await OwnAccountAsync(companyId, userId, cancellationToken);
        if (account is null)
        {
            return ApiResponse<PaymentCardDetail>.Forbidden(OwnerOnlyMessage, AppResponseCodes.Messages.SharedErrors.PaymentCardOwnerRequired);
        }

        if (!gateway.Available())
        {
            return ApiResponse<PaymentCardDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict164, AppResponseCodes.Messages.BusinessErrors.Conflict164);
        }

        if (!options.PublishedCards() || !string.Equals(request.TermsVersion.Trim(), options.TermsVersion, StringComparison.Ordinal) || !string.Equals(request.ConditionFingerprint, options.ConditionFingerprint(), StringComparison.Ordinal))
        {
            return ApiResponse<PaymentCardDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict165, AppResponseCodes.Messages.BusinessErrors.Conflict165);
        }

        var newItem = new PaymentCard { AccountId = account.Value, IdempotencyKey = request.IdempotencyKey, AcceptedBy = userId, AcceptedAt = clock.GetUtcNow().UtcDateTime, TermsVersion = request.TermsVersion.Trim(), TermsTextUtf8 = Encoding.UTF8.GetBytes(options.TermsText), ConditionFingerprint = options.ConditionFingerprint(), TermsUrl = options.TermsUrl, Status = PaymentCardStatus.Preparing };
        var (card, created) = await paymentCardRepository.ReserveAsync(newItem, cancellationToken);
        if (!created)
        {
            if (card.AcceptedBy != userId || card.TermsVersion != newItem.TermsVersion || card.ConditionFingerprint != newItem.ConditionFingerprint)
            {
                return ApiResponse<PaymentCardDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict166, AppResponseCodes.Messages.BusinessErrors.Conflict166);
            }

            return ApiResponse<PaymentCardDetail>.Ok(Detail(card), AppResponseMessages.EndpointOperations.PaymentCardsRegister, AppResponseCodes.Messages.EndpointOperations.PaymentCardsRegister);
        }

        try
        {
            var customer = await gateway.CreateCustomerAsync(contact, cancellationToken);
            var protectedCustomer = protector.Protect(account.Value, newItem.PublicId, true, customer);
            if (!await paymentCardRepository.SaveCustomerAsync(newItem.Id, protectedCustomer, CancellationToken.None))
            {
                throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message013);
            }

            var response = await gateway.CreateCardAsync(customer, token, cancellationToken);
            if (response is null || response.CustomerId != customer || string.IsNullOrWhiteSpace(response.Id) || string.IsNullOrWhiteSpace(response.Brand) || response.Brand.Length > 40 || response.LastFour?.Length != 4 || !response.LastFour.All(char.IsAsciiDigit))
            {
                throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message014);
            }

            var protectedCard = protector.Protect(account.Value, newItem.PublicId, false, response.Id);
            if (!await paymentCardRepository.ActivateAsync(newItem.Id, protectedCard, response.Brand, response.LastFour, CancellationToken.None))
            {
                throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message013);
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or InvalidOperationException or ArgumentException or System.Security.Cryptography.CryptographicException)
        {
            // Una respuesta ambigua puede representar una operación recibida: nunca se reenvía el token.
            await paymentCardRepository.MarkUnknownAsync(newItem.Id, CancellationToken.None);
        }

        var current = (await paymentCardRepository.ListAsync(account.Value, CancellationToken.None)).Single(x => x.Id == newItem.Id);
        return ApiResponse<PaymentCardDetail>.Ok(Detail(current), AppResponseMessages.EndpointOperations.PaymentCardsRegister, AppResponseCodes.Messages.EndpointOperations.PaymentCardsRegister);
    }

    /// <summary>Lista las tarjetas de la cuenta del propietario.</summary>
    public async Task<ApiResponse<IReadOnlyList<PaymentCardDetail>>> ListAsync(int companyId, Guid userId, CancellationToken cancellationToken = default)
    {
        var account = await OwnAccountAsync(companyId, userId, cancellationToken);
        if (account is null)
        {
            return ApiResponse<IReadOnlyList<PaymentCardDetail>>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden056, AppResponseCodes.Messages.BusinessErrors.Forbidden056);
        }

        var list = await paymentCardRepository.ListAsync(account.Value, cancellationToken);
        return ApiResponse<IReadOnlyList<PaymentCardDetail>>.Ok([.. list.Select(Detail)], AppResponseMessages.EndpointOperations.PaymentCardsList, AppResponseCodes.Messages.EndpointOperations.PaymentCardsList);
    }

    /// <summary>Consulta las condiciones aceptadas por el propietario de la cuenta.</summary>
    public async Task<ApiResponse<AcceptedCardTerms>> AcceptanceAsync(int companyId, Guid userId, Guid cardId, CancellationToken cancellationToken = default)
    {
        var account = await OwnAccountAsync(companyId, userId, cancellationToken);
        if (account is null)
        {
            return ApiResponse<AcceptedCardTerms>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden057, AppResponseCodes.Messages.BusinessErrors.Forbidden057);
        }

        var card = await paymentCardRepository.GetTermsAsync(account.Value, cardId, cancellationToken);
        if (card is null)
        {
            return ApiResponse<AcceptedCardTerms>.NotFound(AppResponseMessages.BusinessErrors.NotFound039, AppResponseCodes.Messages.BusinessErrors.NotFound039);
        }

        if (card.TermsTextUtf8 is not { Length: > 0 } || string.IsNullOrEmpty(card.TermsUrl) || !string.Equals(Convert.ToHexString(SHA256.HashData(card.TermsTextUtf8)), card.ConditionFingerprint, StringComparison.Ordinal))
        {
            return ApiResponse<AcceptedCardTerms>.Conflict(AppResponseMessages.BusinessErrors.Conflict143, AppResponseCodes.Messages.BusinessErrors.Conflict143);
        }

        return ApiResponse<AcceptedCardTerms>.Ok(new AcceptedCardTerms(card.TermsVersion, card.TermsUrl, Encoding.UTF8.GetString(card.TermsTextUtf8), card.ConditionFingerprint, card.AcceptedAt), AppResponseMessages.EndpointOperations.PaymentCardsAcceptance, AppResponseCodes.Messages.EndpointOperations.PaymentCardsAcceptance);
    }

    /// <summary>Deshabilita localmente la tarjeta sin eliminarla de la pasarela.</summary>
    public async Task<ApiResponse<PaymentCardDetail>> DisableAsync(int companyId, Guid userId, Guid cardId, CancellationToken cancellationToken = default)
    {
        var account = await OwnAccountAsync(companyId, userId, cancellationToken);
        if (account is null)
        {
            return ApiResponse<PaymentCardDetail>.Forbidden(OwnerOnlyMessage, AppResponseCodes.Messages.SharedErrors.PaymentCardOwnerRequired);
        }

        var accountCards = await paymentCardRepository.ListAsync(account.Value, cancellationToken);
        var card = accountCards.SingleOrDefault(x => x.PublicId == cardId);
        if (card is null)
        {
            return ApiResponse<PaymentCardDetail>.NotFound(AppResponseMessages.BusinessErrors.NotFound039, AppResponseCodes.Messages.BusinessErrors.NotFound039);
        }

        if (card.Status == PaymentCardStatus.Withdrawn)
        {
            return ApiResponse<PaymentCardDetail>.Ok(Detail(card), AppResponseMessages.EndpointOperations.PaymentCardsDisable, AppResponseCodes.Messages.EndpointOperations.PaymentCardsDisable);
        }

        if (card.Status != PaymentCardStatus.Active || !await paymentCardRepository.DisableAsync(account.Value, cardId, clock.GetUtcNow().UtcDateTime, cancellationToken))
        {
            return ApiResponse<PaymentCardDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict167, AppResponseCodes.Messages.BusinessErrors.Conflict167);
        }

        card.Status = PaymentCardStatus.Withdrawn;
        return ApiResponse<PaymentCardDetail>.Ok(Detail(card), AppResponseMessages.EndpointOperations.PaymentCardsDisable, AppResponseCodes.Messages.EndpointOperations.PaymentCardsDisable);
    }

    /// <summary>Solicita una sola vez la eliminación de una tarjeta deshabilitada en la pasarela de prueba.</summary>
    public async Task<ApiResponse<PaymentCardDetail>> DeleteInProviderAsync(int companyId, Guid userId, Guid cardId, CancellationToken cancellationToken = default)
    {
        var account = await OwnAccountAsync(companyId, userId, cancellationToken);
        if (account is null)
        {
            return ApiResponse<PaymentCardDetail>.Forbidden(OwnerOnlyMessage, AppResponseCodes.Messages.SharedErrors.PaymentCardOwnerRequired);
        }

        var card = (await paymentCardRepository.ListAsync(account.Value, cancellationToken)).SingleOrDefault(x => x.PublicId == cardId);
        if (card is null)
        {
            return ApiResponse<PaymentCardDetail>.NotFound(AppResponseMessages.BusinessErrors.NotFound039, AppResponseCodes.Messages.BusinessErrors.NotFound039);
        }

        if (card.ConfirmedDeletionAt is not null)
        {
            return ApiResponse<PaymentCardDetail>.Ok(Detail(card), AppResponseMessages.EndpointOperations.PaymentCardsDeleteEnProvider, AppResponseCodes.Messages.EndpointOperations.PaymentCardsDeleteEnProvider);
        }

        if (card.Status != PaymentCardStatus.Withdrawn || card.ProtectedCard is null || card.RequestedDeletionAt is not null)
        {
            return ApiResponse<PaymentCardDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict168, AppResponseCodes.Messages.BusinessErrors.Conflict168);
        }

        if (!gateway.Available())
        {
            return ApiResponse<PaymentCardDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict075, AppResponseCodes.Messages.BusinessErrors.Conflict075);
        }

        string reference;
        try
        {
            reference = protector.Unprotect(account.Value, card.PublicId, false, card.ProtectedCard);
        }
        catch (System.Security.Cryptography.CryptographicException)
        {
            return ApiResponse<PaymentCardDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict169, AppResponseCodes.Messages.BusinessErrors.Conflict169);
        }

        if (!await paymentCardRepository.ReserveDeletionAsync(account.Value, cardId, clock.GetUtcNow().UtcDateTime, cancellationToken))
        {
            return ApiResponse<PaymentCardDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict170, AppResponseCodes.Messages.BusinessErrors.Conflict170);
        }

        try
        {
            await gateway.DeleteCardAsync(reference, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or InvalidOperationException or ArgumentException)
        {
            return ApiResponse<PaymentCardDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict171, AppResponseCodes.Messages.BusinessErrors.Conflict171);
        }

        if (!await paymentCardRepository.ConfirmDeletionAsync(account.Value, cardId, clock.GetUtcNow().UtcDateTime, CancellationToken.None))
        {
            return ApiResponse<PaymentCardDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict172, AppResponseCodes.Messages.BusinessErrors.Conflict172);
        }

        card.ConfirmedDeletionAt = clock.GetUtcNow().UtcDateTime;
        return ApiResponse<PaymentCardDetail>.Ok(Detail(card), AppResponseMessages.EndpointOperations.PaymentCardsDeleteEnProvider, AppResponseCodes.Messages.EndpointOperations.PaymentCardsDeleteEnProvider);
    }

    private async Task<int?> OwnAccountAsync(int companyId, Guid userId, CancellationToken cancellationToken)
    {
        return await companyRepository.IsOwnerAsync(companyId, userId, cancellationToken) ? await securityRepository.CompanyAccountAsync(companyId, cancellationToken) : null;
    }

    private static PaymentCardDetail Detail(PaymentCard card)
    {
        return new PaymentCardDetail(card.PublicId, card.Status, card.Brand, card.LastFour, card.AcceptedAt, card.RequestedDeletionAt is not null && card.ConfirmedDeletionAt is null, card.ConfirmedDeletionAt is not null);
    }
}