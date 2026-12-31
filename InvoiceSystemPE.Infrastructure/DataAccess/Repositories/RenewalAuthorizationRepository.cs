using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using Microsoft.EntityFrameworkCore;
using System.Data;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>Conserva autorizaciones y revocaciones de renovación por cuenta.</summary>
public sealed class RenewalAuthorizationRepository(AppDbContext db) : IRenewalAuthorizationRepository
{
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="accountId">Valor de entrada 'accountId'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<RenewalAuthorization> CurrentAsync(int accountId, CancellationToken cancellationToken = default)
    {
        return db.Set<RenewalAuthorization>().AsNoTracking().Include(x => x.PaymentCard).FirstOrDefaultAsync(x => x.AccountId == accountId && x.RevokedAt == null, cancellationToken);
    }

    /// <summary>Registra las condiciones solo si coinciden con el período, precio y tarjeta actuales.</summary>
    public async Task<RenewalAuthorization> RegisterAsync(int accountId, Guid cardId, Guid userId, string planCode, string cycle, decimal amount, string currency, string version, DateTime now, byte[] text, string fingerprint, string url, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message026);
        }

        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken) : null;
        var account = db.Database.IsSqlServer()
            ? await db.Accounts.FromSql($"SELECT * FROM [Platform].[Account] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {accountId}").SingleOrDefaultAsync(cancellationToken)
            : await db.Accounts.SingleOrDefaultAsync(x => x.Id == accountId, cancellationToken);
        var owner = await db.UserAccounts.Include(x => x.User).FirstOrDefaultAsync(x => x.AccountId == accountId && x.IsOwner && x.User.PublicId == userId && x.User.Active, cancellationToken);
        var card = await db.Set<PaymentCard>().FirstOrDefaultAsync(x => x.AccountId == accountId && x.PublicId == cardId && x.Status == PaymentCardStatus.Active && x.ProtectedCard != null, cancellationToken);
        var period = await db.Set<SubscriptionPeriod>().Include(x => x.Subscription).ThenInclude(x => x.Plan).Include(x => x.CustomProposal).ThenInclude(x => x.Request).Where(x => x.AccountId == accountId && x.Start <= now && x.End > now && !x.BlockedByPayment && x.Subscription.Status == SubscriptionStatus.Active).OrderByDescending(x => x.Start).ThenByDescending(x => x.Id).FirstOrDefaultAsync(cancellationToken);
        if (account is null || !account.Active || owner is null || card is null || period is null || !period.Subscription.Plan.Active || period.Subscription.Plan.Code != period.PlanCode || period.PlanCode != planCode || period.Cycle.ToString() != cycle || period.Currency != currency || await db.Set<RenewalAuthorization>().AnyAsync(x => x.AccountId == accountId && x.RevokedAt == null, cancellationToken))
        {
            return null;
        }

        var planPrice = period.Cycle == BillingCycle.Monthly ? period.Subscription.Plan.MonthlyPrice : period.Subscription.Plan.AnnualPrice;
        var price = period.CustomProposalId is null ? planPrice : CustomRenewalTerms.Price(period, userId);
        if (price <= 0 || amount != price)
        {
            return null;
        }

        var authorization = new RenewalAuthorization { AccountId = accountId, PaymentCardId = card.Id, SubscriptionPeriodId = period.Id, PlanCode = planCode, Cycle = period.Cycle, MaxAmount = amount, Currency = currency, TermsVersion = version, TermsTextUtf8 = text, ConditionFingerprint = fingerprint, TermsUrl = url, AcceptedBy = userId, AcceptedAt = now, PaymentCard = card };
        db.Add(authorization);
        db.Audits.Add(new AuditLog { AccountId = accountId, UserId = owner.UserId, Action = "subscription.renewal.authorize", Entity = nameof(RenewalAuthorization), EntityId = authorization.PublicId.ToString(), Date = now });
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return authorization;
    }

    /// <summary>Revoca la autorización de la cuenta y conserva el historial.</summary>
    public async Task<RenewalRevocationResult> RevokeAsync(int accountId, Guid userId, DateTime now, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message027);
        }

        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken) : null;
        var account = db.Database.IsSqlServer()
            ? await db.Accounts.FromSql($"SELECT * FROM [Platform].[Account] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {accountId}").SingleOrDefaultAsync(cancellationToken)
            : await db.Accounts.SingleOrDefaultAsync(x => x.Id == accountId, cancellationToken);
        var owner = await db.UserAccounts.Include(x => x.User).FirstOrDefaultAsync(x => x.AccountId == accountId && x.IsOwner && x.User.PublicId == userId && x.User.Active, cancellationToken);
        var authorization = await db.Set<RenewalAuthorization>().FirstOrDefaultAsync(x => x.AccountId == accountId && x.RevokedAt == null, cancellationToken);
        if (account is null || owner is null || authorization is null)
        {
            return new RenewalRevocationResult(false, false);
        }

        var pendingCharge = await db.Set<RenewalReservation>().AnyAsync(x => x.AccountId == accountId && x.RenewalAuthorizationId == authorization.Id && x.PaymentAttemptId != null
            && (x.PaymentAttempt.Status == PaymentAttemptStatus.Preparing || x.PaymentAttempt.Status == PaymentAttemptStatus.Prepared || x.PaymentAttempt.Status == PaymentAttemptStatus.UnknownResult)
            && !db.Set<VerifiedPayment>().Any(p => p.PaymentAttemptId == x.PaymentAttemptId && db.Set<SubscriptionPeriod>().Any(t => t.VerifiedPaymentId == p.Id)), cancellationToken);
        authorization.RevokedAt = now;
        authorization.RevokedBy = userId;
        db.Audits.Add(new AuditLog { AccountId = accountId, UserId = owner.UserId, Action = "subscription.renewal.revoke", Entity = nameof(RenewalAuthorization), EntityId = authorization.PublicId.ToString(), Detail = System.Text.Json.JsonSerializer.Serialize(new { pendingCharge }), Date = now });
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return new RenewalRevocationResult(true, pendingCharge);
    }
}