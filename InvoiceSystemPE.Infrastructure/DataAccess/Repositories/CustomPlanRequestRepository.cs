using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using Microsoft.EntityFrameworkCore;
using System.Data;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>Persiste solicitudes comerciales con exclusión por cuenta.</summary>
public sealed class CustomPlanRequestRepository(AppDbContext db) : ICustomPlanRequestRepository
{
    /// <summary>
    /// Crea el usuario con su propia cuenta, sin abrir una sesión.
    /// </summary>
    /// <param name="request">Datos solicitados para la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<CustomPlanRequest> RegisterAsync(CustomPlanRequest request, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message047);
        }

        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken) : null;
        var account = db.Database.IsSqlServer()
            ? await db.Accounts.FromSql($"SELECT * FROM [Platform].[Account] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {request.AccountId}").SingleOrDefaultAsync(cancellationToken)
            : await db.Accounts.SingleOrDefaultAsync(x => x.Id == request.AccountId, cancellationToken);
        if (account is null || !account.Active)
        {
            return null;
        }

        var owner = await db.UserAccounts.Include(x => x.User).FirstOrDefaultAsync(x => x.AccountId == request.AccountId && x.IsOwner && x.User.PublicId == request.RequestedBy && x.User.Active, cancellationToken);
        if (owner is null)
        {
            return null;
        }

        var existing = await db.Set<CustomPlanRequest>().AsNoTracking().FirstOrDefaultAsync(x => x.AccountId == request.AccountId && x.IdempotencyKey == request.IdempotencyKey, cancellationToken);
        if (existing is not null)
        {
            return existing;
        }

        db.Add(request);
        db.Audits.Add(new AuditLog { AccountId = request.AccountId, UserId = owner.UserId, Action = "subscription.custom-plan.request", Entity = nameof(CustomPlanRequest), EntityId = request.PublicId.ToString(), Date = request.RequestedAt });
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return request;
    }

    /// <summary>Cierra una solicitud sin propuestas aceptadas y registra la acción administrativa.</summary>
    public async Task<bool> CloseAsync(Guid requestId, Guid operatorId, string reason, DateTime now, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message048);
        }

        var accountId = await db.Set<CustomPlanRequest>().Where(x => x.PublicId == requestId).Select(x => (int?)x.AccountId).SingleOrDefaultAsync(cancellationToken);
        if (accountId is null)
        {
            return false;
        }

        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken) : null;
        var account = db.Database.IsSqlServer()
            ? await db.Accounts.FromSql($"SELECT * FROM [Platform].[Account] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {accountId.Value}").SingleOrDefaultAsync(cancellationToken)
            : await db.Accounts.SingleOrDefaultAsync(x => x.Id == accountId.Value, cancellationToken);
        var request = await db.Set<CustomPlanRequest>().SingleOrDefaultAsync(x => x.PublicId == requestId && x.AccountId == accountId.Value, cancellationToken);
        var operatorName = await db.Users.SingleOrDefaultAsync(x => x.PublicId == operatorId && x.Active && x.MfaEnabled, cancellationToken);
        var authorized = operatorName is not null && await db.Set<PlatformUserPermission>().AnyAsync(x => x.UserId == operatorName.Id && x.User.Active && x.User.MfaEnabled && x.Active && x.Code == PlatformPermissions.PaymentsConfigure && (x.ExpiresAt == null || x.ExpiresAt > DateTime.UtcNow), cancellationToken);
        if (account is null || request is null || !authorized || request.WithdrawnAt is not null || request.ClosedAt is not null
            || await db.Set<CustomPlanProposal>().AnyAsync(x => x.RequestId == request.Id && x.AcceptedAt != null, cancellationToken))
        {
            return false;
        }

        request.ClosedAt = now;
        request.ClosedBy = operatorId;
        request.ClosingReason = reason;
        db.Audits.Add(new AuditLog { AccountId = account.Id, UserId = operatorName.Id, Action = "platform.custom-plan.close", Entity = nameof(CustomPlanRequest), EntityId = requestId.ToString(), Date = now });
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return true;
    }

    /// <summary>Retira una solicitud de la cuenta si no tiene propuestas aceptadas.</summary>
    public async Task<bool> WithdrawAsync(int accountId, Guid requestId, Guid userId, DateTime now, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message049);
        }

        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken) : null;
        var account = db.Database.IsSqlServer()
            ? await db.Accounts.FromSql($"SELECT * FROM [Platform].[Account] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {accountId}").SingleOrDefaultAsync(cancellationToken)
            : await db.Accounts.SingleOrDefaultAsync(x => x.Id == accountId, cancellationToken);
        var owner = await db.UserAccounts.Include(x => x.User).FirstOrDefaultAsync(x => x.AccountId == accountId && x.IsOwner && x.User.PublicId == userId && x.User.Active, cancellationToken);
        var request = await db.Set<CustomPlanRequest>().SingleOrDefaultAsync(x => x.AccountId == accountId && x.PublicId == requestId, cancellationToken);
        if (account is not { Active: true } || owner is null || request is null || request.ClosedAt is not null || request.WithdrawnBy is not null && request.WithdrawnBy != userId)
        {
            return false;
        }

        if (request.WithdrawnAt is not null)
        {
            return true;
        }

        if (await db.Set<CustomPlanProposal>().AnyAsync(x => x.RequestId == request.Id && x.AcceptedAt != null, cancellationToken))
        {
            return false;
        }

        request.WithdrawnAt = now;
        request.WithdrawnBy = userId;
        db.Audits.Add(new AuditLog { AccountId = accountId, UserId = owner.UserId, Action = "subscription.custom-plan.withdraw", Entity = nameof(CustomPlanRequest), EntityId = requestId.ToString(), Date = now });
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return true;
    }

    /// <summary>Publica una versión de propuesta y registra auditoría.</summary>
    public async Task<CustomPlanProposal> ProposeAsync(Guid requestId, CustomPlanProposal proposal, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message050);
        }

        var accountId = await db.Set<CustomPlanRequest>().AsNoTracking().Where(x => x.PublicId == requestId).Select(x => (int?)x.AccountId).SingleOrDefaultAsync(cancellationToken);
        if (accountId is null)
        {
            return null;
        }

        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken) : null;
        var account = db.Database.IsSqlServer()
            ? await db.Accounts.FromSql($"SELECT * FROM [Platform].[Account] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {accountId.Value}").SingleOrDefaultAsync(cancellationToken)
            : await db.Accounts.SingleOrDefaultAsync(x => x.Id == accountId.Value, cancellationToken);
        var request = await db.Set<CustomPlanRequest>().SingleOrDefaultAsync(x => x.PublicId == requestId && x.AccountId == accountId.Value, cancellationToken);
        var operatorName = await db.Users.SingleOrDefaultAsync(x => x.PublicId == proposal.CreatedBy && x.Active && x.MfaEnabled, cancellationToken);
        var authorized = operatorName is not null && await db.Set<PlatformUserPermission>().AnyAsync(x => x.UserId == operatorName.Id && x.User.Active && x.User.MfaEnabled && x.Active && x.Code == PlatformPermissions.PaymentsConfigure && (x.ExpiresAt == null || x.ExpiresAt > DateTime.UtcNow), cancellationToken);
        if (account is not { Active: true } || request is null || request.WithdrawnAt is not null || request.ClosedAt is not null || !authorized || proposal.ExpiresAt <= DateTime.UtcNow
            || !await db.Plans.AnyAsync(x => x.Id == proposal.BasePlanId && x.Active && x.Code == proposal.BasePlanCode && x.Name == proposal.BasePlanName
                && (proposal.Cycle == InvoiceSystemPE.Common.Enums.BillingCycle.Monthly ? x.MonthlyPrice > 0 : x.AnnualPrice > 0), cancellationToken))
        {
            return null;
        }

        var previous = await db.Set<CustomPlanProposal>().SingleOrDefaultAsync(x => x.RequestId == request.Id && x.ReplacedAt == null, cancellationToken);
        if (previous is not null && previous.CreatedBy == proposal.CreatedBy && previous.BasePlanId == proposal.BasePlanId && previous.BasePlanCode == proposal.BasePlanCode && previous.BasePlanName == proposal.BasePlanName && previous.Price == proposal.Price && previous.RenewalPrice == proposal.RenewalPrice && previous.Currency == proposal.Currency && previous.Cycle == proposal.Cycle && previous.MaxCompanies == proposal.MaxCompanies && previous.MaxUsers == proposal.MaxUsers && previous.MaxDocuments == proposal.MaxDocuments && previous.AllowsApi == proposal.AllowsApi && previous.Terms == proposal.Terms && previous.ExpiresAt == proposal.ExpiresAt)
        {
            return previous;
        }

        if (previous?.AcceptedAt is not null)
        {
            return null;
        }

        proposal.Version = (previous?.Version ?? 0) + 1;
        if (previous is not null)
        {
            previous.ReplacedAt = proposal.CreatedAt;
            await db.SaveChangesAsync(cancellationToken);
        }

        proposal.RequestId = request.Id;
        db.Add(proposal);
        db.Audits.Add(new AuditLog { AccountId = request.AccountId, UserId = operatorName.Id, Action = "platform.custom-plan.propose", Entity = nameof(CustomPlanProposal), EntityId = proposal.PublicId.ToString(), Date = proposal.CreatedAt });
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return proposal;
    }

    /// <summary>Consulta una propuesta de la cuenta indicada.</summary>
    public Task<CustomPlanProposal> GetProposalAsync(int accountId, Guid requestId, CancellationToken cancellationToken = default)
    {
        return db.Set<CustomPlanProposal>().AsNoTracking().Include(x => x.Request).FirstOrDefaultAsync(x => x.Request.PublicId == requestId && x.Request.AccountId == accountId && x.ReplacedAt == null, cancellationToken);
    }

    /// <summary>Lista versiones de una propuesta de la cuenta mediante cursor de versión.</summary>
    public async Task<IReadOnlyList<CustomPlanProposal>> ProposalHistoryAsync(int accountId, Guid requestId, int beforeVersion, int limit, CancellationToken cancellationToken = default)
    {
        return await db.Set<CustomPlanProposal>().AsNoTracking().Where(x => x.Request.AccountId == accountId && x.Request.PublicId == requestId && (beforeVersion == 0 || x.Version < beforeVersion)).OrderByDescending(x => x.Version).Take(limit).ToListAsync(cancellationToken);
    }

    /// <summary>Acepta una propuesta vigente para la cuenta propietaria.</summary>
    public async Task<CustomPlanProposal> AcceptProposalAsync(int accountId, Guid proposalId, Guid userId, DateTime now, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message051);
        }

        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken) : null;
        var account = db.Database.IsSqlServer()
            ? await db.Accounts.FromSql($"SELECT * FROM [Platform].[Account] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {accountId}").SingleOrDefaultAsync(cancellationToken)
            : await db.Accounts.SingleOrDefaultAsync(x => x.Id == accountId, cancellationToken);
        var owner = await db.UserAccounts.Include(x => x.User).FirstOrDefaultAsync(x => x.AccountId == accountId && x.IsOwner && x.User.PublicId == userId && x.User.Active, cancellationToken);
        var proposal = await db.Set<CustomPlanProposal>().Include(x => x.Request).SingleOrDefaultAsync(x => x.PublicId == proposalId && x.Request.AccountId == accountId, cancellationToken);
        if (account is not { Active: true } || owner is null || proposal is null || proposal.Request.WithdrawnAt is not null || proposal.Request.ClosedAt is not null || proposal.ReplacedAt is not null || proposal.ExpiresAt <= now && proposal.AcceptedAt is null || proposal.AcceptedBy is not null && proposal.AcceptedBy != userId)
        {
            return null;
        }

        if (proposal.AcceptedAt is null)
        {
            proposal.AcceptedAt = now;
            proposal.AcceptedBy = userId;
            db.Audits.Add(new AuditLog { AccountId = accountId, UserId = owner.UserId, Action = "subscription.custom-plan.accept", Entity = nameof(CustomPlanProposal), EntityId = proposal.PublicId.ToString(), Date = now });
            await db.SaveChangesAsync(cancellationToken);
        }

        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return proposal;
    }

    /// <summary>Registra una orden idempotente desde una propuesta aceptada de una cuenta en prueba.</summary>
    public async Task<SubscriptionOrder> CreateOrderAsync(int accountId, Guid proposalId, Guid userId, Guid idempotencyKey, DateTime now, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message052);
        }

        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken) : null;
        var account = db.Database.IsSqlServer()
            ? await db.Accounts.FromSql($"SELECT * FROM [Platform].[Account] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {accountId}").SingleOrDefaultAsync(cancellationToken)
            : await db.Accounts.SingleOrDefaultAsync(x => x.Id == accountId, cancellationToken);
        var owner = await db.UserAccounts.Include(x => x.User).FirstOrDefaultAsync(x => x.AccountId == accountId && x.IsOwner && x.User.PublicId == userId && x.User.Active, cancellationToken);
        var proposal = await db.Set<CustomPlanProposal>().Include(x => x.Request).FirstOrDefaultAsync(x => x.PublicId == proposalId && x.Request.AccountId == accountId, cancellationToken);
        if (account is not { Active: true } || owner is null || proposal is null || proposal.Request.WithdrawnAt is not null || proposal.AcceptedBy != userId || proposal.AcceptedAt is null || proposal.ReplacedAt is not null)
        {
            return null;
        }

        var previous = await db.Set<SubscriptionOrder>().AsNoTracking().FirstOrDefaultAsync(x => x.AccountId == accountId && x.IdempotencyKey == idempotencyKey, cancellationToken);
        if (previous is not null)
        {
            return previous.CustomProposalId == proposal.Id ? previous : null;
        }

        var current = await db.Subscriptions.AsNoTracking().Include(x => x.SubscriptionPeriod).Where(x => x.AccountId == accountId && x.StartDate <= now).OrderByDescending(x => x.StartDate).ThenByDescending(x => x.Id).FirstOrDefaultAsync(cancellationToken);
        var source = current?.SubscriptionPeriod;
        var fromTest = current?.Status == InvoiceSystemPE.Common.Enums.SubscriptionStatus.Test;
        var onFinish = current?.Status == InvoiceSystemPE.Common.Enums.SubscriptionStatus.Active && source is { BlockedByPayment: false } && source.Start <= now && source.End > now && current.StartDate == source.Start && current.EndDate == source.End;
        if (proposal.ExpiresAt <= now || proposal.Price < 0 || !fromTest && !onFinish
            || onFinish && await db.Subscriptions.AnyAsync(x => x.AccountId == accountId && x.StartDate > source.Start, cancellationToken))
        {
            return null;
        }

        var order = new SubscriptionOrder { AccountId = accountId, PlanId = proposal.BasePlanId, CustomProposalId = proposal.Id, PlanCode = proposal.BasePlanCode, PlanName = proposal.BasePlanName, Cycle = proposal.Cycle.ToString(), Amount = proposal.Price, MaxCompanies = proposal.MaxCompanies, MaxUsers = proposal.MaxUsers, MaxMonthlyDocuments = proposal.MaxDocuments, AllowsApi = proposal.AllowsApi, IdempotencyKey = idempotencyKey, CreatedAt = now };
        if (onFinish)
        {
            order.SourcePeriodId = source.Id;
            order.ChangeOnFinish = true;
            order.ProposedStart = source.End;
            order.ProposedEnd = proposal.Cycle == InvoiceSystemPE.Common.Enums.BillingCycle.Monthly ? source.End.AddMonths(1) : source.End.AddYears(1);
            order.ProposedCredit = 0;
            order.ProposedCost = proposal.Price;
            order.ProposedPeriodPrice = proposal.Price;
            order.QuoteExpiresAt = proposal.ExpiresAt < source.End ? proposal.ExpiresAt : source.End;
            order.ChangeAcceptedBy = userId;
            order.ChangeAcceptedAt = proposal.AcceptedAt;
        }

        db.Add(order);
        db.Audits.Add(new AuditLog { AccountId = accountId, UserId = owner.UserId, Action = "subscription.custom-plan.ordenar", Entity = nameof(SubscriptionOrder), EntityId = order.PublicId.ToString(), Date = now });
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return order;
    }

    /// <summary>Crea una orden inmediata tras recalcular el desglose confirmado bajo bloqueo.</summary>
    public async Task<SubscriptionOrder> CreateImmediateOrderAsync(ImmediateCustomOrderRequest request, DateTime now, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message052);
        }

        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken) : null;
        var account = db.Database.IsSqlServer()
            ? await db.Accounts.FromSql($"SELECT * FROM [Platform].[Account] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {request.AccountId}").SingleOrDefaultAsync(cancellationToken)
            : await db.Accounts.SingleOrDefaultAsync(x => x.Id == request.AccountId, cancellationToken);
        var owner = await db.UserAccounts.Include(x => x.User).FirstOrDefaultAsync(x => x.AccountId == request.AccountId && x.IsOwner && x.User.PublicId == request.UserId && x.User.Active, cancellationToken);
        var proposal = await db.Set<CustomPlanProposal>().Include(x => x.Request).FirstOrDefaultAsync(x => x.PublicId == request.ProposalId && x.Request.AccountId == request.AccountId, cancellationToken);
        if (account is not { Active: true } || owner is null || proposal is null || proposal.Request.WithdrawnAt is not null || proposal.AcceptedBy != request.UserId || proposal.AcceptedAt is null || proposal.ReplacedAt is not null)
        {
            return null;
        }

        var previous = await db.Set<SubscriptionOrder>().AsNoTracking().FirstOrDefaultAsync(x => x.AccountId == request.AccountId && x.IdempotencyKey == request.IdempotencyKey, cancellationToken);
        if (previous is not null)
        {
            return previous.CustomProposalId == proposal.Id && previous.ChangeOnFinish == false && previous.ProposedStart == request.QueriedAt && previous.ProposedEnd == request.PeriodEnd && previous.ProposedPeriodPrice == request.CyclePrice && previous.ProposedCredit == request.Credit && previous.ProposedCost == request.Cost && previous.Amount == request.Amount ? previous : null;
        }

        var current = await db.Subscriptions.AsNoTracking().Include(x => x.SubscriptionPeriod).Where(x => x.AccountId == request.AccountId && x.StartDate <= now).OrderByDescending(x => x.StartDate).ThenByDescending(x => x.Id).FirstOrDefaultAsync(cancellationToken);
        var source = current?.SubscriptionPeriod;
        var calculation = CustomImprovementCalculation.Calculate(source, proposal, request.QueriedAt);
        if (current?.Status != InvoiceSystemPE.Common.Enums.SubscriptionStatus.Active || source is null || await new SubscriptionRepository(db).ObservedCreditAsync(request.AccountId, source.Id, cancellationToken) || source.End <= now || current.StartDate != source.Start || current.EndDate != source.End
            || request.QueriedAt > now || request.QueriedAt < proposal.AcceptedAt || request.ExpiresAt <= now || proposal.ExpiresAt <= now || request.ExpiresAt > source.End || request.Amount < 0
            || request.PeriodEnd != source.End || request.CyclePrice != proposal.Price || calculation is null || request.Credit != calculation.Value.Credit || request.Cost != calculation.Value.Cost || request.Amount != request.Cost - request.Credit
            || await db.Subscriptions.AnyAsync(x => x.AccountId == request.AccountId && x.StartDate > source.Start, cancellationToken))
        {
            return null;
        }

        var order = new SubscriptionOrder { AccountId = request.AccountId, PlanId = proposal.BasePlanId, CustomProposalId = proposal.Id, PlanCode = proposal.BasePlanCode, PlanName = proposal.BasePlanName, Cycle = proposal.Cycle.ToString(), Amount = request.Amount, MaxCompanies = proposal.MaxCompanies, MaxUsers = proposal.MaxUsers, MaxMonthlyDocuments = proposal.MaxDocuments, AllowsApi = proposal.AllowsApi, IdempotencyKey = request.IdempotencyKey, CreatedAt = now, SourcePeriodId = source.Id, ChangeOnFinish = false, ProposedStart = request.QueriedAt, ProposedEnd = source.End, ProposedCredit = request.Credit, ProposedCost = request.Cost, ProposedPeriodPrice = proposal.Price, QuoteExpiresAt = request.ExpiresAt < proposal.ExpiresAt ? request.ExpiresAt : proposal.ExpiresAt, ChangeAcceptedBy = request.UserId, ChangeAcceptedAt = now };
        db.Add(order);
        db.Audits.Add(new AuditLog { AccountId = request.AccountId, UserId = owner.UserId, Action = "subscription.custom-plan.immediate-ordenar", Entity = nameof(SubscriptionOrder), EntityId = order.PublicId.ToString(), Date = now });
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return order;
    }

    /// <summary>Lista solicitudes de plataforma mediante cursor descendente.</summary>
    public async Task<IReadOnlyList<CustomPlanRequest>> ListPlatformAsync(long beforeOf, int limit, CancellationToken cancellationToken = default)
    {
        return await db.Set<CustomPlanRequest>().AsNoTracking().Include(x => x.Account).Include(x => x.Proposals.Where(p => p.ReplacedAt == null)).Where(x => beforeOf == 0 || x.Id < beforeOf).OrderByDescending(x => x.Id).Take(limit).ToListAsync(cancellationToken);
    }

    /// <summary>Lista solicitudes de una cuenta mediante cursor descendente.</summary>
    public async Task<IReadOnlyList<CustomPlanRequest>> ListAsync(int accountId, long beforeOf, int limit, CancellationToken cancellationToken = default)
    {
        return await db.Set<CustomPlanRequest>().AsNoTracking().Where(x => x.AccountId == accountId && (beforeOf == 0 || x.Id < beforeOf)).OrderByDescending(x => x.Id).Take(limit).ToListAsync(cancellationToken);
    }
}