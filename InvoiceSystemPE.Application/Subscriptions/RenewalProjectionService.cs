using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Calcula la renovación autorizada de forma informativa sin reservar ni cobrar.</summary>
public sealed class RenewalProjectionService(ICompanyRepository companyRepository, ISecurityRepository securityRepository, ISubscriptionRepository subscriptionRepository, IRenewalAuthorizationRepository renewalAuthorizationRepository, IChangeQuoteService quotes, ICouponRepository couponRepository, PaymentCardOptions options) : IRenewalProjectionService
{
    /// <summary>Proyecta el siguiente período y contrasta el importe con el límite aceptado.</summary>
#pragma warning disable S3776
    public async Task<ApiResponse<RenewalProjection>> QueryAsync(int companyId, Guid userId, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (!await companyRepository.IsOwnerAsync(companyId, userId, cancellationToken))
        {
            return ApiResponse<RenewalProjection>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden043, AppResponseCodes.Messages.BusinessErrors.Forbidden043);
        }

        var account = await securityRepository.CompanyAccountAsync(companyId, cancellationToken);
        var authorization = account is null ? null : await renewalAuthorizationRepository.CurrentAsync(account.Value, cancellationToken);
        if (authorization is null)
        {
            return ApiResponse<RenewalProjection>.NotFound(AppResponseMessages.BusinessErrors.NotFound035, AppResponseCodes.Messages.BusinessErrors.NotFound035);
        }

        var current = await subscriptionRepository.CurrentAsync(account.Value, cancellationToken);
        if (current?.SubscriptionPeriod is null || current.SubscriptionPeriod.Id != authorization.SubscriptionPeriodId || authorization.PaymentCard?.Status != PaymentCardStatus.Active || authorization.PaymentCard.ProtectedCard is null || !options.PublishedRenewal() || authorization.TermsVersion != options.RenewalTermsVersion || authorization.ConditionFingerprint != options.RenewalConditionFingerprint())
        {
            return ApiResponse<RenewalProjection>.Conflict(AppResponseMessages.BusinessErrors.Conflict147, AppResponseCodes.Messages.BusinessErrors.Conflict147);
        }

        if (current.SubscriptionPeriod.CustomProposalId is not null)
        {
            var period = current.SubscriptionPeriod;
            var price = CustomRenewalTerms.Price(period, userId);
            if (price is null || period.Cycle != authorization.Cycle || period.Currency != authorization.Currency)
            {
                return ApiResponse<RenewalProjection>.Conflict(AppResponseMessages.BusinessErrors.Conflict148, AppResponseCodes.Messages.BusinessErrors.Conflict148);
            }

            var end = period.Cycle == InvoiceSystemPE.Common.Enums.BillingCycle.Monthly ? period.End.AddMonths(1) : period.End.AddYears(1);
            var promotion = await couponRepository.GetPeriodPromotionAsync(account.Value, period.Id, cancellationToken);
            var discount = promotion is null ? 0 : CouponDiscountCalculation.CalculatePeriod(promotion.Percentage, promotion.DurationDays, promotion.DurationMonths, price.Value, promotion.StartUtc, period.End, end).Discount;
            var amount = price.Value - discount;
            return ApiResponse<RenewalProjection>.Ok(new RenewalProjection(period.End, end, price.Value, discount, amount, authorization.MaxAmount, authorization.Currency, amount <= authorization.MaxAmount, false), AppResponseMessages.EndpointOperations.RenewalAuthorizationProject, AppResponseCodes.Messages.EndpointOperations.RenewalAuthorizationProject);
        }

        var quote = await quotes.QueryAsync(companyId, userId, new ChangeQuoteRequest(authorization.PlanCode, authorization.Cycle, true), cancellationToken);
        if (!quote.Status)
        {
            return ApiResponse<RenewalProjection>.Conflict(quote.Message ?? AppResponseMessages.Availability.RenewalCalculationFailed, quote.MessageCode ?? (quote.Message is null ? AppResponseCodes.Messages.Availability.RenewalCalculationFailed : null));
        }

        var value = quote.Value;
        if (value.PlanCode != authorization.PlanCode || value.Cycle != authorization.Cycle || value.ReferentialAmount < 0 || current.SubscriptionPeriod.Currency != authorization.Currency)
        {
            return ApiResponse<RenewalProjection>.Conflict(AppResponseMessages.BusinessErrors.Conflict149, AppResponseCodes.Messages.BusinessErrors.Conflict149);
        }

        return ApiResponse<RenewalProjection>.Ok(new RenewalProjection(value.ProposedStart, value.ProposedEnd, value.PeriodPrice, value.PromoDiscount, value.ReferentialAmount, authorization.MaxAmount, authorization.Currency, value.ReferentialAmount <= authorization.MaxAmount, false), AppResponseMessages.EndpointOperations.RenewalAuthorizationProject, AppResponseCodes.Messages.EndpointOperations.RenewalAuthorizationProject);
    }
}