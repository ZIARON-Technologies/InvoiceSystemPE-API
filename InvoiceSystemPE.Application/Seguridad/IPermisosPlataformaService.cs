using InvoiceSystemPE.Application.Comun;

namespace InvoiceSystemPE.Application.Seguridad;

/// <summary>Administración controlada de permisos de plataforma.</summary>
public interface IPermisosPlataformaService
{
    /// <summary>Inicializa una única vez el primer administrador desde el servidor.</summary>
    Task<Resultado<bool>> InicializarAsync(Guid usuarioIdPublico, string ticket, string operador, CancellationToken cancellationToken = default);

    /// <summary>Asigna o revoca un permiso para otro usuario.</summary>
    Task<Resultado<bool>> CambiarAsync(Guid actorId, Guid usuarioIdPublico, SolicitudPermisoPlataforma solicitud, CancellationToken cancellationToken = default);
}