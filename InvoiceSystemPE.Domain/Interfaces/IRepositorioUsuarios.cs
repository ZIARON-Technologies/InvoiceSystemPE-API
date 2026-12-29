using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Seguridad;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Usuarios, sus sesiones (tokens de refresco) y sus accesos a empresas.
/// </summary>
public interface IRepositorioUsuarios
{
    /// <summary>Serializa una actualización sensible del usuario y recarga sus datos bajo bloqueo.</summary>
    Task<T> EjecutarConBloqueoAsync<T>(Usuario usuario, Func<Task<T>> operacion, CancellationToken cancellationToken = default);

    /// <summary>Recarga un token después de adquirir el bloqueo de su usuario.</summary>
    Task RecargarTokenAsync(TokenRefresco token, CancellationToken cancellationToken = default);

    /// <summary>Consume una sola vez un intervalo TOTP del secreto activo del usuario.</summary>
    Task<bool> ConsumirIntervaloTotpAsync(Usuario usuario, long intervalo, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="correo">Valor de entrada 'correo'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<bool> ExisteCorreoAsync(string correo, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="correo">Valor de entrada 'correo'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Usuario> ObtenerPorCorreoAsync(string correo, CancellationToken cancellationToken = default);

    /// <summary>Busca al usuario asociado a un hash de confirmación de correo.</summary>
    Task<Usuario> ObtenerPorHashConfirmacionCorreoAsync(string hashToken, CancellationToken cancellationToken = default);

    /// <summary>Busca al usuario asociado a un hash de recuperación de contraseña.</summary>
    Task<Usuario> ObtenerPorHashRecuperacionClaveAsync(string hashToken, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Usuario> ObtenerPorIdPublicoAsync(Guid idPublico, CancellationToken cancellationToken = default);

    /// <summary>
    /// Registra al usuario con su propia cuenta, de la que queda como propietario.
    /// </summary>
    /// <param name="usuario">Valor de entrada 'usuario'.</param>
    /// <param name="cuenta">Valor de entrada 'cuenta'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task RegistrarAsync(Usuario usuario, Cuenta cuenta, CancellationToken cancellationToken = default);

    /// <summary>
    /// Agrega un usuario sin cuenta propia (lo crea un administrador para darle acceso a su empresa).
    /// </summary>
    /// <param name="usuario">Valor de entrada 'usuario'.</param>
    void Agregar(Usuario usuario);

    /// <summary>
    /// Busca un token por su hash (incluye el usuario).
    /// </summary>
    /// <param name="hashToken">Valor de entrada 'hashToken'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<TokenRefresco> ObtenerTokenAsync(string hashToken, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="token">Valor de entrada 'token'.</param>
    void AgregarToken(TokenRefresco token);

    /// <summary>
    /// Revoca todas las sesiones vigentes del usuario, salvo la indicada (la del navegador en uso).
    /// </summary>
    /// <param name="usuarioId">Valor de entrada 'usuarioId'.</param>
    /// <param name="ahora">Valor de entrada 'ahora'.</param>
    /// <param name="motivo">Valor de entrada 'motivo'.</param>
    /// <param name="excepto">Valor de entrada 'excepto'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task RevocarTokensAsync(int usuarioId, DateTime ahora, MotivoRevocacion motivo, long? excepto = null, CancellationToken cancellationToken = default);

    /// <summary>Revoca los tokens vigentes de una sola sesión del usuario.</summary>
    Task RevocarSesionAsync(int usuarioId, Guid sesion, DateTime ahora, CancellationToken cancellationToken = default);

    /// <summary>Indica si la sesión (claim <c>sid</c> del token de acceso) sigue abierta.</summary>
    /// <param name="sesion">Valor de entrada 'sesion'.</param>
    /// <param name="ahora">Valor de entrada 'ahora'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<bool> SesionVigenteAsync(Guid sesion, DateTime ahora, CancellationToken cancellationToken = default);

    /// <summary>
    /// Historial de sesiones del usuario para detectar un inicio de sesión desde un navegador o equipo nuevo.
    /// </summary>
    /// <param name="usuarioId">Usuario.</param>
    /// <param name="navegador">Agente del navegador de la sesión que se abre.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Si ya tuvo sesiones y si alguna fue desde ese mismo navegador.</returns>
    Task<(bool TuvoSesiones, bool NavegadorConocido)> HistorialNavegadorAsync(int usuarioId, string navegador, CancellationToken cancellationToken = default);

    /// <summary>
    /// Acceso activo del usuario a una empresa activa; null si no lo tiene.
    /// </summary>
    /// <param name="usuarioId">Valor de entrada 'usuarioId'.</param>
    /// <param name="empresaIdPublico">Valor de entrada 'empresaIdPublico'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<AccesoEmpresa> ObtenerAccesoAsync(int usuarioId, Guid empresaIdPublico, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="usuarioId">Valor de entrada 'usuarioId'.</param>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<AccesoEmpresa> ObtenerAccesoAsync(int usuarioId, int empresaId, CancellationToken cancellationToken = default);

    /// <summary>
    /// La empresa que el usuario usó por última vez (o la primera, si nunca eligió una).
    /// </summary>
    /// <param name="usuarioId">Valor de entrada 'usuarioId'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<AccesoEmpresa> ObtenerAccesoRecienteAsync(int usuarioId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marca la empresa como la usada más recientemente por el usuario.
    /// </summary>
    /// <param name="usuarioId">Valor de entrada 'usuarioId'.</param>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="ahora">Valor de entrada 'ahora'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task MarcarUsoAsync(int usuarioId, int empresaId, DateTime ahora, CancellationToken cancellationToken = default);

    /// <summary>
    /// Empresas del usuario: por RUC o razón social (sin distinguir tildes ni mayúsculas); sin texto, las usadas
    /// más recientemente primero.
    /// </summary>
    /// <param name="usuarioId">Valor de entrada 'usuarioId'.</param>
    /// <param name="texto">Texto que se utilizará en la operación.</param>
    /// <param name="top">Valor de entrada 'top'.</param>
    /// <param name="saltar">Valor de entrada 'saltar'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<PaginaEmpresas> BuscarEmpresasAsync(int usuarioId, string texto, int top, int saltar = 0, CancellationToken cancellationToken = default);

    /// <summary>Hash de las contraseñas anteriores más recientes del usuario.</summary>
    /// <param name="usuarioId">Usuario.</param>
    /// <param name="cantidad">Cuántas, de la más reciente a la más antigua.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Los hash encontrados.</returns>
    Task<IReadOnlyList<string>> ObtenerClavesAnterioresAsync(int usuarioId, int cantidad, CancellationToken cancellationToken = default);

    /// <summary>
    /// Guarda la contraseña que se reemplaza y borra las más antiguas, para conservar solo <paramref name="conservar"/>
    /// (contando la que se agrega). Los cambios se guardan con <see cref="GuardarCambiosAsync"/>.
    /// </summary>
    /// <param name="clave">Contraseña reemplazada.</param>
    /// <param name="conservar">Cuántas contraseñas anteriores se conservan.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Tarea que termina cuando quedan marcadas para guardar.</returns>
    Task AgregarClaveAnteriorAsync(ClaveAnterior clave, int conservar, CancellationToken cancellationToken = default);

    /// <summary>
    /// Guarda en la base los cambios pendientes del usuario y sus datos relacionados.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Tarea que termina cuando se guardan los cambios.</returns>
    Task GuardarCambiosAsync(CancellationToken cancellationToken = default);
}