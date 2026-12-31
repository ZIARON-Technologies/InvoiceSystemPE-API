using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Gestiona las condiciones de renovación voluntaria por cuenta.</summary>
public interface IRenewalAuthorizationRepository
{
    /// <summary>Consulta la autorización vigente de una cuenta.</summary>
    Task<RenewalAuthorization> CurrentAsync(int accountId, CancellationToken cancellationToken = default);

    /// <summary>Registra las condiciones solo si coinciden con el período, precio y tarjeta actuales.</summary>
#pragma warning disable S107
    Task<RenewalAuthorization> RegisterAsync(int accountId, Guid cardId, Guid userId, string planCode, string cycle, decimal amount, string currency, string version, DateTime now, byte[] text, string fingerprint, string url, CancellationToken cancellationToken = default);
#pragma warning restore S107

    /// <summary>Revoca la autorización de la cuenta y conserva el historial.</summary>
    Task<RenewalRevocationResult> RevokeAsync(int accountId, Guid userId, DateTime now, CancellationToken cancellationToken = default);
}