using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using Microsoft.EntityFrameworkCore;
using System.Data;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>Reserva los intentos con un índice único por orden.</summary>
public sealed class PaymentAttemptRepository(AppDbContext db, TimeProvider clock = null) : IPaymentAttemptRepository
{
    /// <summary>Consulta una orden únicamente dentro de la cuenta indicada.</summary>
    public Task<SubscriptionOrder> GetOrderAsync(int accountId, Guid publicId, CancellationToken cancellationToken = default)
    {
        return db.Set<SubscriptionOrder>().AsNoTracking().Include(x => x.CustomProposal).ThenInclude(x => x.Request).FirstOrDefaultAsync(x => x.AccountId == accountId && x.PublicId == publicId, cancellationToken);
    }

    /// <summary>Consulta el intento existente de una orden.</summary>
    public Task<PaymentAttempt> GetAsync(long orderId, CancellationToken cancellationToken = default)
    {
        return db.Set<PaymentAttempt>().FirstOrDefaultAsync(x => x.SubscriptionOrderId == orderId, cancellationToken);
    }

    /// <summary>Busca un intento por referencia confirmada por el proveedor, con su orden.</summary>
    public Task<PaymentAttempt> GetByReferenceAsync(string reference, CancellationToken cancellationToken = default)
    {
        return db.Set<PaymentAttempt>().Include(x => x.Order).FirstOrDefaultAsync(x => x.ProviderReference == reference, cancellationToken);
    }

    /// <summary>Busca el intento de una orden por su identificador público, con su orden asociada.</summary>
    public Task<PaymentAttempt> GetByPublicOrderAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        return db.Set<PaymentAttempt>().Include(x => x.Order).FirstOrDefaultAsync(x => x.Order.PublicId == orderId, cancellationToken);
    }

    /// <summary>Busca el intento Izipay de una transacción, con su orden y su sesión.</summary>
    public Task<PaymentAttempt> GetByIzipayTransactionAsync(string transaction, CancellationToken cancellationToken = default)
    {
        return db.Set<PaymentAttempt>().AsNoTracking().Include(x => x.Order).Include(x => x.IzipaySession)
            .FirstOrDefaultAsync(x => x.Method == PaymentAttemptMethod.Izipay && x.IzipaySession.Transaction == transaction, cancellationToken);
    }

    /// <summary>Vincula una referencia verificada mientras la preparación no tenga un resultado confirmado.</summary>
    public async Task<bool> LinkReconciledReferenceAsync(long attemptId, string reference, CancellationToken cancellationToken = default)
    {
        var query = db.Set<PaymentAttempt>().Where(x => x.Id == attemptId && x.Method != PaymentAttemptMethod.Izipay && (x.Status == PaymentAttemptStatus.UnknownResult || x.Status == PaymentAttemptStatus.Preparing) && x.ProviderReference == null);
        if (db.Database.IsRelational())
        {
            try
            {
                var updated = await query.ExecuteUpdateAsync(x => x.SetProperty(i => i.ProviderReference, reference).SetProperty(i => i.Status, PaymentAttemptStatus.Prepared), cancellationToken) == 1;
                var tracking = db.ChangeTracker.Entries<PaymentAttempt>().FirstOrDefault(x => x.Entity.Id == attemptId);
                if (updated && tracking is not null)
                {
                    await tracking.ReloadAsync(cancellationToken);
                }

                return updated;
            }
            catch (Microsoft.Data.SqlClient.SqlException ex) when (ex.Number is 2601 or 2627)
            {
                return false;
            }
        }

        var attempt = await query.FirstOrDefaultAsync(cancellationToken);
        if (attempt is null || await db.Set<PaymentAttempt>().AnyAsync(x => x.ProviderReference == reference, cancellationToken))
        {
            return false;
        }

        attempt.ProviderReference = reference;
        attempt.Status = PaymentAttemptStatus.Prepared;
        await db.SaveChangesAsync(cancellationToken);

        return true;
    }

    /// <summary>Reserva el intento serializando los intentos pendientes de la cuenta.</summary>
#pragma warning disable S3776
    public async Task<PaymentReservationResult> ReserveAsync(int accountId, PaymentAttempt attempt, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message035);
        }

        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken) : null;
        var account = db.Database.IsSqlServer()
            ? await db.Accounts.FromSql($"SELECT * FROM [Platform].[Account] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {accountId}").SingleOrDefaultAsync(cancellationToken)
            : await db.Accounts.SingleOrDefaultAsync(x => x.Id == accountId, cancellationToken);
        if (account is null || !account.Active)
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message036);
        }

        var currentOwner = attempt.AcceptedBy is not null && await db.UserAccounts.AnyAsync(x => x.AccountId == accountId && x.IsOwner && x.User.Active && x.User.PublicId == attempt.AcceptedBy, cancellationToken);
        if (!currentOwner)
        {
            return PaymentReservationResult.ExistsPendingOtherOrder;
        }

        var sameOrder = await db.Set<PaymentAttempt>().AnyAsync(x => x.SubscriptionOrderId == attempt.SubscriptionOrderId && x.Order.AccountId == accountId, cancellationToken);
        if (sameOrder)
        {
            return PaymentReservationResult.ExistsSameOrder;
        }

        var redemption = await db.Set<CouponRedemption>().AsNoTracking().FirstOrDefaultAsync(x => x.OrderId == attempt.SubscriptionOrderId && x.AccountId == accountId, cancellationToken);
        PromoCoupon coupon = null;
        if (redemption is not null)
        {
            coupon = db.Database.IsSqlServer()
                ? await db.Set<PromoCoupon>().FromSql($"SELECT * FROM [Platform].[PromoCoupon] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {redemption.CouponId}").AsNoTracking().SingleOrDefaultAsync(cancellationToken)
                : await db.Set<PromoCoupon>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == redemption.CouponId, cancellationToken);
        }

        var otherPending = await db.Set<PaymentAttempt>().AnyAsync(x => x.Status != PaymentAttemptStatus.ClosedWithoutPayment && x.Order.AccountId == accountId && !db.Set<VerifiedPayment>().Any(p => p.PaymentAttemptId == x.Id && db.Set<SubscriptionPeriod>().Any(period => period.VerifiedPaymentId == p.Id)), cancellationToken);
        var pendingTransfer = await db.Set<TransferVoucher>().AnyAsync(x => x.AccountId == accountId && x.ReviewPending, cancellationToken);
        var order = await db.Set<SubscriptionOrder>().AsNoTracking().Include(x => x.CustomProposal).ThenInclude(x => x.Request).FirstOrDefaultAsync(x => x.Id == attempt.SubscriptionOrderId && x.AccountId == accountId, cancellationToken);
        var subscription = await db.Subscriptions.AsNoTracking().Include(x => x.SubscriptionPeriod).Where(x => x.AccountId == accountId).OrderByDescending(x => x.StartDate).ThenByDescending(x => x.Id).FirstOrDefaultAsync(cancellationToken);
        if (order is null)
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message037);
        }

        if (order.ChangeOnFinish == false && order.SourcePeriodId is { } sourceId && await new SubscriptionRepository(db).ObservedCreditAsync(accountId, sourceId, cancellationToken))
        {
            return PaymentReservationResult.ExistsPendingOtherOrder;
        }

        var now = (clock ?? TimeProvider.System).GetUtcNow().UtcDateTime;
        if (attempt.Method == PaymentAttemptMethod.Izipay)
        {
            var session = attempt.IzipaySession;
            if (attempt.Status != PaymentAttemptStatus.Preparing || attempt.ProviderReference is not null || session is null || session.PaymentAttemptId != 0
                || !ValidIzipayIdentifier(session.Transaction, 5, 40) || !ValidIzipayIdentifier(session.OrderNumber, 5, 15) || session.ExpiresAt <= now || session.ExpiresAt > attempt.ExpiresAt)
            {
                return PaymentReservationResult.ExistsPendingOtherOrder;
            }
        }
        else if (attempt.IzipaySession is not null)
        {
            return PaymentReservationResult.ExistsPendingOtherOrder;
        }

        var plan = await db.Plans.AsNoTracking().FirstOrDefaultAsync(x => x.Id == order.PlanId && x.Active, cancellationToken);
        var price = order.Cycle == BillingCycle.Monthly.ToString() ? plan?.MonthlyPrice : plan?.AnnualPrice;
        var validInitialPlan = order.SourcePeriodId is not null || order.CustomProposalId is not null || redemption is not null
            || Enum.TryParse<BillingCycle>(order.Cycle, out var initialCycle) && Enum.IsDefined(initialCycle) && plan is not null && price == order.Amount && plan.Code == order.PlanCode;
        var validChange = order.SourcePeriodId is not null && order.ChangeAcceptedBy == attempt.AcceptedBy && order.ChangeAcceptedAt is not null && order.ChangeAcceptedAt <= now
            && attempt.AcceptedAt is not null && order.QuoteExpiresAt > now && subscription?.Status == SubscriptionStatus.Active
            && subscription.SubscriptionPeriod is { BlockedByPayment: false } period && period.Id == order.SourcePeriodId
            && subscription.StartDate == period.Start && subscription.EndDate == period.End && period.End > now
            && (order.CustomProposalId is not null ? attempt.AcceptedBy is not null && CustomOrderValidator.Matches(order, attempt.AcceptedBy.Value, now) && CustomOrderValidator.MatchesWithPeriod(order, period)
                : plan is not null && plan.Code == order.PlanCode && plan.Name == order.PlanName && price == order.ProposedPeriodPrice
                    && plan.MaxCompanies == order.MaxCompanies && plan.MaxUsers == order.MaxUsers && plan.MaxMonthlyDocuments == order.MaxMonthlyDocuments && plan.AllowsApi == order.AllowsApi);
        var validPromotion = redemption is null || order.SourcePeriodId is null && redemption.Status == CouponRedemptionStatus.Reserved
            && redemption.ReservationExpiresAt > now && attempt.ExpiresAt == redemption.ReservationExpiresAt && coupon is { Active: true }
            && (coupon.AccountId == null || coupon.AccountId == accountId) && (coupon.PlanId == null || coupon.PlanId == order.PlanId)
            && plan is not null && price == order.Amount + redemption.Discount && plan.Code == order.PlanCode
            && plan.MaxCompanies == order.MaxCompanies && plan.MaxUsers == order.MaxUsers && plan.MaxMonthlyDocuments == order.MaxMonthlyDocuments && plan.AllowsApi == order.AllowsApi;
        if (order.CustomProposalId is not null && (attempt.Method is not (PaymentAttemptMethod.Order or PaymentAttemptMethod.TokenizedCharge) || attempt.AcceptedBy is null || !CustomOrderValidator.Matches(order, attempt.AcceptedBy.Value, now) || attempt.ExpiresAt > order.CustomProposal.ExpiresAt || redemption is not null) || !validInitialPlan || !validPromotion || otherPending || pendingTransfer || subscription is null || (order.SourcePeriodId is null ? subscription.Status != SubscriptionStatus.Test : !validChange))
        {
            return PaymentReservationResult.ExistsPendingOtherOrder;
        }

        if (order.SourcePeriodId is not null || redemption is not null)
        {
            attempt.AcceptedAt = now;
        }

        db.Set<PaymentAttempt>().Add(attempt);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (attempt.Method == PaymentAttemptMethod.Izipay && ex.InnerException is Microsoft.Data.SqlClient.SqlException sql && sql.Number is 2601 or 2627)
        {
            db.Entry(attempt.IzipaySession).State = EntityState.Detached;
            db.Entry(attempt).State = EntityState.Detached;
            return PaymentReservationResult.ExistsPendingOtherOrder;
        }

        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return PaymentReservationResult.Created;
    }

    /// <summary>Finaliza una sesión Izipay reservada sin guardar el token ni sobrescribir un resultado anterior.</summary>
    public async Task<bool> FinishIzipaySessionAsync(long attemptId, string transaction, bool receivedSession, CancellationToken cancellationToken = default)
    {
        if (!ValidIzipayIdentifier(transaction, 5, 40))
        {
            return false;
        }

        var query = db.Set<PaymentAttempt>().Where(x => x.Id == attemptId && x.Method == PaymentAttemptMethod.Izipay && x.Status == PaymentAttemptStatus.Preparing && x.IzipaySession.Transaction == transaction);
        var status = receivedSession ? PaymentAttemptStatus.Prepared : PaymentAttemptStatus.UnknownResult;
        if (db.Database.IsRelational())
        {
            var updated = await query.ExecuteUpdateAsync(x => x.SetProperty(i => i.Status, status), cancellationToken) == 1;
            var tracking = db.ChangeTracker.Entries<PaymentAttempt>().FirstOrDefault(x => x.Entity.Id == attemptId);
            if (tracking is not null)
            {
                await tracking.ReloadAsync(cancellationToken);
            }

            return updated;
        }

        var attempt = await query.SingleOrDefaultAsync(cancellationToken);
        if (attempt is null)
        {
            return false;
        }

        attempt.Status = status;
        await db.SaveChangesAsync(cancellationToken);

        return true;
    }

    /// <summary>Finaliza la preparación sin sobrescribir una referencia ya recuperada por otra solicitud.</summary>
    public async Task<PaymentAttempt> FinishPreparationAsync(long attemptId, string reference, CancellationToken cancellationToken = default)
    {
        var query = db.Set<PaymentAttempt>().Where(x => x.Id == attemptId && x.Method != PaymentAttemptMethod.Izipay && x.Status == PaymentAttemptStatus.Preparing && x.ProviderReference == null);
        var status = reference is null ? PaymentAttemptStatus.UnknownResult : PaymentAttemptStatus.Prepared;
        if (db.Database.IsRelational())
        {
            try
            {
                await query.ExecuteUpdateAsync(x => x.SetProperty(i => i.ProviderReference, reference).SetProperty(i => i.Status, status), cancellationToken);
            }
            catch (Microsoft.Data.SqlClient.SqlException ex) when (ex.Number is 2601 or 2627)
            {
                await query.ExecuteUpdateAsync(x => x.SetProperty(i => i.Status, PaymentAttemptStatus.UnknownResult), cancellationToken);
            }
        }
        else
        {
            var current = await query.FirstOrDefaultAsync(cancellationToken);
            if (current is not null)
            {
                if (reference is not null && await db.Set<PaymentAttempt>().AnyAsync(x => x.Id != attemptId && x.ProviderReference == reference, cancellationToken))
                {
                    reference = null;
                    status = PaymentAttemptStatus.UnknownResult;
                }

                current.ProviderReference = reference;
                current.Status = status;
                await db.SaveChangesAsync(cancellationToken);
            }
        }

        var tracking = db.ChangeTracker.Entries<PaymentAttempt>().FirstOrDefault(x => x.Entity.Id == attemptId);
        if (tracking is not null)
        {
            await tracking.ReloadAsync(cancellationToken);
        }

        return await db.Set<PaymentAttempt>().FirstOrDefaultAsync(x => x.Id == attemptId, cancellationToken)
            ?? throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message038);
    }
    private static bool ValidIzipayIdentifier(string value, int min, int max)
    {
        return value is not null && value.Length >= min && value.Length <= max && value.All(char.IsAsciiLetterOrDigit);
    }

    /// <summary>
    /// Pasa un intento en <c>Preparando</c> (sin referencia) a <c>RequiresAuthentication</c> y guarda la huella del token y
    /// del dispositivo. Devuelve falso si el intento ya cambió.
    /// </summary>
    public async Task<bool> MarkRequiresAuthenticationAsync(long attemptId, string fingerprint, CancellationToken cancellationToken = default)
    {
        if (fingerprint is not { Length: 64 })
        {
            return false;
        }

        var query = db.Set<PaymentAttempt>().Where(x => x.Id == attemptId && x.Method == PaymentAttemptMethod.TokenizedCharge && x.Status == PaymentAttemptStatus.Preparing && x.ProviderReference == null);
        if (db.Database.IsRelational())
        {
            return await query.ExecuteUpdateAsync(x => x.SetProperty(i => i.Status, PaymentAttemptStatus.RequiresAuthentication).SetProperty(i => i.AuthenticationFingerprint, fingerprint), cancellationToken) == 1;
        }

        var attempt = await query.FirstOrDefaultAsync(cancellationToken);
        if (attempt is null)
        {
            return false;
        }

        attempt.Status = PaymentAttemptStatus.RequiresAuthentication;
        attempt.AuthenticationFingerprint = fingerprint;
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    /// <summary>
    /// Toma la única continuación 3DS permitida: pasa el intento de <c>RequiresAuthentication</c> a <c>Preparando</c> solo
    /// si la huella coincide y la cuenta, la empresa, el titular y el vencimiento siguen vigentes bajo bloqueo.
    /// </summary>
#pragma warning disable S3776
    public async Task<bool> TakeAuthenticationContinuationAsync(int accountId, int companyId, Guid userPublicId, long attemptId, string fingerprint, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        if (fingerprint is not { Length: 64 } || accountId <= 0 || companyId <= 0 || userPublicId == Guid.Empty)
        {
            return false;
        }

        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message039);
        }

        // El bloqueo de cuenta serializa la toma con las operaciones que cambian accesos, pagos y órdenes.
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken) : null;
        var activeAccount = db.Database.IsSqlServer()
            ? await db.Accounts.FromSql($"SELECT * FROM [Platform].[Account] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {accountId}").AsNoTracking().AnyAsync(x => x.Active, cancellationToken)
            : await db.Accounts.AsNoTracking().AnyAsync(x => x.Id == accountId && x.Active, cancellationToken);
        var activeCompany = await db.Companies.IgnoreQueryFilters().AsNoTracking().AnyAsync(x => x.Id == companyId && x.AccountId == accountId && x.Active, cancellationToken);
        var currentOwner = await db.UserAccounts.AsNoTracking().AnyAsync(x => x.AccountId == accountId && x.IsOwner && x.User.Active && x.User.PublicId == userPublicId, cancellationToken);
        if (!activeAccount || !activeCompany || !currentOwner)
        {
            return false;
        }

        // También se bloquea el intento antes de leer la hora: puede estar ocupado por una actualización concurrente.
        if (db.Database.IsSqlServer())
        {
            await db.Set<PaymentAttempt>().FromSql($"SELECT * FROM [Platform].[PaymentAttempt] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {attemptId}")
                .AsNoTracking().SingleOrDefaultAsync(cancellationToken);
        }
        // Se obtiene la hora después de esperar el bloqueo, para no aceptar un intento vencido durante la espera.
        var now = (clock ?? TimeProvider.System).GetUtcNow().UtcDateTime;
        var query = db.Set<PaymentAttempt>().Where(x => x.Id == attemptId && x.Order.AccountId == accountId && x.AcceptedBy == userPublicId
            && x.Method == PaymentAttemptMethod.TokenizedCharge && x.Status == PaymentAttemptStatus.RequiresAuthentication
            && x.ProviderReference == null && x.AuthenticationFingerprint == fingerprint && x.ExpiresAt > now
            && (x.Order.SourcePeriodId == null || x.Order.QuoteExpiresAt > now)
            && (x.Order.CustomProposalId == null || x.Order.CustomProposal.ExpiresAt > now));
        bool updated;
        if (db.Database.IsRelational())
        {
            updated = await query.ExecuteUpdateAsync(x => x.SetProperty(i => i.Status, PaymentAttemptStatus.Preparing), cancellationToken) == 1;
        }
        else
        {
            var attempt = await query.FirstOrDefaultAsync(cancellationToken);
            if (attempt is null)
            {
                return false;
            }

            attempt.Status = PaymentAttemptStatus.Preparing;
            await db.SaveChangesAsync(cancellationToken);
            updated = true;
        }

        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return updated;
    }
    /// <summary>
    /// Cierra sin cobro el intento de una orden, bajo bloqueo de la cuenta y en la misma transacción que su auditoría,
    /// solo si no tiene pago verificado y venció su última posibilidad de cobro (orden o sesión) más la gracia indicada.
    /// </summary>
    public async Task<AttemptClosingResult> CloseWithoutPaymentAsync(Guid orderId, Guid operatorId, string reason, TimeSpan grace, DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message040);
        }

        var accountId = await db.Set<SubscriptionOrder>().AsNoTracking().Where(x => x.PublicId == orderId).Select(x => (int?)x.AccountId).FirstOrDefaultAsync(cancellationToken);
        if (accountId is null)
        {
            return AttemptClosingResult.NotFound;
        }

        // El mismo bloqueo de cuenta que usan reservas, pagos y vouchers: nada puede reservar o aplicar en paralelo.
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken) : null;
        if (db.Database.IsSqlServer())
        {
            await db.Accounts.FromSql($"SELECT * FROM [Platform].[Account] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {accountId.Value}").AsNoTracking().SingleOrDefaultAsync(cancellationToken);
        }

        var operatorName = await db.Users.AsNoTracking().Where(x => x.PublicId == operatorId && x.Active && x.MfaEnabled).Select(x => (int?)x.Id).FirstOrDefaultAsync(cancellationToken);
        if (operatorName is null)
        {
            return AttemptClosingResult.ValidNotOperator;
        }

        var attempt = await db.Set<PaymentAttempt>().Include(x => x.IzipaySession).Include(x => x.Order).FirstOrDefaultAsync(x => x.Order.PublicId == orderId, cancellationToken);
        if (attempt is null)
        {
            return AttemptClosingResult.NotFound;
        }

        if (attempt.Status is not (PaymentAttemptStatus.Preparing or PaymentAttemptStatus.Prepared or PaymentAttemptStatus.UnknownResult or PaymentAttemptStatus.RequiresAuthentication))
        {
            return AttemptClosingResult.AllowedNotStatus;
        }

        if (await db.Set<VerifiedPayment>().AnyAsync(x => x.PaymentAttemptId == attempt.Id, cancellationToken))
        {
            return AttemptClosingResult.HasPayment;
        }

        var possibleLastCharge = attempt.IzipaySession is { } session && session.ExpiresAt > attempt.ExpiresAt ? session.ExpiresAt : attempt.ExpiresAt;
        if (possibleLastCharge + grace > nowUtc)
        {
            return AttemptClosingResult.NotExpired;
        }

        var previous = attempt.Status;
        attempt.Status = PaymentAttemptStatus.ClosedWithoutPayment;
        db.Audits.Add(new AuditLog
        {
            AccountId = accountId,
            UserId = operatorName,
            Action = Common.Security.AuditActions.ClosedAttemptWithoutPayment,
            Entity = nameof(PaymentAttempt),
            EntityId = attempt.PublicId.ToString(),
            Date = nowUtc,
            Detail = System.Text.Json.JsonSerializer.Serialize(new { Method = attempt.Method.ToString(), Previous = previous.ToString(), Reason = reason })
        });
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return AttemptClosingResult.Closed;
    }
}