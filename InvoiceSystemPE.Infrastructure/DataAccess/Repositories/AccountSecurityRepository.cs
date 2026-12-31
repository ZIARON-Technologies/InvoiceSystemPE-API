using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>
/// Persistencia de los datos de protección de la cuenta: desafíos MFA, códigos de recuperación MFA y códigos de
/// verificación. Los cambios se confirman con <see cref="IUserRepository.SaveChangesAsync"/> (mismo contexto).
/// </summary>
public sealed class AccountSecurityRepository(AppDbContext db) : IAccountSecurityRepository
{
    /// <summary>Consume juntos un desafío y un código de recuperación; ninguno se consume si el otro no está disponible.</summary>
    public async Task<bool> ConsumeChallengeYCodeAsync(MfaChallenge challenge, string hash, DateTime now, int maxAttempts, CancellationToken cancellationToken = default)
    {
        if (!db.Database.IsRelational())
        {
            var exists = await db.MfaRecoveryCodes.AnyAsync(x => x.UserId == challenge.UserId && x.CodeHash == hash && x.UsedAt == null && x.User.Active && x.User.MfaEnabled, cancellationToken);
            return exists && await ConsumeChallengeAsync(challenge, now, maxAttempts, cancellationToken)
                && await ConsumeRecoveryCodeAsync(challenge.UserId, hash, now, cancellationToken);
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        if (await ConsumeChallengeAsync(challenge, now, maxAttempts, cancellationToken)
            && await ConsumeRecoveryCodeAsync(challenge.UserId, hash, now, cancellationToken))
        {
            await transaction.CommitAsync(cancellationToken);
            return true;
        }

        await transaction.RollbackAsync(cancellationToken);
        await db.Entry(challenge).ReloadAsync(cancellationToken);
        return false;
    }

    /// <summary>Consume una vez un desafío vigente antes de abrir sesión.</summary>
    public async Task<bool> ConsumeChallengeAsync(MfaChallenge challenge, DateTime now, int maxAttempts, CancellationToken cancellationToken = default)
    {
        var query = db.MfaChallenges.Where(x => x.Id == challenge.Id && x.ConsumedAt == null && x.Expires > now && x.Attempts < maxAttempts && x.User.Active && x.User.MfaEnabled && (x.User.BlockedUntil == null || x.User.BlockedUntil <= now));
        if (db.Database.IsRelational())
        {
            var updated = await query.ExecuteUpdateAsync(x => x.SetProperty(d => d.ConsumedAt, now), cancellationToken) == 1;
            await db.Entry(challenge).ReloadAsync(cancellationToken);
            return updated;
        }

        var current = await query.SingleOrDefaultAsync(cancellationToken);
        if (current is null)
        {
            return false;
        }

        current.ConsumedAt = now;
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    /// <summary>Cuenta atómicamente un intento fallido y cierra el desafío al alcanzar el límite.</summary>
    public async Task<bool> RegisterChallengeFailureAsync(MfaChallenge challenge, DateTime now, int maxAttempts, CancellationToken cancellationToken = default)
    {
        var query = db.MfaChallenges.Where(x => x.Id == challenge.Id && x.ConsumedAt == null && x.Expires > now && x.Attempts < maxAttempts);
        if (db.Database.IsRelational())
        {
            var updated = await query.ExecuteUpdateAsync(x => x.SetProperty(d => d.Attempts, d => d.Attempts + 1)
                .SetProperty(d => d.ConsumedAt, d => d.Attempts + 1 >= maxAttempts ? now : (DateTime?)null), cancellationToken) == 1;
            await db.Entry(challenge).ReloadAsync(cancellationToken);
            return updated;
        }

        var current = await query.SingleOrDefaultAsync(cancellationToken);
        if (current is null)
        {
            return false;
        }

        current.Attempts++;
        if (current.Attempts >= maxAttempts)
        {
            current.ConsumedAt = now;
        }

        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    /// <summary>Consume de forma atómica un código de recuperación que todavía no se usó.</summary>
    public async Task<bool> ConsumeRecoveryCodeAsync(int userId, string hash, DateTime now, CancellationToken cancellationToken = default)
    {
        var query = db.MfaRecoveryCodes.Where(x => x.UserId == userId && x.CodeHash == hash && x.UsedAt == null && x.User.Active && x.User.MfaEnabled);
        if (db.Database.IsRelational())
        {
            return await query.ExecuteUpdateAsync(x => x.SetProperty(c => c.UsedAt, now), cancellationToken) == 1;
        }

        var code = await query.SingleOrDefaultAsync(cancellationToken);
        if (code is null)
        {
            return false;
        }

        code.UsedAt = now;
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    /// <summary>Desafío MFA por su identificador público, con su usuario.</summary>
    public Task<MfaChallenge> GetChallengeAsync(Guid publicId, CancellationToken cancellationToken = default)
    {
        return db.MfaChallenges.Include(x => x.User).FirstOrDefaultAsync(x => x.PublicId == publicId, cancellationToken);
    }

    /// <summary>Invalida los desafíos MFA pendientes de un usuario.</summary>
    public async Task InvalidateChallengesAsync(int userId, DateTime now, CancellationToken cancellationToken = default)
    {
        var pendingItems = await db.MfaChallenges.Where(x => x.UserId == userId && x.ConsumedAt == null).ToListAsync(cancellationToken);
        foreach (var challenge in pendingItems)
        {
            challenge.ConsumedAt = now;
        }
    }

    /// <summary>Agrega un desafío y elimina los vencidos o usados del mismo usuario.</summary>
    public async Task AddChallengeAsync(MfaChallenge challenge, DateTime now, CancellationToken cancellationToken = default)
    {
        var previous = await db.MfaChallenges
            .Where(x => x.UserId == challenge.UserId && (x.Expires <= now || x.ConsumedAt != null))
            .ToListAsync(cancellationToken);
        db.MfaChallenges.RemoveRange(previous);
        db.MfaChallenges.Add(challenge);
    }

    /// <summary>Códigos de recuperación MFA aún no usados del usuario.</summary>
    public async Task<IReadOnlyList<MfaRecoveryCode>> GetAvailableRecoveryCodesAsync(int userId, CancellationToken cancellationToken = default)
    {
        return await db.MfaRecoveryCodes.Where(x => x.UserId == userId && x.UsedAt == null).ToListAsync(cancellationToken);
    }

    /// <summary>Reemplaza todos los códigos de recuperación del usuario por los hashes indicados.</summary>
    public async Task ReplaceRecoveryCodesAsync(int userId, IEnumerable<string> hashes, CancellationToken cancellationToken = default)
    {
        await DeleteRecoveryCodesAsync(userId, cancellationToken);
        db.MfaRecoveryCodes.AddRange(hashes.Select(hash => new MfaRecoveryCode { UserId = userId, CodeHash = hash }));
    }

    /// <summary>Elimina los códigos de recuperación del usuario (al desactivar MFA).</summary>
    public async Task DeleteRecoveryCodesAsync(int userId, CancellationToken cancellationToken = default)
    {
        db.MfaRecoveryCodes.RemoveRange(await db.MfaRecoveryCodes.Where(x => x.UserId == userId).ToListAsync(cancellationToken));
    }

    /// <summary>El código de verificación más reciente que sigue vigente para ese propósito, o nulo.</summary>
    public Task<VerificationCode> GetCurrentCodeAsync(int userId, VerificationCodePurpose purpose, DateTime now, CancellationToken cancellationToken = default)
    {
        return db.VerificationCodes
            .Where(x => x.UserId == userId && x.Purpose == purpose && x.ConsumedAt == null && x.Expires > now)
            .OrderByDescending(x => x.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>Marca como consumidos los códigos vigentes del usuario para ese propósito.</summary>
    public async Task InvalidateCodesAsync(int userId, VerificationCodePurpose purpose, DateTime now, CancellationToken cancellationToken = default)
    {
        var currentItems = await db.VerificationCodes
            .Where(x => x.UserId == userId && x.Purpose == purpose && x.ConsumedAt == null)
            .ToListAsync(cancellationToken);
        foreach (var code in currentItems)
        {
            code.ConsumedAt = now;
        }
    }

    /// <summary>Agrega un código de verificación.</summary>
    public void AddCode(VerificationCode code)
    {
        db.VerificationCodes.Add(code);
    }
}