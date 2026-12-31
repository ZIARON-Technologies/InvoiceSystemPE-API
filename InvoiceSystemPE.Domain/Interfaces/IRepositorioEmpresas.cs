using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Empresas emisoras y la cuenta a la que pertenecen.
/// </summary>
public interface IRepositorioEmpresas
{
    /// <summary>Serializa por cuenta la validación y el registro de una empresa.</summary>
    Task<T> EjecutarConBloqueoCuentaAsync<T>(int cuentaId, Func<Task<T>> operacion, CancellationToken cancellationToken = default);

    /// <summary>Comprueba que la cuenta y su titular permanezcan activos.</summary>
    Task<bool> CuentaPropiaActivaAsync(int cuentaId, int usuarioId, CancellationToken cancellationToken = default);

    /// <summary>Desactiva una empresa de su propietario y revoca sus integraciones en una operación auditada.</summary>
    Task<bool> DesactivarConAuditoriaAsync(int empresaId, Guid propietarioId, DateTime ahora, CancellationToken cancellationToken = default);

    /// <summary>
    /// Cuenta de la que el usuario es propietario, con sus perfiles; null si no tiene.
    /// </summary>
    /// <param name="usuarioId">Valor de entrada 'usuarioId'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Cuenta> ObtenerCuentaPropiaAsync(int usuarioId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cuentaId">Valor de entrada 'cuentaId'.</param>
    /// <param name="ruc">Valor de entrada 'ruc'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<bool> ExisteRucEnCuentaAsync(int cuentaId, string ruc, CancellationToken cancellationToken = default);

    /// <summary>
    /// Agrega la empresa con el acceso de quien la registra.
    /// </summary>
    /// <param name="empresa">Valor de entrada 'empresa'.</param>
    /// <param name="acceso">Valor de entrada 'acceso'.</param>
    void Agregar(Empresa empresa, EmpresaUsuario acceso);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cuenta">Valor de entrada 'cuenta'.</param>
    /// <param name="propietario">Valor de entrada 'propietario'.</param>
    void AgregarCuenta(Cuenta cuenta, CuentaUsuario propietario);

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Empresa> ObtenerAsync(int empresaId, CancellationToken cancellationToken = default);

    /// <summary>Obtiene el acceso vigente del usuario a una empresa.</summary>
    Task<EmpresaUsuario> ObtenerAccesoAsync(int empresaId, Guid usuarioIdPublico, CancellationToken cancellationToken = default);

    /// <summary>Indica si el usuario es propietario de la cuenta dueña de la empresa.</summary>
    Task<bool> EsPropietarioAsync(int empresaId, Guid usuarioIdPublico, CancellationToken cancellationToken = default);

    /// <summary>Cuenta administradores activos para proteger el último acceso de la empresa.</summary>
    Task<int> ContarAdministradoresActivosAsync(int empresaId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task GuardarCambiosAsync(CancellationToken cancellationToken = default);
}