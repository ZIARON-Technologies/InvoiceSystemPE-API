namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Consulta permisos operativos independientes de las empresas clientes.</summary>
public interface IRepositorioPermisosPlataforma
{
    /// <summary>Lista capacidades vigentes para una persona activa con MFA habilitado.</summary>
    Task<IReadOnlyList<string>> ListarVigentesAsync(Guid usuarioIdPublico, DateTime ahoraUtc, CancellationToken cancellationToken = default);

    /// <summary>Busca a una persona por su correo exacto, con sus permisos vigentes, y deja constancia de la consulta.</summary>
    Task<UsuarioPermisosPlataforma> BuscarPorCorreoAsync(Guid actorId, string correo, DateTime ahoraUtc, CancellationToken cancellationToken = default);

    /// <summary>Lista a las personas que tienen al menos un permiso de plataforma vigente.</summary>
    Task<IReadOnlyList<UsuarioPermisosPlataforma>> ListarAsignadosAsync(DateTime ahoraUtc, CancellationToken cancellationToken = default);

    /// <summary>Concede el primer permiso administrador solo si nunca se ha registrado uno.</summary>
    Task<bool> InicializarAsync(Guid usuarioIdPublico, string ticket, string operador, DateTime ahoraUtc, CancellationToken cancellationToken = default);

    /// <summary>Modifica un permiso y su auditoría en una sola transacción, sin permitir autoasignación.</summary>
#pragma warning disable S107
    Task<bool> CambiarAsync(Guid actorId, Guid usuarioIdPublico, string codigo, bool activo, DateTime? expiraEl, string motivo, DateTime ahoraUtc, CancellationToken cancellationToken = default);
#pragma warning restore S107
}