using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Perfiles de una cuenta y accesos de los usuarios a una empresa.</summary>
public interface IRepositorioSeguridad
{
    Task<int?> CuentaDeEmpresaAsync(int empresaId, CancellationToken cancellationToken = default);

    /// <summary>Perfiles de la cuenta con sus permisos, por nombre.</summary>
    Task<List<Perfil>> PerfilesAsync(int cuentaId, CancellationToken cancellationToken = default);

    Task<Perfil?> PerfilAsync(int cuentaId, Guid idPublico, CancellationToken cancellationToken = default);

    Task<bool> ExisteNombrePerfilAsync(int cuentaId, string nombre, int? excepto, CancellationToken cancellationToken = default);

    /// <summary>Cuántos accesos (en todas las empresas de la cuenta) usan cada perfil.</summary>
    Task<Dictionary<int, int>> UsosPorPerfilAsync(int cuentaId, CancellationToken cancellationToken = default);

    void AgregarPerfil(Perfil perfil);
    void QuitarPerfil(Perfil perfil);
    void QuitarPermiso(PerfilPermiso permiso);

    /// <summary>Accesos a la empresa, con el usuario y el perfil.</summary>
    Task<List<EmpresaUsuario>> AccesosAsync(int empresaId, CancellationToken cancellationToken = default);

    Task<EmpresaUsuario?> AccesoAsync(int empresaId, Guid usuarioIdPublico, CancellationToken cancellationToken = default);

    Task<bool> TieneAccesoAsync(int empresaId, int usuarioId, CancellationToken cancellationToken = default);

    void AgregarAcceso(EmpresaUsuario acceso);
    void QuitarAcceso(EmpresaUsuario acceso);

    Task GuardarCambiosAsync(CancellationToken cancellationToken = default);
}