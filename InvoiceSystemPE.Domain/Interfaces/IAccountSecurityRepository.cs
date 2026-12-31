using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Persistencia de los datos de protección de la cuenta: desafíos MFA, códigos de recuperación MFA y códigos de
/// verificación. Los cambios se confirman con <see cref="IUserRepository.SaveChangesAsync"/> (mismo contexto).
/// </summary>
public interface IAccountSecurityRepository
{
    /// <summary>Desafío MFA por su identificador público, con su usuario.</summary>
    Task<MfaChallenge> GetChallengeAsync(Guid publicId, CancellationToken cancellationToken = default);

    /// <summary>Consume una vez un desafío vigente antes de abrir sesión.</summary>
    Task<bool> ConsumeChallengeAsync(MfaChallenge challenge, DateTime now, int maxAttempts, CancellationToken cancellationToken = default);

    /// <summary>Cuenta atómicamente un intento fallido y cierra el desafío al alcanzar el límite.</summary>
    Task<bool> RegisterChallengeFailureAsync(MfaChallenge challenge, DateTime now, int maxAttempts, CancellationToken cancellationToken = default);

    /// <summary>Agrega un desafío y elimina los vencidos o usados del mismo usuario.</summary>
    Task AddChallengeAsync(MfaChallenge challenge, DateTime now, CancellationToken cancellationToken = default);

    /// <summary>Invalida los desafíos MFA pendientes de un usuario.</summary>
    Task InvalidateChallengesAsync(int userId, DateTime now, CancellationToken cancellationToken = default);

    /// <summary>Códigos de recuperación MFA aún no usados del usuario.</summary>
    Task<IReadOnlyList<MfaRecoveryCode>> GetAvailableRecoveryCodesAsync(int userId, CancellationToken cancellationToken = default);

    /// <summary>Consume de forma atómica un código de recuperación que todavía no se usó.</summary>
    Task<bool> ConsumeRecoveryCodeAsync(int userId, string hash, DateTime now, CancellationToken cancellationToken = default);

    /// <summary>Consume juntos un desafío y un código de recuperación; ninguno se consume si el otro no está disponible.</summary>
    Task<bool> ConsumeChallengeYCodeAsync(MfaChallenge challenge, string hash, DateTime now, int maxAttempts, CancellationToken cancellationToken = default);

    /// <summary>Reemplaza todos los códigos de recuperación del usuario por los hashes indicados.</summary>
    Task ReplaceRecoveryCodesAsync(int userId, IEnumerable<string> hashes, CancellationToken cancellationToken = default);

    /// <summary>Elimina los códigos de recuperación del usuario (al desactivar MFA).</summary>
    Task DeleteRecoveryCodesAsync(int userId, CancellationToken cancellationToken = default);

    /// <summary>El código de verificación más reciente que sigue vigente para ese propósito, o nulo.</summary>
    Task<VerificationCode> GetCurrentCodeAsync(int userId, VerificationCodePurpose purpose, DateTime now, CancellationToken cancellationToken = default);

    /// <summary>Marca como consumidos los códigos vigentes del usuario para ese propósito.</summary>
    Task InvalidateCodesAsync(int userId, VerificationCodePurpose purpose, DateTime now, CancellationToken cancellationToken = default);

    /// <summary>Agrega un código de verificación.</summary>
    void AddCode(VerificationCode code);
}