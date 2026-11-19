using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Perfiles de una cuenta y accesos de los usuarios a una empresa.
/// </summary>
public interface IRepositorioSeguridad
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<int?> CuentaDeEmpresaAsync(int empresaId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Perfiles de la cuenta con sus permisos, por nombre.
    /// </summary>
    /// <param name="cuentaId">Valor de entrada 'cuentaId'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<List<Perfil>> PerfilesAsync(int cuentaId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cuentaId">Valor de entrada 'cuentaId'.</param>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Perfil> PerfilAsync(int cuentaId, Guid idPublico, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cuentaId">Valor de entrada 'cuentaId'.</param>
    /// <param name="nombre">Valor de entrada 'nombre'.</param>
    /// <param name="excepto">Valor de entrada 'excepto'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<bool> ExisteNombrePerfilAsync(int cuentaId, string nombre, int? excepto, CancellationToken cancellationToken = default);

    /// <summary>
    /// Cuántos accesos (en todas las empresas de la cuenta) usan cada perfil.
    /// </summary>
    /// <param name="cuentaId">Valor de entrada 'cuentaId'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Dictionary<int, int>> UsosPorPerfilAsync(int cuentaId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="perfil">Valor de entrada 'perfil'.</param>
    void AgregarPerfil(Perfil perfil);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="perfil">Valor de entrada 'perfil'.</param>
    void QuitarPerfil(Perfil perfil);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="permiso">Valor de entrada 'permiso'.</param>
    void QuitarPermiso(PerfilPermiso permiso);

    /// <summary>
    /// Accesos a la empresa, con el usuario y el perfil.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<List<EmpresaUsuario>> AccesosAsync(int empresaId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="usuarioIdPublico">Valor de entrada 'usuarioIdPublico'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<EmpresaUsuario> AccesoAsync(int empresaId, Guid usuarioIdPublico, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="usuarioId">Valor de entrada 'usuarioId'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<bool> TieneAccesoAsync(int empresaId, int usuarioId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="acceso">Valor de entrada 'acceso'.</param>
    void AgregarAcceso(EmpresaUsuario acceso);

    /// <summary>Acceso dado de baja (para reactivarlo al volver a dar acceso), o null.</summary>
    /// <param name="empresaId">Empresa.</param>
    /// <param name="usuarioId">Usuario.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>La fila de baja, o null.</returns>
    Task<EmpresaUsuario> AccesoDadoDeBajaAsync(int empresaId, int usuarioId, CancellationToken cancellationToken = default);

    /// <summary>
    /// De los usuarios dados, los que un administrador de la cuenta puede restablecer: no son dueños ni miembros de
    /// ninguna cuenta y todos sus accesos son de empresas de esta cuenta.
    /// </summary>
    /// <param name="cuentaId">Cuenta dueña de la empresa activa.</param>
    /// <param name="usuarioIds">Usuarios a revisar.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Los identificadores administrables.</returns>
    Task<HashSet<int>> AdministrablesAsync(int cuentaId, IReadOnlyCollection<int> usuarioIds, CancellationToken cancellationToken = default);

    /// <summary>Elimina los accesos dados de baja que usan un perfil (antes de eliminar ese perfil).</summary>
    /// <param name="perfilId">Perfil.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Una tarea que termina al marcarlos para eliminar.</returns>
    Task QuitarAccesosDadosDeBajaAsync(int perfilId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task GuardarCambiosAsync(CancellationToken cancellationToken = default);
}