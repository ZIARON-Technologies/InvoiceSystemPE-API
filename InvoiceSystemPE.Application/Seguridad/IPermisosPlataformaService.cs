using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Seguridad;

/// <summary>Administración controlada de permisos de plataforma.</summary>
public interface IPermisosPlataformaService
{
    /// <summary>Inicializa una única vez el primer administrador desde el servidor.</summary>
    Task<ApiResponse<bool>> InicializarAsync(Guid usuarioIdPublico, string ticket, string operador, CancellationToken cancellationToken = default);

    /// <summary>Consulta los permisos vigentes de un usuario.</summary>
    Task<ApiResponse<IReadOnlyList<string>>> ListarAsync(Guid usuarioIdPublico, CancellationToken cancellationToken = default);

    /// <summary>Busca a una persona por su correo exacto para administrar sus permisos.</summary>
    Task<ApiResponse<UsuarioPermisosPlataforma>> BuscarAsync(Guid actorId, SolicitudBusquedaUsuarioPlataforma solicitud, CancellationToken cancellationToken = default);

    /// <summary>Lista a las personas con permisos de plataforma vigentes.</summary>
    Task<ApiResponse<IReadOnlyList<UsuarioPermisosPlataforma>>> ListarAsignadosAsync(CancellationToken cancellationToken = default);

    /// <summary>Consulta los permisos propios sin revelar datos de otros usuarios.</summary>
    Task<ApiResponse<IReadOnlyList<string>>> ListarPropiosAsync(Guid? usuarioIdPublico, CancellationToken cancellationToken = default);

    /// <summary>Asigna o revoca un permiso para otro usuario.</summary>
    Task<ApiResponse<bool>> CambiarAsync(Guid actorId, Guid usuarioIdPublico, SolicitudPermisoPlataforma solicitud, CancellationToken cancellationToken = default);
}