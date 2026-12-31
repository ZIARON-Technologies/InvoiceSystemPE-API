using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.UnitTests.TestDoubles;

/// <summary>Desafíos MFA, códigos de recuperación y de verificación en memoria.</summary>
internal sealed class InMemorySecurity : IAccountSecurityRepository
{
    /// <summary>Desafíos creados.</summary>
    public List<MfaChallenge> Challenges { get; } = [];

    /// <summary>Hashes de códigos de recuperación MFA.</summary>
    public List<MfaRecoveryCode> RecoveryCodes { get; } = [];

    /// <summary>Códigos de verificación enviados.</summary>
    public List<VerificationCode> Codes { get; } = [];

    /// <summary>Desafío MFA por su identificador público, con su usuario.</summary>
    public Task<MfaChallenge> GetChallengeAsync(Guid publicId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Challenges.FirstOrDefault(x => x.PublicId == publicId));

    public Task<bool> ConsumeChallengeAsync(MfaChallenge challenge, DateTime now, int maxAttempts, CancellationToken cancellationToken = default)
    {
        if (challenge.ConsumedAt is not null || challenge.Expires <= now || challenge.Attempts >= maxAttempts || !challenge.User.Active || !challenge.User.MfaEnabled || challenge.User.BlockedUntil > now)
        {
            return Task.FromResult(false);
        }

        challenge.ConsumedAt = now;
        return Task.FromResult(true);
    }

    public Task<bool> RegisterChallengeFailureAsync(MfaChallenge challenge, DateTime now, int maxAttempts, CancellationToken cancellationToken = default)
    {
        if (challenge.ConsumedAt is not null || challenge.Expires <= now || challenge.Attempts >= maxAttempts)
        {
            return Task.FromResult(false);
        }

        challenge.Attempts++;
        if (challenge.Attempts >= maxAttempts)
        {
            challenge.ConsumedAt = now;
        }

        return Task.FromResult(true);
    }

    /// <summary>Agrega un desafío y elimina los vencidos o usados del mismo usuario.</summary>
    public Task AddChallengeAsync(MfaChallenge challenge, DateTime now, CancellationToken cancellationToken = default)
    {
        Challenges.RemoveAll(x => x.UserId == challenge.UserId && (x.Expires <= now || x.ConsumedAt != null));
        Challenges.Add(challenge);
        return Task.CompletedTask;
    }

    /// <summary>Invalida los desafíos MFA pendientes de un usuario.</summary>
    public Task InvalidateChallengesAsync(int userId, DateTime now, CancellationToken cancellationToken = default)
    {
        foreach (var challenge in Challenges.Where(x => x.UserId == userId && x.ConsumedAt is null))
        {
            challenge.ConsumedAt = now;
        }

        return Task.CompletedTask;
    }

    /// <summary>Códigos de recuperación MFA aún no usados del usuario.</summary>
    public Task<IReadOnlyList<MfaRecoveryCode>> GetAvailableRecoveryCodesAsync(int userId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<MfaRecoveryCode>>([.. RecoveryCodes.Where(x => x.UserId == userId && x.UsedAt == null)]);

    public Task<bool> ConsumeRecoveryCodeAsync(int userId, string hash, DateTime now, CancellationToken cancellationToken = default)
    {
        var code = RecoveryCodes.SingleOrDefault(x => x.UserId == userId && x.CodeHash == hash && x.UsedAt is null);
        if (code is null)
        {
            return Task.FromResult(false);
        }

        code.UsedAt = now;
        return Task.FromResult(true);
    }

    public async Task<bool> ConsumeChallengeYCodeAsync(MfaChallenge challenge, string hash, DateTime now, int maxAttempts, CancellationToken cancellationToken = default)
    {
        if (!RecoveryCodes.Any(x => x.UserId == challenge.UserId && x.CodeHash == hash && x.UsedAt is null))
        {
            return false;
        }

        return await ConsumeChallengeAsync(challenge, now, maxAttempts, cancellationToken)
            && await ConsumeRecoveryCodeAsync(challenge.UserId, hash, now, cancellationToken);
    }

    /// <summary>Reemplaza todos los códigos de recuperación del usuario por los hashes indicados.</summary>
    public Task ReplaceRecoveryCodesAsync(int userId, IEnumerable<string> hashes, CancellationToken cancellationToken = default)
    {
        RecoveryCodes.RemoveAll(x => x.UserId == userId);
        RecoveryCodes.AddRange(hashes.Select(h => new MfaRecoveryCode { UserId = userId, CodeHash = h }));
        return Task.CompletedTask;
    }

    /// <summary>Elimina los códigos de recuperación del usuario (al desactivar MFA).</summary>
    public Task DeleteRecoveryCodesAsync(int userId, CancellationToken cancellationToken = default)
    {
        RecoveryCodes.RemoveAll(x => x.UserId == userId);
        return Task.CompletedTask;
    }

    /// <summary>El código de verificación más reciente que sigue vigente para ese propósito, o nulo.</summary>
    public Task<VerificationCode> GetCurrentCodeAsync(int userId, VerificationCodePurpose purpose, DateTime now, CancellationToken cancellationToken = default) =>
        Task.FromResult(Codes.Where(x => x.UserId == userId && x.Purpose == purpose && x.ConsumedAt == null && x.Expires > now)
            .OrderByDescending(x => x.CreatedAt).FirstOrDefault());

    /// <summary>Marca como consumidos los códigos vigentes del usuario para ese propósito.</summary>
    public Task InvalidateCodesAsync(int userId, VerificationCodePurpose purpose, DateTime now, CancellationToken cancellationToken = default)
    {
        foreach (var code in Codes.Where(x => x.UserId == userId && x.Purpose == purpose && x.ConsumedAt == null))
        {
            code.ConsumedAt = now;
        }

        return Task.CompletedTask;
    }

    /// <summary>Agrega un código de verificación.</summary>
    public void AddCode(VerificationCode code) => Codes.Add(code);
}