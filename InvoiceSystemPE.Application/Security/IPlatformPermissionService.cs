using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Security;

/// <summary>Administración controlada de permisos de plataforma.</summary>
public interface IPlatformPermissionService
{
    /// <summary>Inicializa una única vez el primer administrador desde el servidor.</summary>
    Task<ApiResponse<bool>> InitializeAsync(Guid userPublicId, string ticket, string operatorName, CancellationToken cancellationToken = default);

    /// <summary>Consulta los permisos vigentes de un usuario.</summary>
    Task<ApiResponse<IReadOnlyList<string>>> ListAsync(Guid userPublicId, CancellationToken cancellationToken = default);

    /// <summary>Busca a una persona por su correo exacto para administrar sus permisos.</summary>
    Task<ApiResponse<PlatformPermissionUser>> SearchAsync(Guid actorId, PlatformUserSearchRequest request, CancellationToken cancellationToken = default);

    /// <summary>Lista a las personas con permisos de plataforma vigentes.</summary>
    Task<ApiResponse<IReadOnlyList<PlatformPermissionUser>>> ListAssignedAsync(CancellationToken cancellationToken = default);

    /// <summary>Consulta los permisos propios sin revelar datos de otros usuarios.</summary>
    Task<ApiResponse<IReadOnlyList<string>>> ListOwnAsync(Guid? userPublicId, CancellationToken cancellationToken = default);

    /// <summary>Asigna o revoca un permiso para otro usuario.</summary>
    Task<ApiResponse<bool>> ChangeAsync(Guid actorId, Guid userPublicId, PlatformPermissionRequest request, CancellationToken cancellationToken = default);
}