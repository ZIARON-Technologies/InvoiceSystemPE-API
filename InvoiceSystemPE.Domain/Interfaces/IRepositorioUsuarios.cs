using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Seguridad;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Usuarios, sus sesiones (tokens de refresco) y sus accesos a empresas.</summary>
public interface IRepositorioUsuarios
{
    Task<bool> ExisteCorreoAsync(string correo, CancellationToken cancellationToken = default);
    Task<Usuario?> ObtenerPorCorreoAsync(string correo, CancellationToken cancellationToken = default);
    Task<Usuario?> ObtenerPorIdPublicoAsync(Guid idPublico, CancellationToken cancellationToken = default);

    /// <summary>Registra al usuario con su propia cuenta, de la que queda como propietario.</summary>
    Task RegistrarAsync(Usuario usuario, Cuenta cuenta, CancellationToken cancellationToken = default);

    /// <summary>Agrega un usuario sin cuenta propia (lo crea un administrador para darle acceso a su empresa).</summary>
    void Agregar(Usuario usuario);

    /// <summary>Busca un token por su hash (incluye el usuario).</summary>
    Task<TokenRefresco?> ObtenerTokenAsync(string hashToken, CancellationToken cancellationToken = default);
    void AgregarToken(TokenRefresco token);

    /// <summary>Revoca todas las sesiones vigentes del usuario, salvo la indicada (la del navegador en uso).</summary>
    Task RevocarTokensAsync(int usuarioId, DateTime ahora, MotivoRevocacion motivo, long? excepto = null, CancellationToken cancellationToken = default);

    /// <summary>Indica si la sesión (claim <c>sid</c> del token de acceso) sigue abierta.</summary>
    Task<bool> SesionVigenteAsync(Guid sesion, DateTime ahora, CancellationToken cancellationToken = default);

    /// <summary>Acceso activo del usuario a una empresa activa; null si no lo tiene.</summary>
    Task<AccesoEmpresa?> ObtenerAccesoAsync(int usuarioId, Guid empresaIdPublico, CancellationToken cancellationToken = default);
    Task<AccesoEmpresa?> ObtenerAccesoAsync(int usuarioId, int empresaId, CancellationToken cancellationToken = default);

    /// <summary>La empresa que el usuario usó por última vez (o la primera, si nunca eligió una).</summary>
    Task<AccesoEmpresa?> ObtenerAccesoRecienteAsync(int usuarioId, CancellationToken cancellationToken = default);

    /// <summary>Marca la empresa como la usada más recientemente por el usuario.</summary>
    Task MarcarUsoAsync(int usuarioId, int empresaId, DateTime ahora, CancellationToken cancellationToken = default);

    /// <summary>
    /// Empresas del usuario: por RUC o razón social (sin distinguir tildes ni mayúsculas); sin texto, las usadas
    /// más recientemente primero.
    /// </summary>
    Task<PaginaEmpresas> BuscarEmpresasAsync(int usuarioId, string? texto, int top, int saltar = 0, CancellationToken cancellationToken = default);

    Task GuardarCambiosAsync(CancellationToken cancellationToken = default);
}