using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using System.Diagnostics.CodeAnalysis;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Registra una solicitud con precio validado e idempotencia por cuenta.</summary>
[SuppressMessage("SonarAnalyzer.CSharp", "S107", Justification = "Constructor receives cohesive authentication dependencies through dependency injection.")]
public sealed class SubscriptionOrderService(ICompanyRepository companyRepository, ISecurityRepository securityRepository, ISubscriptionRepository subscriptionRepository, ISubscriptionOrderRepository subscriptionOrderRepository, IPaymentApplicationRepository paymentApplicationRepository, ICouponRepository couponRepository, IPlanQuoteService quotes, IChangeQuoteService changes, CheckoutOptions options, TimeProvider clock, IAuditLog audit = null) : ISubscriptionOrderService
{
    /// <summary>Mensaje cuando la empresa no tiene una cuenta disponible.</summary>
    private const string FoundNotAccountMessage = AppResponseMessages.SharedErrors.AccountNotFound;

    /// <summary>Confirma y aplica un cupón que cubre el importe completo de la orden.</summary>
    public async Task<ApiResponse<bool>> ApplyCouponWithoutChargeAsync(int companyId, Guid userPublicId, Guid orderId, bool acceptsTerms, CheckoutTerms terms, CancellationToken cancellationToken = default)
    {
        if (orderId == Guid.Empty || !await companyRepository.IsOwnerAsync(companyId, userPublicId, cancellationToken))
        {
            return ApiResponse<bool>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden028, AppResponseCodes.Messages.BusinessErrors.Forbidden028);
        }

        var accountId = await securityRepository.CompanyAccountAsync(companyId, cancellationToken);
        if (accountId is null)
        {
            return ApiResponse<bool>.NotFound(FoundNotAccountMessage, AppResponseCodes.Messages.SharedErrors.AccountNotFound);
        }

        var order = await subscriptionOrderRepository.GetForUpdateAsync(accountId.Value, orderId, cancellationToken);
        var reservation = order is null ? null : await couponRepository.GetReservationAsync(accountId.Value, order.Id, cancellationToken);
        if (!acceptsTerms || order is null || reservation is null || terms is null || order.Amount != 0
            || terms.PlanCode != order.PlanCode || terms.Cycle.ToString() != order.Cycle || terms.Amount != order.Amount
            || terms.MaxCompanies != order.MaxCompanies || terms.MaxUsers != order.MaxUsers
            || terms.MaxMonthlyDocuments != order.MaxMonthlyDocuments || terms.AllowsApi != order.AllowsApi
            || !CouponConditionValidator.Matches(order, reservation, terms.Coupon))
        {
            return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict106, AppResponseCodes.Messages.BusinessErrors.Conflict106);
        }

        var period = await paymentApplicationRepository.ApplyCouponWithoutChargeAsync(accountId.Value, orderId, userPublicId, clock.GetUtcNow().UtcDateTime, cancellationToken);
        return period is null ? ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict107, AppResponseCodes.Messages.BusinessErrors.Conflict107) : ApiResponse<bool>.Ok(true, AppResponseMessages.EndpointOperations.SubscriptionApplyCouponWithoutCharge, AppResponseCodes.Messages.EndpointOperations.SubscriptionApplyCouponWithoutCharge);
    }

    /// <summary>Libera una reserva sin intento de pago ni voucher pendiente o aprobado.</summary>
    public async Task<ApiResponse<bool>> ReleaseCouponAsync(int companyId, Guid userPublicId, Guid orderId, CancellationToken cancellationToken = default)
    {
        if (orderId == Guid.Empty || !await companyRepository.IsOwnerAsync(companyId, userPublicId, cancellationToken))
        {
            return ApiResponse<bool>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden029, AppResponseCodes.Messages.BusinessErrors.Forbidden029);
        }

        var accountId = await securityRepository.CompanyAccountAsync(companyId, cancellationToken);
        if (accountId is null)
        {
            return ApiResponse<bool>.NotFound(FoundNotAccountMessage, AppResponseCodes.Messages.SharedErrors.AccountNotFound);
        }

        var released = await couponRepository.ReleaseReservationAsync(accountId.Value, userPublicId, orderId, clock.GetUtcNow().UtcDateTime, cancellationToken);
        return released ? ApiResponse<bool>.Ok(true, AppResponseMessages.EndpointOperations.SubscriptionReleaseCoupon, AppResponseCodes.Messages.EndpointOperations.SubscriptionReleaseCoupon) : ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict108, AppResponseCodes.Messages.BusinessErrors.Conflict108);
    }

    /// <summary>Reserva un cupón y crea una orden sin iniciar el cobro.</summary>
    public async Task<ApiResponse<CouponOrderDetail>> CreateWithCouponAsync(int companyId, Guid userPublicId, CouponOrderRequest request, CancellationToken cancellationToken = default)
    {
        var code = request?.CouponCode?.Trim().ToUpperInvariant();
        var plan = request?.PlanCode?.Trim().ToUpperInvariant();
        if (request is null || request.IdempotencyKey == Guid.Empty || !Enum.IsDefined(request.Cycle)
            || string.IsNullOrEmpty(code) || code.Length > 40 || code.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-')
            || string.IsNullOrEmpty(plan) || plan.Length > 20 || plan.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-')
            || request.ExpectedPrice <= 0 || decimal.Round(request.ExpectedPrice, 2) != request.ExpectedPrice
            || request.ExpectedDiscount < 0 || request.ExpectedDiscount > request.ExpectedPrice || decimal.Round(request.ExpectedDiscount, 2) != request.ExpectedDiscount)
        {
            return ApiResponse<CouponOrderDetail>.Invalid("request", AppResponseMessages.BusinessErrors.Validation097, AppResponseCodes.Messages.BusinessErrors.Validation097);
        }

        if (!await companyRepository.IsOwnerAsync(companyId, userPublicId, cancellationToken))
        {
            return ApiResponse<CouponOrderDetail>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden030, AppResponseCodes.Messages.BusinessErrors.Forbidden030);
        }

        var accountId = await securityRepository.CompanyAccountAsync(companyId, cancellationToken);
        if (accountId is null)
        {
            return ApiResponse<CouponOrderDetail>.NotFound(FoundNotAccountMessage, AppResponseCodes.Messages.SharedErrors.AccountNotFound);
        }

        if (options.ValidityMinutes is <= 0 or > 525600)
        {
            return ApiResponse<CouponOrderDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict109, AppResponseCodes.Messages.BusinessErrors.Conflict109);
        }

        var now = clock.GetUtcNow().UtcDateTime;
        var data = new CouponReservationRequest(accountId.Value, userPublicId, plan, request.Cycle, code, request.ExpectedPrice, request.ExpectedDiscount, request.IdempotencyKey, now.AddMinutes(options.ValidityMinutes));
        var redemption = await couponRepository.ReserveOrderAsync(data, cancellationToken);
        if (redemption is null)
        {
            return ApiResponse<CouponOrderDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict110, AppResponseCodes.Messages.BusinessErrors.Conflict110);
        }

        return ApiResponse<CouponOrderDetail>.Ok(new CouponOrderDetail(Map(redemption.Order), redemption.Coupon.Code, redemption.Order.Amount + redemption.Discount, redemption.Discount, redemption.ReservationExpiresAt, redemption.Percentage, redemption.Coupon.DurationDays, redemption.Coupon.DurationMonths), AppResponseMessages.EndpointOperations.SubscriptionCreateOrderWithCoupon, AppResponseCodes.Messages.EndpointOperations.SubscriptionCreateOrderWithCoupon);
    }

    /// <summary>Aplica un cambio aceptado de importe cero sin crear un pago.</summary>
    public async Task<ApiResponse<bool>> ApplyChangeWithoutChargeAsync(int companyId, Guid userPublicId, Guid orderId, CancellationToken cancellationToken = default)
    {
        if (orderId == Guid.Empty || !await companyRepository.IsOwnerAsync(companyId, userPublicId, cancellationToken))
        {
            return ApiResponse<bool>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden031, AppResponseCodes.Messages.BusinessErrors.Forbidden031);
        }

        var accountId = await securityRepository.CompanyAccountAsync(companyId, cancellationToken);
        if (accountId is null)
        {
            return ApiResponse<bool>.NotFound(FoundNotAccountMessage, AppResponseCodes.Messages.SharedErrors.AccountNotFound);
        }

        var period = await paymentApplicationRepository.ApplyChangeWithoutChargeAsync(accountId.Value, orderId, userPublicId, clock.GetUtcNow().UtcDateTime, cancellationToken);
        return period is null ? ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict111, AppResponseCodes.Messages.BusinessErrors.Conflict111) : ApiResponse<bool>.Ok(true, AppResponseMessages.EndpointOperations.SubscriptionApplyChangeWithoutCharge, AppResponseCodes.Messages.EndpointOperations.SubscriptionApplyChangeWithoutCharge);
    }

    /// <summary>Registra la aceptación de las condiciones de cambio vigentes, sin cobrar.</summary>
#pragma warning disable S3776
    public async Task<ApiResponse<bool>> AcceptChangeAsync(int companyId, Guid userPublicId, Guid orderId, ChangeAcceptanceRequest request, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (orderId == Guid.Empty || request is not { Accepts: true, Terms: not null })
        {
            return ApiResponse<bool>.Invalid("terms", AppResponseMessages.BusinessErrors.Validation098, AppResponseCodes.Messages.BusinessErrors.Validation098);
        }

        if (!await companyRepository.IsOwnerAsync(companyId, userPublicId, cancellationToken))
        {
            return ApiResponse<bool>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden032, AppResponseCodes.Messages.BusinessErrors.Forbidden032);
        }

        var accountId = await securityRepository.CompanyAccountAsync(companyId, cancellationToken);
        if (accountId is null)
        {
            return ApiResponse<bool>.NotFound(FoundNotAccountMessage, AppResponseCodes.Messages.SharedErrors.AccountNotFound);
        }

        return await companyRepository.RunWithAccountLockAsync(accountId.Value, async () =>
        {
            if (!await companyRepository.IsOwnerAsync(companyId, userPublicId, cancellationToken))
            {
                return ApiResponse<bool>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden033, AppResponseCodes.Messages.BusinessErrors.Forbidden033);
            }

            var order = await subscriptionOrderRepository.GetForUpdateAsync(accountId.Value, orderId, cancellationToken);
            if (order is null || order.SourcePeriodId is null)
            {
                return ApiResponse<bool>.NotFound(AppResponseMessages.BusinessErrors.NotFound032, AppResponseCodes.Messages.BusinessErrors.NotFound032);
            }

            if (request.Terms != Map(order))
            {
                return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict112, AppResponseCodes.Messages.BusinessErrors.Conflict112);
            }

            var now = clock.GetUtcNow().UtcDateTime;
            var current = await subscriptionRepository.CurrentAsync(accountId.Value, cancellationToken);
            var period = current?.SubscriptionPeriod;
            if (order.ChangeOnFinish == false && period is not null && await subscriptionRepository.ObservedCreditAsync(accountId.Value, period.Id, cancellationToken))
            {
                return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict089, AppResponseCodes.Messages.BusinessErrors.Conflict089);
            }

            if (order.CustomProposalId is not null)
            {
                if (current?.Status != SubscriptionStatus.Active || period is null || period.Id != order.SourcePeriodId || period.BlockedByPayment || period.End <= now
                    || current.StartDate != period.Start || current.EndDate != period.End || !CustomOrderValidator.MatchesWithPeriod(order, period)
                    || !CustomOrderValidator.Matches(order, userPublicId, now))
                {
                    return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict113, AppResponseCodes.Messages.BusinessErrors.Conflict113);
                }

                return ApiResponse<bool>.Ok(true, AppResponseMessages.EndpointOperations.SubscriptionAcceptOrderChange, AppResponseCodes.Messages.EndpointOperations.SubscriptionAcceptOrderChange);
            }

            var plan = (await subscriptionRepository.ListPlansAsync(cancellationToken)).FirstOrDefault(x => x.Id == order.PlanId);
            var price = order.Cycle == BillingCycle.Monthly.ToString() ? plan?.MonthlyPrice : plan?.AnnualPrice;
            if (order.QuoteExpiresAt is null || order.QuoteExpiresAt <= now || current?.Status != SubscriptionStatus.Active
                || period is null || period.Id != order.SourcePeriodId || period.BlockedByPayment || period.End <= now
                || current.StartDate != period.Start || current.EndDate != period.End || price != order.ProposedPeriodPrice
                || plan?.Code != order.PlanCode || plan.Name != order.PlanName || plan.MaxCompanies != order.MaxCompanies
                || plan.MaxUsers != order.MaxUsers || plan.MaxMonthlyDocuments != order.MaxMonthlyDocuments || plan.AllowsApi != order.AllowsApi)
            {
                return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict114, AppResponseCodes.Messages.BusinessErrors.Conflict114);
            }

            if (order.ChangeOnFinish == true && order.ProposedStart is { } start && order.ProposedEnd is { } end)
            {
                var discount = await RenewalDiscountAsync(accountId.Value, period, order.PlanCode, order.Cycle, price.Value, start, end, cancellationToken);
                if ((order.PromoDiscount ?? 0) != discount || order.ProposedCredit != 0 || order.ProposedCost != price || order.Amount != price - discount)
                {
                    return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict115, AppResponseCodes.Messages.BusinessErrors.Conflict115);
                }
            }

            if (order.ChangeOnFinish == false)
            {
                if (order.ProposedStart is null || order.ProposedStart < period.Start || order.ProposedStart >= period.End || period.End <= period.Start)
                {
                    return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict116, AppResponseCodes.Messages.BusinessErrors.Conflict116);
                }

                var proportion = (decimal)(period.End - order.ProposedStart.Value).Ticks / (period.End - period.Start).Ticks;
                var credit = decimal.Round((period.ValueForCredit ?? period.Amount) * proportion, 2, MidpointRounding.AwayFromZero);
                var cost = decimal.Round(order.ProposedPeriodPrice.Value * proportion, 2, MidpointRounding.AwayFromZero);
                if (credit > cost || order.ProposedCredit != credit || order.ProposedCost != cost || order.Amount != cost - credit)
                {
                    return ApiResponse<bool>.Conflict(AppResponseMessages.BusinessErrors.Conflict117, AppResponseCodes.Messages.BusinessErrors.Conflict117);
                }
            }

            if (order.ChangeAcceptedAt is null)
            {
                order.ChangeAcceptedAt = now;
                order.ChangeAcceptedBy = userPublicId;
                await subscriptionOrderRepository.SaveChangesAsync(cancellationToken);
                if (audit is not null)
                {
                    // Dentro de la misma operación bloqueada: la aceptación y su registro van juntos.
                    await audit.RegisterAsync(new AuditLog { AccountId = accountId, CompanyId = companyId, Action = AuditActions.AcceptedPlanChange, Entity = nameof(SubscriptionOrder), EntityId = order.PublicId.ToString(), Detail = System.Text.Json.JsonSerializer.Serialize(new { order.PlanCode, order.Cycle, order.Amount, order.ChangeOnFinish }) }, cancellationToken);
                }
            }

            return ApiResponse<bool>.Ok(true, AppResponseMessages.EndpointOperations.SubscriptionAcceptOrderChange, AppResponseCodes.Messages.EndpointOperations.SubscriptionAcceptOrderChange);
        }, cancellationToken);
    }

    /// <summary>Registra una intención de cambio de plan sin iniciar pagos.</summary>
#pragma warning disable S3776
    public async Task<ApiResponse<SubscriptionOrderDetail>> CreateChangeAsync(int companyId, Guid userPublicId, ChangeOrderRequest request, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (request is null || request.IdempotencyKey == Guid.Empty || string.IsNullOrWhiteSpace(request.PlanCode) || !Enum.IsDefined(request.Cycle) || request.ExpectedAmount < 0)
        {
            return ApiResponse<SubscriptionOrderDetail>.Invalid("request", AppResponseMessages.BusinessErrors.Validation099, AppResponseCodes.Messages.BusinessErrors.Validation099);
        }

        if (!await companyRepository.IsOwnerAsync(companyId, userPublicId, cancellationToken))
        {
            return ApiResponse<SubscriptionOrderDetail>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden034, AppResponseCodes.Messages.BusinessErrors.Forbidden034);
        }

        var accountId = await securityRepository.CompanyAccountAsync(companyId, cancellationToken);
        if (accountId is null)
        {
            return ApiResponse<SubscriptionOrderDetail>.NotFound(FoundNotAccountMessage, AppResponseCodes.Messages.SharedErrors.AccountNotFound);
        }

        return await companyRepository.RunWithAccountLockAsync(accountId.Value, async () =>
        {
            if (!await companyRepository.IsOwnerAsync(companyId, userPublicId, cancellationToken))
            {
                return ApiResponse<SubscriptionOrderDetail>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden035, AppResponseCodes.Messages.BusinessErrors.Forbidden035);
            }

            var existing = await subscriptionOrderRepository.SearchByIdempotencyKeyAsync(accountId.Value, request.IdempotencyKey, cancellationToken);
            if (existing is not null)
            {
                return RespondChange(existing, request).WithSuccessMessage(AppResponseMessages.EndpointOperations.SubscriptionCreateOrderChange, AppResponseCodes.Messages.EndpointOperations.SubscriptionCreateOrderChange);
            }

            var quote = await changes.QueryAsync(companyId, userPublicId, new ChangeQuoteRequest(request.PlanCode, request.Cycle, request.OnFinish), cancellationToken);
            if (!quote.Status || quote.Value.ReferentialAmount != request.ExpectedAmount)
            {
                return ApiResponse<SubscriptionOrderDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict118, AppResponseCodes.Messages.BusinessErrors.Conflict118);
            }

            if (options.ValidityMinutes is <= 0 or > 525600)
            {
                return ApiResponse<SubscriptionOrderDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict119, AppResponseCodes.Messages.BusinessErrors.Conflict119);
            }

            var period = (await subscriptionRepository.CurrentAsync(accountId.Value, cancellationToken))?.SubscriptionPeriod;
            var plans = await subscriptionRepository.ListPlansAsync(cancellationToken);
            var plan = plans.FirstOrDefault(x => x.Code == quote.Value.PlanCode);
            if (period is null || plan is null || (request.Cycle == BillingCycle.Monthly ? plan.MonthlyPrice : plan.AnnualPrice) != quote.Value.PeriodPrice)
            {
                return ApiResponse<SubscriptionOrderDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict120, AppResponseCodes.Messages.BusinessErrors.Conflict120);
            }

            if (request.OnFinish && await RenewalDiscountAsync(accountId.Value, period, plan.Code, request.Cycle.ToString(), quote.Value.PeriodPrice, quote.Value.ProposedStart, quote.Value.ProposedEnd, cancellationToken) != quote.Value.PromoDiscount)
            {
                return ApiResponse<SubscriptionOrderDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict121, AppResponseCodes.Messages.BusinessErrors.Conflict121);
            }

            var order = new SubscriptionOrder
            {
                AccountId = accountId.Value,
                PlanId = plan.Id,
                PlanCode = plan.Code,
                PlanName = plan.Name,
                Cycle = request.Cycle.ToString(),
                Amount = quote.Value.ReferentialAmount,
                MaxCompanies = plan.MaxCompanies,
                MaxUsers = plan.MaxUsers,
                MaxMonthlyDocuments = plan.MaxMonthlyDocuments,
                AllowsApi = plan.AllowsApi,
                IdempotencyKey = request.IdempotencyKey,
                SourcePeriodId = period.Id,
                ChangeOnFinish = request.OnFinish,
                ProposedStart = quote.Value.ProposedStart,
                ProposedEnd = quote.Value.ProposedEnd,
                ProposedCredit = quote.Value.ConsumedNotCredit,
                ProposedCost = quote.Value.ProportionalCost,
                PromoDiscount = quote.Value.PromoDiscount,
                QuoteExpiresAt = new[] { quote.Value.QueriedAt.AddMinutes(options.ValidityMinutes), period.End }.Min(),
                ProposedPeriodPrice = quote.Value.PeriodPrice
            };
            return RespondChange(await subscriptionOrderRepository.CreateAsync(order, cancellationToken), request).WithSuccessMessage(AppResponseMessages.EndpointOperations.SubscriptionCreateOrderChange, AppResponseCodes.Messages.EndpointOperations.SubscriptionCreateOrderChange);
        }, cancellationToken);
    }

#pragma warning disable S107
    private async Task<decimal> RenewalDiscountAsync(int accountId, SubscriptionPeriod period, string planCode, string cycle, decimal price, DateTime start, DateTime end, CancellationToken cancellationToken)
#pragma warning restore S107
    {
        if (period.PlanCode != planCode || period.Cycle.ToString() != cycle)
        {
            return 0;
        }

        var promotion = await couponRepository.GetPeriodPromotionAsync(accountId, period.Id, cancellationToken);
        return promotion is null ? 0 : CouponDiscountCalculation.CalculatePeriod(promotion.Percentage, promotion.DurationDays, promotion.DurationMonths, price, promotion.StartUtc, start, end).Discount;
    }

    private static ApiResponse<SubscriptionOrderDetail> RespondChange(SubscriptionOrder order, ChangeOrderRequest request)
    {
        if (order.SourcePeriodId is null || order.ChangeOnFinish != request.OnFinish || !string.Equals(order.PlanCode, request.PlanCode.Trim(), StringComparison.OrdinalIgnoreCase)
            || order.Cycle != request.Cycle.ToString() || order.Amount != request.ExpectedAmount)
        {
            return ApiResponse<SubscriptionOrderDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict122, AppResponseCodes.Messages.BusinessErrors.Conflict122);
        }

        return ApiResponse<SubscriptionOrderDetail>.Ok(Map(order));
    }

    /// <summary>Lista las órdenes de la cuenta del propietario con sus estados de pago.</summary>
    public async Task<ApiResponse<Page<SubscriptionOrderSummary>>> ListAsync(int companyId, Guid userPublicId, int pageNumber, int size, CancellationToken cancellationToken = default)
    {
        if (pageNumber < 1 || size is < 1 or > 100 || (long)(pageNumber - 1) * size > int.MaxValue)
        {
            return ApiResponse<Page<SubscriptionOrderSummary>>.Invalid("pagination", AppResponseMessages.BusinessErrors.Validation100, AppResponseCodes.Messages.BusinessErrors.Validation100);
        }

        if (!await companyRepository.IsOwnerAsync(companyId, userPublicId, cancellationToken))
        {
            return ApiResponse<Page<SubscriptionOrderSummary>>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden036, AppResponseCodes.Messages.BusinessErrors.Forbidden036);
        }

        var accountId = await securityRepository.CompanyAccountAsync(companyId, cancellationToken);
        if (accountId is null)
        {
            return ApiResponse<Page<SubscriptionOrderSummary>>.NotFound(FoundNotAccountMessage, AppResponseCodes.Messages.SharedErrors.AccountNotFound);
        }

        var (records, total) = await subscriptionOrderRepository.ListAsync(accountId.Value, pageNumber, size, cancellationToken);
        var items = records.Select(x => new SubscriptionOrderSummary(Map(x.Order), x.Attempt?.Status, x.Attempt?.Method, x.Attempt?.ExpiresAt, x.Payment is not null, x.Payment is not null && x.Period is null, x.Period?.Start, x.Period?.End, CouponConditionValidator.Map(x.Order, x.Redemption), x.Redemption?.Status, x.Voucher is null ? null : new DetailVoucher(x.Voucher.PublicId, x.Voucher.ReviewPending, x.Voucher.CreatedAt, x.Voucher.Approved, x.Voucher.ResolvedAt, x.Voucher.ResolutionReason, x.Voucher.TransferDestination?.PublicId, x.Voucher.TransferDestination?.Active), x.Payment is null || (!x.Payment.RequiredReview && x.Payment.ReturnedCents == 0 && !x.Payment.DisputeDetected && !x.Payment.ReversalDetected) ? null : new CustomerPaymentIncident(x.Payment.RequiredReview, x.Payment.ReturnedCents / 100m, x.Payment.DisputeDetected, x.Payment.ReversalDetected))).ToList();

        return ApiResponse<Page<SubscriptionOrderSummary>>.Ok(new Page<SubscriptionOrderSummary>(items, total, pageNumber, size), AppResponseMessages.EndpointOperations.SubscriptionListOrders, AppResponseCodes.Messages.EndpointOperations.SubscriptionListOrders);
    }

    /// <summary>
    /// Crea el recurso solicitado.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="userPublicId">Usuario autenticado que realiza la operación.</param>
    /// <param name="request">Datos solicitados para la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
#pragma warning disable S3776
    public async Task<ApiResponse<SubscriptionOrderDetail>> CreateAsync(int companyId, Guid userPublicId, SubscriptionOrderRequest request, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (request is null || request.IdempotencyKey == Guid.Empty || string.IsNullOrWhiteSpace(request.PlanCode) || !Enum.IsDefined(request.Cycle) || request.ExpectedAmount <= 0)
        {
            return ApiResponse<SubscriptionOrderDetail>.Invalid("request", AppResponseMessages.BusinessErrors.Validation101, AppResponseCodes.Messages.BusinessErrors.Validation101);
        }

        if (!await companyRepository.IsOwnerAsync(companyId, userPublicId, cancellationToken))
        {
            return ApiResponse<SubscriptionOrderDetail>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden037, AppResponseCodes.Messages.BusinessErrors.Forbidden037);
        }

        var accountId = await securityRepository.CompanyAccountAsync(companyId, cancellationToken);
        if (accountId is null)
        {
            return ApiResponse<SubscriptionOrderDetail>.NotFound(FoundNotAccountMessage, AppResponseCodes.Messages.SharedErrors.AccountNotFound);
        }

        return await companyRepository.RunWithAccountLockAsync(accountId.Value, async () =>
        {
            if (!await companyRepository.IsOwnerAsync(companyId, userPublicId, cancellationToken))
            {
                return ApiResponse<SubscriptionOrderDetail>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden038, AppResponseCodes.Messages.BusinessErrors.Forbidden038);
            }

            var existing = await subscriptionOrderRepository.SearchByIdempotencyKeyAsync(accountId.Value, request.IdempotencyKey, cancellationToken);
            if (existing is not null)
            {
                if (await couponRepository.OrderHasCouponAsync(existing.Id, cancellationToken))
                {
                    return ApiResponse<SubscriptionOrderDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict123, AppResponseCodes.Messages.BusinessErrors.Conflict123);
                }

                return RespondOrder(existing, request).WithSuccessMessage(AppResponseMessages.EndpointOperations.SubscriptionCreateOrder, AppResponseCodes.Messages.EndpointOperations.SubscriptionCreateOrder);
            }

            var quote = await quotes.QueryAsync(companyId, userPublicId, new PlanQuoteRequest(request.PlanCode, request.Cycle), cancellationToken);
            if (!quote.Status)
            {
                return ApiResponse<SubscriptionOrderDetail>.Conflict(quote.Message ?? AppResponseMessages.Availability.PlanUnavailable, quote.MessageCode ?? (quote.Message is null ? AppResponseCodes.Messages.Availability.PlanUnavailable : null));
            }

            if (quote.Value.ReferentialAmount != request.ExpectedAmount)
            {
                return ApiResponse<SubscriptionOrderDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict124, AppResponseCodes.Messages.BusinessErrors.Conflict124);
            }

            var plans = await subscriptionRepository.ListPlansAsync(cancellationToken);
            var plan = plans.FirstOrDefault(p => p.Code == quote.Value.PlanCode);
            var currentPrice = request.Cycle == BillingCycle.Monthly ? plan?.MonthlyPrice : plan?.AnnualPrice;
            if (plan is null || currentPrice != request.ExpectedAmount)
            {
                return ApiResponse<SubscriptionOrderDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict036, AppResponseCodes.Messages.BusinessErrors.Conflict036);
            }

            var order = new SubscriptionOrder
            {
                AccountId = accountId.Value,
                PlanId = plan.Id,
                PlanCode = plan.Code,
                PlanName = plan.Name,
                Cycle = request.Cycle.ToString(),
                Amount = currentPrice.Value,
                MaxCompanies = plan.MaxCompanies,
                MaxUsers = plan.MaxUsers,
                MaxMonthlyDocuments = plan.MaxMonthlyDocuments,
                AllowsApi = plan.AllowsApi,
                IdempotencyKey = request.IdempotencyKey
            };
            var saved = await subscriptionOrderRepository.CreateAsync(order, cancellationToken);

            if (await couponRepository.OrderHasCouponAsync(saved.Id, cancellationToken))
            {
                return ApiResponse<SubscriptionOrderDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict123, AppResponseCodes.Messages.BusinessErrors.Conflict123);
            }

            return RespondOrder(saved, request).WithSuccessMessage(AppResponseMessages.EndpointOperations.SubscriptionCreateOrder, AppResponseCodes.Messages.EndpointOperations.SubscriptionCreateOrder);
        }, cancellationToken);
    }

    private static ApiResponse<SubscriptionOrderDetail> RespondOrder(SubscriptionOrder order, SubscriptionOrderRequest request)
    {
        if (order.SourcePeriodId is not null || !string.Equals(order.PlanCode, request.PlanCode.Trim(), StringComparison.OrdinalIgnoreCase)
            || !string.Equals(order.Cycle, request.Cycle.ToString(), StringComparison.Ordinal)
            || order.Amount != request.ExpectedAmount)
        {
            return ApiResponse<SubscriptionOrderDetail>.Conflict(AppResponseMessages.BusinessErrors.Conflict122, AppResponseCodes.Messages.BusinessErrors.Conflict122);
        }

        return ApiResponse<SubscriptionOrderDetail>.Ok(Map(order));
    }

    private static SubscriptionOrderDetail Map(SubscriptionOrder order)
    {
        return new SubscriptionOrderDetail(order.PublicId, order.PlanCode, order.PlanName, Enum.Parse<BillingCycle>(order.Cycle), order.Amount, order.CreatedAt, order.MaxCompanies, order.MaxUsers, order.MaxMonthlyDocuments, order.AllowsApi, order.ChangeOnFinish, order.ProposedStart, order.ProposedEnd, order.ProposedCredit, order.ProposedCost, order.QuoteExpiresAt, order.ProposedPeriodPrice, order.PromoDiscount, order.CustomProposalId is not null);
    }
}