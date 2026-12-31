using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Subscriptions;

/// <summary>Valida y almacena evidencia de transferencia sin considerar el pago como confirmado.</summary>
[SuppressMessage("SonarAnalyzer.CSharp", "S107", Justification = "Constructor receives cohesive authentication dependencies through dependency injection.")]
public sealed class TransferVoucherService(ICompanyRepository companyRepository, ISecurityRepository securityRepository, IPaymentAttemptRepository paymentAttemptRepository, ITransferVoucherRepository transferVoucherRepository, ICouponRepository couponRepository, IPlanQuoteService quotes, ISubscriptionOrderService orders, IFileScanner scanner, TransferOptions options, CheckoutOptions checkoutOptions, TimeProvider clock) : ITransferVoucherService
{
    private static readonly System.Text.Json.JsonSerializerOptions JsonOptions = new(System.Text.Json.JsonSerializerDefaults.Web);

    /// <summary>Valida y lee de forma limitada la carga antes de registrar el voucher.</summary>
    public async Task<ApiResponse<DetailVoucher>> RegisterLoadAsync(int companyId, Guid userPublicId, Guid orderId, VoucherLoad load, CancellationToken cancellationToken = default)
    {
        if (!options.Enabled || options.MaxBytesVoucher <= 0)
        {
            return ApiResponse<DetailVoucher>.Conflict(AppResponseMessages.HttpErrors.Message003, AppResponseCodes.Messages.HttpErrors.Message003);
        }

        if (load?.Content is null || load.Length <= 0 || load.Length > options.MaxBytesVoucher || load.JsonTerms is null || load.JsonTerms.Length > 8192)
        {
            return new ApiResponse<DetailVoucher>(false, null, AppResponseMessages.HttpErrors.Message004, "400", messageCode: AppResponseCodes.Messages.HttpErrors.Message004);
        }

        if (load.DestinationId == Guid.Empty)
        {
            return ApiResponse<DetailVoucher>.Invalid("destinationId", AppResponseMessages.ControllerValidation.Message002, AppResponseCodes.Messages.ControllerValidation.Message002);
        }

        CheckoutTerms terms;
        try
        {
            terms = System.Text.Json.JsonSerializer.Deserialize<CheckoutTerms>(load.JsonTerms, JsonOptions);
        }
        catch (System.Text.Json.JsonException)
        {
            return new ApiResponse<DetailVoucher>(false, null, AppResponseMessages.HttpErrors.Message005, "400", messageCode: AppResponseCodes.Messages.HttpErrors.Message005);
        }

        await using var memory = new MemoryStream();
        var buffer = new byte[81920];
        int readItems;
        while ((readItems = await load.Content.ReadAsync(buffer, cancellationToken)) > 0)
        {
            if (memory.Length + readItems > options.MaxBytesVoucher)
            {
                return new ApiResponse<DetailVoucher>(false, null, AppResponseMessages.HttpErrors.Message006, "400", messageCode: AppResponseCodes.Messages.HttpErrors.Message006);
            }

            await memory.WriteAsync(buffer.AsMemory(0, readItems), cancellationToken);
        }

        return await RegisterAsync(companyId, userPublicId, orderId, load.DestinationId, load.AcceptsTerms, terms, memory.ToArray(), cancellationToken);
    }

    /// <summary>Registra un voucher para una orden de la cuenta del propietario.</summary>
#pragma warning disable S3776
    public async Task<ApiResponse<DetailVoucher>> RegisterAsync(int companyId, Guid userPublicId, Guid orderId, Guid destinationId, bool acceptsTerms, CheckoutTerms terms, byte[] content, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (!options.Enabled || options.MaxBytesVoucher <= 0)
        {
            return ApiResponse<DetailVoucher>.Conflict(AppResponseMessages.BusinessErrors.Conflict173, AppResponseCodes.Messages.BusinessErrors.Conflict173);
        }

        if (destinationId == Guid.Empty)
        {
            return ApiResponse<DetailVoucher>.Invalid("destinationId", AppResponseMessages.BusinessErrors.Validation129, AppResponseCodes.Messages.BusinessErrors.Validation129);
        }

        if (content is null || content.Length == 0 || content.Length > options.MaxBytesVoucher)
        {
            return ApiResponse<DetailVoucher>.Invalid("file", AppResponseMessages.BusinessErrors.Validation130, AppResponseCodes.Messages.BusinessErrors.Validation130);
        }

        var type = ImageType(content);
        if (type is null)
        {
            return ApiResponse<DetailVoucher>.Invalid("file", AppResponseMessages.BusinessErrors.Validation131, AppResponseCodes.Messages.BusinessErrors.Validation131);
        }

        var account = await OwnAccountAsync(companyId, userPublicId, cancellationToken);
        if (account is null)
        {
            return ApiResponse<DetailVoucher>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden058, AppResponseCodes.Messages.BusinessErrors.Forbidden058);
        }

        var order = await paymentAttemptRepository.GetOrderAsync(account.Value, orderId, cancellationToken);
        if (order is null)
        {
            return ApiResponse<DetailVoucher>.NotFound(AppResponseMessages.BusinessErrors.NotFound018, AppResponseCodes.Messages.BusinessErrors.NotFound018);
        }

        if (order.CustomProposalId is not null && !CustomOrderValidator.Matches(order, userPublicId, clock.GetUtcNow().UtcDateTime))
        {
            return ApiResponse<DetailVoucher>.Conflict(AppResponseMessages.BusinessErrors.Conflict030, AppResponseCodes.Messages.BusinessErrors.Conflict030);
        }

        var couponReservation = await couponRepository.GetReservationAsync(account.Value, order.Id, cancellationToken);
        if (!acceptsTerms || terms is null || !string.Equals(terms.PlanCode, order.PlanCode, StringComparison.Ordinal)
            || !string.Equals(terms.Cycle.ToString(), order.Cycle, StringComparison.Ordinal) || terms.Amount != order.Amount
            || terms.MaxCompanies != order.MaxCompanies || terms.MaxUsers != order.MaxUsers
            || terms.MaxMonthlyDocuments != order.MaxMonthlyDocuments || terms.AllowsApi != order.AllowsApi
            || !CouponConditionValidator.Matches(order, couponReservation, terms.Coupon))
        {
            return ApiResponse<DetailVoucher>.Conflict(AppResponseMessages.BusinessErrors.Conflict174, AppResponseCodes.Messages.BusinessErrors.Conflict174);
        }

        var hash = Convert.ToHexString(SHA256.HashData(content));
        var existing = await transferVoucherRepository.GetAsync(account.Value, order.Id, cancellationToken);
        if (existing is not null)
        {
            if (existing.HashSha256 == hash && existing.TransferDestination?.PublicId == destinationId)
            {
                return ApiResponse<DetailVoucher>.Ok(Map(existing), AppResponseMessages.EndpointOperations.SubscriptionRegisterVoucher, AppResponseCodes.Messages.EndpointOperations.SubscriptionRegisterVoucher);
            }

            var message = existing.Approved == false && !existing.ReviewPending
                ? AppResponseMessages.CompanyAndVoucher.VoucherRejected
                : AppResponseMessages.CompanyAndVoucher.VoucherAlreadyExists;
            return ApiResponse<DetailVoucher>.Conflict(message, existing.Approved == false && !existing.ReviewPending
                ? AppResponseCodes.Messages.CompanyAndVoucher.VoucherRejected
                : AppResponseCodes.Messages.CompanyAndVoucher.VoucherAlreadyExists);
        }

        var destination = await transferVoucherRepository.GetDestinationAsync(destinationId, cancellationToken);
        if (destination is null)
        {
            return ApiResponse<DetailVoucher>.Conflict(AppResponseMessages.BusinessErrors.Conflict175, AppResponseCodes.Messages.BusinessErrors.Conflict175);
        }

        var now = clock.GetUtcNow().UtcDateTime;
        var expires = OrderExpiration(order, couponReservation, checkoutOptions.ValidityMinutes);
        if (checkoutOptions.ValidityMinutes <= 0 || expires is null || expires <= now || order.Amount <= 0)
        {
            return ApiResponse<DetailVoucher>.Conflict(AppResponseMessages.BusinessErrors.Conflict033, AppResponseCodes.Messages.BusinessErrors.Conflict033);
        }

        if (couponReservation is not null && (couponReservation.Status != CouponRedemptionStatus.Reserved || !couponReservation.Coupon.Active))
        {
            return ApiResponse<DetailVoucher>.Conflict(AppResponseMessages.BusinessErrors.Conflict034, AppResponseCodes.Messages.BusinessErrors.Conflict034);
        }

        if (order.SourcePeriodId is not null)
        {
            if (order.ChangeAcceptedBy != userPublicId || order.ChangeAcceptedAt is null)
            {
                return ApiResponse<DetailVoucher>.Conflict(AppResponseMessages.BusinessErrors.Conflict035, AppResponseCodes.Messages.BusinessErrors.Conflict035);
            }

            var detail = new SubscriptionOrderDetail(order.PublicId, order.PlanCode, order.PlanName, terms.Cycle, order.Amount, order.CreatedAt, order.MaxCompanies, order.MaxUsers, order.MaxMonthlyDocuments, order.AllowsApi, order.ChangeOnFinish, order.ProposedStart, order.ProposedEnd, order.ProposedCredit, order.ProposedCost, order.QuoteExpiresAt, order.ProposedPeriodPrice, order.PromoDiscount, order.CustomProposalId is not null);
            var current = await orders.AcceptChangeAsync(companyId, userPublicId, orderId, new ChangeAcceptanceRequest(true, detail), cancellationToken);
            if (!current.Status)
            {
                return ApiResponse<DetailVoucher>.Conflict(current.Message, current.MessageCode);
            }
        }
        else if (order.CustomProposalId is null)
        {
            var quote = await quotes.QueryAsync(companyId, userPublicId, new PlanQuoteRequest(order.PlanCode, terms.Cycle), cancellationToken);
            if (!quote.Status || quote.Value.ReferentialAmount != order.Amount + (couponReservation?.Discount ?? 0))
            {
                return ApiResponse<DetailVoucher>.Conflict(AppResponseMessages.BusinessErrors.Conflict053, AppResponseCodes.Messages.BusinessErrors.Conflict053);
            }
        }

        var scan = await scanner.ScanAsync(content, cancellationToken);
        if (scan == FileScanResult.DetectedThreat)
        {
            return ApiResponse<DetailVoucher>.Invalid("file", AppResponseMessages.BusinessErrors.Validation132, AppResponseCodes.Messages.BusinessErrors.Validation132);
        }

        if (scan != FileScanResult.WithoutDetections)
        {
            return ApiResponse<DetailVoucher>.Conflict(AppResponseMessages.BusinessErrors.Conflict176, AppResponseCodes.Messages.BusinessErrors.Conflict176);
        }

        var id = Guid.NewGuid();
        var voucher = new TransferVoucher { PublicId = id, AccountId = account.Value, SubscriptionOrderId = order.Id, TransferDestinationId = destination.Value, Path = $"transferencias/{id:N}", HashSha256 = hash, ContentType = type, Size = content.Length, SentBy = userPublicId };
        var registered = await transferVoucherRepository.RegisterAsync(voucher, content, cancellationToken);

        if (registered is null)
        {
            return ApiResponse<DetailVoucher>.Conflict(AppResponseMessages.BusinessErrors.Conflict177, AppResponseCodes.Messages.BusinessErrors.Conflict177);
        }

        var saved = await transferVoucherRepository.GetAsync(account.Value, order.Id, cancellationToken);
        return ApiResponse<DetailVoucher>.Ok(Map(saved ?? registered, destinationId), AppResponseMessages.EndpointOperations.SubscriptionRegisterVoucher, AppResponseCodes.Messages.EndpointOperations.SubscriptionRegisterVoucher);
    }

    /// <summary>Consulta el intento ya reservado para una orden de la cuenta.</summary>
    public async Task<ApiResponse<DetailVoucher>> GetAsync(int companyId, Guid userPublicId, Guid orderId, CancellationToken cancellationToken = default)
    {
        var account = await OwnAccountAsync(companyId, userPublicId, cancellationToken);
        if (account is null)
        {
            return ApiResponse<DetailVoucher>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden059, AppResponseCodes.Messages.BusinessErrors.Forbidden059);
        }

        var order = await paymentAttemptRepository.GetOrderAsync(account.Value, orderId, cancellationToken);
        var voucher = order is null ? null : await transferVoucherRepository.GetAsync(account.Value, order.Id, cancellationToken);

        return voucher is null ? ApiResponse<DetailVoucher>.NotFound(AppResponseMessages.BusinessErrors.NotFound040, AppResponseCodes.Messages.BusinessErrors.NotFound040) : ApiResponse<DetailVoucher>.Ok(Map(voucher), AppResponseMessages.EndpointOperations.SubscriptionGetVoucher, AppResponseCodes.Messages.EndpointOperations.SubscriptionGetVoucher);
    }

    private async Task<int?> OwnAccountAsync(int companyId, Guid userPublicId, CancellationToken cancellationToken)
    {
        return await companyRepository.IsOwnerAsync(companyId, userPublicId, cancellationToken) ? await securityRepository.CompanyAccountAsync(companyId, cancellationToken) : null;
    }

    private static DetailVoucher Map(TransferVoucher voucher, Guid? destinationId = null)
    {
        return new DetailVoucher(voucher.PublicId, voucher.ReviewPending, voucher.CreatedAt, voucher.Approved, voucher.ResolvedAt, voucher.ResolutionReason, voucher.TransferDestination?.PublicId ?? destinationId, voucher.TransferDestination?.Active);
    }

    private static string ImageType(byte[] content)
    {
        ReadOnlySpan<byte> png = [137, 80, 78, 71, 13, 10, 26, 10];
        ReadOnlySpan<byte> jpeg = [255, 216, 255];
        if (content.AsSpan().StartsWith(png))
        {
            return "image/png";
        }

        return content.AsSpan().StartsWith(jpeg) ? "image/jpeg" : null;
    }

    /// <summary>
    /// Hasta cuándo se puede pagar la orden: la reserva del cupón, la cotización (cambio de plan) o, si no, los minutos
    /// de vigencia desde que se creó.
    /// </summary>
    /// <param name="order">Orden de contratación.</param>
    /// <param name="couponReservation">Reserva del cupón aplicado (puede ser null).</param>
    /// <param name="validityMinutes">Minutos de vigencia de una orden nueva.</param>
    /// <returns>La fecha UTC de vencimiento, o null si no tiene.</returns>
    private static DateTime? OrderExpiration(SubscriptionOrder order, CouponRedemption couponReservation, int validityMinutes)
    {
        if (couponReservation is not null)
        {
            return couponReservation.ReservationExpiresAt;
        }

        if (order.SourcePeriodId is null)
        {
            var expiration = order.CreatedAt.AddMinutes(validityMinutes);
            return order.CustomProposal is { } proposal && proposal.ExpiresAt < expiration ? proposal.ExpiresAt : expiration;
        }

        return order.QuoteExpiresAt;
    }
}