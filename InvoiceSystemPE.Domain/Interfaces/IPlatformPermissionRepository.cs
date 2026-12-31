using InvoiceSystemPE.Domain.Models;
namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Consulta permisos operativos independientes de las empresas clientes.</summary>
public interface IPlatformPermissionRepository
{
    /// <summary>Lista capacidades vigentes para una persona activa con MFA habilitado.</summary>
    Task<IReadOnlyList<string>> ListCurrentAsync(Guid userPublicId, DateTime nowUtc, CancellationToken cancellationToken = default);

    /// <summary>Busca a una persona por su correo exacto, con sus permisos vigentes, y deja constancia de la consulta.</summary>
    Task<PlatformPermissionUser> SearchByEmailAsync(Guid actorId, string email, DateTime nowUtc, CancellationToken cancellationToken = default);

    /// <summary>Lista a las personas que tienen al menos un permiso de plataforma vigente.</summary>
    Task<IReadOnlyList<PlatformPermissionUser>> ListAssignedAsync(DateTime nowUtc, CancellationToken cancellationToken = default);

    /// <summary>Concede el primer permiso administrador solo si nunca se ha registrado uno.</summary>
    Task<bool> InitializeAsync(Guid userPublicId, string ticket, string operatorName, DateTime nowUtc, CancellationToken cancellationToken = default);

    /// <summary>Modifica un permiso y su auditoría en una sola transacción, sin permitir autoasignación.</summary>
#pragma warning disable S107
    Task<bool> ChangeAsync(Guid actorId, Guid userPublicId, string code, bool active, DateTime? expiresAt, string reason, DateTime nowUtc, CancellationToken cancellationToken = default);
#pragma warning restore S107
}