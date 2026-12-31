using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>Persiste reservas y referencias protegidas de tarjetas por cuenta.</summary>
public sealed class PaymentCardRepository(AppDbContext db) : IPaymentCardRepository
{
    /// <summary>Reserva una clave por cuenta antes de llamar a la pasarela.</summary>
    public async Task<(PaymentCard Card, bool Created)> ReserveAsync(PaymentCard card, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message053);
        }

        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken) : null;
        var account = db.Database.IsSqlServer()
            ? await db.Accounts.FromSql($"SELECT * FROM [Platform].[Account] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {card.AccountId}").SingleOrDefaultAsync(cancellationToken)
            : await db.Accounts.SingleOrDefaultAsync(x => x.Id == card.AccountId, cancellationToken);
        if (account is null || !account.Active)
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message054);
        }

        var existing = await db.Set<PaymentCard>().AsNoTracking().FirstOrDefaultAsync(x => x.AccountId == card.AccountId && x.IdempotencyKey == card.IdempotencyKey, cancellationToken);
        if (existing is not null)
        {
            return (existing, false);
        }

        db.Add(card);
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return (card, true);
    }

    /// <summary>Conserva cifrada la referencia de cliente antes de crear la tarjeta.</summary>
    public async Task<bool> SaveCustomerAsync(long id, string protectedCustomer, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational())
        {
            return await db.Set<PaymentCard>().Where(x => x.Id == id && x.Status == PaymentCardStatus.Preparing && x.ProtectedCustomer == null)
                .ExecuteUpdateAsync(x => x.SetProperty(t => t.ProtectedCustomer, protectedCustomer), cancellationToken) == 1;
        }

        var card = await db.Set<PaymentCard>().FirstOrDefaultAsync(x => x.Id == id && x.Status == PaymentCardStatus.Preparing && x.ProtectedCustomer == null, cancellationToken);
        if (card is null)
        {
            return false;
        }

        card.ProtectedCustomer = protectedCustomer;
        await db.SaveChangesAsync(cancellationToken);

        return true;
    }

    /// <summary>Activa la referencia confirmada si la reserva sigue pendiente.</summary>
    public async Task<bool> ActivateAsync(long id, string protectedCard, string brand, string lastFour, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational())
        {
            return await db.Set<PaymentCard>().Where(x => x.Id == id && x.Status == PaymentCardStatus.Preparing && x.ProtectedCustomer != null)
                .ExecuteUpdateAsync(x => x.SetProperty(t => t.ProtectedCard, protectedCard).SetProperty(t => t.Brand, brand)
                    .SetProperty(t => t.LastFour, lastFour).SetProperty(t => t.Status, PaymentCardStatus.Active), cancellationToken) == 1;
        }

        var card = await db.Set<PaymentCard>().FirstOrDefaultAsync(x => x.Id == id && x.Status == PaymentCardStatus.Preparing && x.ProtectedCustomer != null, cancellationToken);
        if (card is null)
        {
            return false;
        }

        card.ProtectedCard = protectedCard;
        card.Brand = brand;
        card.LastFour = lastFour;
        card.Status = PaymentCardStatus.Active;
        await db.SaveChangesAsync(cancellationToken);

        return true;
    }

    /// <summary>Marca el resultado incierto para impedir nuevos intentos automáticos.</summary>
    public async Task MarkUnknownAsync(long id, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational())
        {
            await db.Set<PaymentCard>().Where(x => x.Id == id && x.Status == PaymentCardStatus.Preparing)
                .ExecuteUpdateAsync(x => x.SetProperty(t => t.Status, PaymentCardStatus.UnknownResult), cancellationToken);
            return;
        }

        var card = await db.Set<PaymentCard>().FirstOrDefaultAsync(x => x.Id == id && x.Status == PaymentCardStatus.Preparing, cancellationToken);
        if (card is not null)
        {
            card.Status = PaymentCardStatus.UnknownResult;
            await db.SaveChangesAsync(cancellationToken);
        }
    }

    /// <summary>Lista únicamente las tarjetas de la cuenta indicada.</summary>
    public async Task<IReadOnlyList<PaymentCard>> ListAsync(int accountId, CancellationToken cancellationToken = default)
    {
        return await db.Set<PaymentCard>().AsNoTracking().Where(x => x.AccountId == accountId).OrderByDescending(x => x.Id).ToListAsync(cancellationToken);
    }

    /// <summary>Obtiene únicamente la evidencia de aceptación de una tarjeta de la cuenta.</summary>
    public Task<PaymentCard> GetTermsAsync(int accountId, Guid cardId, CancellationToken cancellationToken = default)
    {
        return db.Set<PaymentCard>().AsNoTracking().Where(x => x.AccountId == accountId && x.PublicId == cardId)
            .Select(x => new PaymentCard { TermsVersion = x.TermsVersion, TermsUrl = x.TermsUrl, TermsTextUtf8 = x.TermsTextUtf8, ConditionFingerprint = x.ConditionFingerprint, AcceptedAt = x.AcceptedAt })
            .SingleOrDefaultAsync(cancellationToken);
    }

    /// <summary>Deshabilita localmente una tarjeta activa sin afirmar que el proveedor la eliminó.</summary>
    public async Task<bool> DisableAsync(int accountId, Guid cardId, DateTime date, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message055);
        }

        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken) : null;
        var account = db.Database.IsSqlServer()
            ? await db.Accounts.FromSql($"SELECT * FROM [Platform].[Account] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {accountId}").SingleOrDefaultAsync(cancellationToken)
            : await db.Accounts.SingleOrDefaultAsync(x => x.Id == accountId, cancellationToken);
        if (account is null || await db.Set<RenewalAuthorization>().AnyAsync(x => x.AccountId == accountId && x.PaymentCard.PublicId == cardId && x.RevokedAt == null, cancellationToken))
        {
            return false;
        }

        var query = db.Set<PaymentCard>().Where(x => x.AccountId == accountId && x.PublicId == cardId && x.Status == PaymentCardStatus.Active);
        if (db.Database.IsRelational())
        {
            var updated = await query.ExecuteUpdateAsync(x => x.SetProperty(t => t.Status, PaymentCardStatus.Withdrawn).SetProperty(t => t.WithdrawnAt, date), cancellationToken) == 1;
            await transaction.CommitAsync(cancellationToken);
            return updated;
        }

        var card = await query.FirstOrDefaultAsync(cancellationToken);
        if (card is null)
        {
            return false;
        }

        card.Status = PaymentCardStatus.Withdrawn;
        card.WithdrawnAt = date;
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    /// <summary>Reserva un único intento externo para una tarjeta localmente deshabilitada.</summary>
    public async Task<bool> ReserveDeletionAsync(int accountId, Guid cardId, DateTime date, CancellationToken cancellationToken = default)
    {
        var query = db.Set<PaymentCard>().Where(x => x.AccountId == accountId && x.PublicId == cardId && x.Status == PaymentCardStatus.Withdrawn && x.RequestedDeletionAt == null && x.ProtectedCard != null);
        if (db.Database.IsRelational())
        {
            return await query.ExecuteUpdateAsync(x => x.SetProperty(t => t.RequestedDeletionAt, date), cancellationToken) == 1;
        }

        var card = await query.FirstOrDefaultAsync(cancellationToken);
        if (card is null)
        {
            return false;
        }

        card.RequestedDeletionAt = date;
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    /// <summary>Registra la confirmación recibida y elimina la referencia de tarjeta almacenada.</summary>
    public async Task<bool> ConfirmDeletionAsync(int accountId, Guid cardId, DateTime date, CancellationToken cancellationToken = default)
    {
        var query = db.Set<PaymentCard>().Where(x => x.AccountId == accountId && x.PublicId == cardId && x.Status == PaymentCardStatus.Withdrawn && x.RequestedDeletionAt != null && x.ConfirmedDeletionAt == null);
        if (db.Database.IsRelational())
        {
            return await query.ExecuteUpdateAsync(x => x.SetProperty(t => t.ConfirmedDeletionAt, date).SetProperty(t => t.ProtectedCard, (string)null), cancellationToken) == 1;
        }

        var card = await query.FirstOrDefaultAsync(cancellationToken);
        if (card is null)
        {
            return false;
        }

        card.ConfirmedDeletionAt = date;
        card.ProtectedCard = null;
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    /// <summary>Obtiene un registro con resultado incierto para revisión interna.</summary>
    public Task<PaymentCard> GetPendingAsync(Guid cardId, CancellationToken cancellationToken = default)
    {
        return db.Set<PaymentCard>().AsNoTracking().FirstOrDefaultAsync(x => x.PublicId == cardId && x.Status == PaymentCardStatus.UnknownResult && x.ProtectedCustomer != null && x.ProtectedCard == null, cancellationToken);
    }

    /// <summary>Obtiene una eliminación incierta con las referencias necesarias para consultar al proveedor.</summary>
    public Task<PaymentCard> GetPendingDeletionAsync(Guid cardId, CancellationToken cancellationToken = default)
    {
        return db.Set<PaymentCard>().AsNoTracking().FirstOrDefaultAsync(x => x.PublicId == cardId && x.Status == PaymentCardStatus.Withdrawn && x.RequestedDeletionAt != null && x.ConfirmedDeletionAt == null && x.ProtectedCustomer != null && x.ProtectedCard != null, cancellationToken);
    }

    /// <summary>Vincula una referencia verificada y registra la revisión de forma atómica.</summary>
    public async Task<bool> ReconcileRecordAsync(Guid cardId, string protectedCustomer, string protectedCard, string brand, string lastFour, int operatorId, string reason, DateTime date, CancellationToken cancellationToken = default)
    {
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(cancellationToken) : null;
        var query = db.Set<PaymentCard>().Where(x => x.PublicId == cardId && x.Status == PaymentCardStatus.UnknownResult && x.ProtectedCustomer == protectedCustomer && x.ProtectedCard == null);
        var accountId = await query.Select(x => (int?)x.AccountId).SingleOrDefaultAsync(cancellationToken);
        if (accountId is null)
        {
            return false;
        }

        if (db.Database.IsRelational())
        {
            var changes = await query.ExecuteUpdateAsync(x => x.SetProperty(t => t.ProtectedCard, protectedCard).SetProperty(t => t.Brand, brand).SetProperty(t => t.LastFour, lastFour).SetProperty(t => t.Status, PaymentCardStatus.Active), cancellationToken);
            if (changes != 1)
            {
                return false;
            }
        }
        else
        {
            var card = await query.SingleAsync(cancellationToken);
            card.ProtectedCard = protectedCard;
            card.Brand = brand;
            card.LastFour = lastFour;
            card.Status = PaymentCardStatus.Active;
        }

        db.Audits.Add(new AuditLog { AccountId = accountId, UserId = operatorId, Action = "platform.cards.reconcile-record", Entity = nameof(PaymentCard), EntityId = cardId.ToString(), Detail = System.Text.Json.JsonSerializer.Serialize(new { reason }), Date = date });
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return true;
    }
}