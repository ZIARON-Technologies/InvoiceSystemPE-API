using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Security;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Usuarios, sus sesiones (tokens de refresco) y sus accesos a empresas.
/// </summary>
public interface IUserRepository
{
    /// <summary>Serializa una actualización sensible del usuario y recarga sus datos bajo bloqueo.</summary>
    Task<T> RunWithLockAsync<T>(AppUser user, Func<Task<T>> operation, CancellationToken cancellationToken = default);

    /// <summary>Recarga un token después de adquirir el bloqueo de su usuario.</summary>
    Task ReloadTokenAsync(RefreshToken token, CancellationToken cancellationToken = default);

    /// <summary>Consume una sola vez un intervalo TOTP del secreto activo del usuario.</summary>
    Task<bool> ConsumeTotpIntervalAsync(AppUser user, long interval, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="email">Valor de entrada 'email'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<bool> ExistsEmailAsync(string email, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="email">Valor de entrada 'email'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<AppUser> GetByEmailAsync(string email, CancellationToken cancellationToken = default);

    /// <summary>Busca al usuario asociado a un hash de confirmación de correo.</summary>
    Task<AppUser> GetByEmailConfirmationHashAsync(string hashToken, CancellationToken cancellationToken = default);

    /// <summary>Busca al usuario asociado a un hash de recuperación de contraseña.</summary>
    Task<AppUser> GetByPasswordRecoveryHashAsync(string hashToken, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<AppUser> GetByPublicIdAsync(Guid publicId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Registra al usuario con su propia cuenta, de la que queda como propietario.
    /// </summary>
    /// <param name="user">Valor de entrada 'user'.</param>
    /// <param name="account">Valor de entrada 'account'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task RegisterAsync(AppUser user, Account account, CancellationToken cancellationToken = default);

    /// <summary>
    /// Agrega un usuario sin cuenta propia (lo crea un administrador para darle acceso a su empresa).
    /// </summary>
    /// <param name="user">Valor de entrada 'user'.</param>
    void Add(AppUser user);

    /// <summary>
    /// Busca un token por su hash (incluye el usuario).
    /// </summary>
    /// <param name="hashToken">Valor de entrada 'hashToken'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<RefreshToken> GetTokenAsync(string hashToken, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="token">Valor de entrada 'token'.</param>
    void AddToken(RefreshToken token);

    /// <summary>
    /// Revoca todas las sesiones vigentes del usuario, salvo la indicada (la del navegador en uso).
    /// </summary>
    /// <param name="userId">Valor de entrada 'userId'.</param>
    /// <param name="now">Valor de entrada 'now'.</param>
    /// <param name="reason">Valor de entrada 'reason'.</param>
    /// <param name="except">Valor de entrada 'except'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task RevokeTokensAsync(int userId, DateTime now, RevocationReason reason, long? except = null, CancellationToken cancellationToken = default);

    /// <summary>Revoca los tokens vigentes de una sola sesión del usuario.</summary>
    Task RevokeSessionAsync(int userId, Guid session, DateTime now, CancellationToken cancellationToken = default);

    /// <summary>Indica si la sesión (claim <c>sid</c> del token de acceso) sigue abierta.</summary>
    /// <param name="session">Valor de entrada 'session'.</param>
    /// <param name="now">Valor de entrada 'now'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<bool> CurrentSessionAsync(Guid session, DateTime now, CancellationToken cancellationToken = default);

    /// <summary>
    /// Historial de sesiones del usuario para detectar un inicio de sesión desde un navegador o equipo nuevo.
    /// </summary>
    /// <param name="userId">Usuario.</param>
    /// <param name="browser">Agente del navegador de la sesión que se abre.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Si ya tuvo sesiones y si alguna fue desde ese mismo navegador.</returns>
    Task<(bool SessionHad, bool KnownBrowser)> BrowserHistoryAsync(int userId, string browser, CancellationToken cancellationToken = default);

    /// <summary>
    /// Acceso activo del usuario a una empresa activa; null si no lo tiene.
    /// </summary>
    /// <param name="userId">Valor de entrada 'userId'.</param>
    /// <param name="companyPublicId">Valor de entrada 'companyPublicId'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<CompanyAccess> GetAccessAsync(int userId, Guid companyPublicId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="userId">Valor de entrada 'userId'.</param>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<CompanyAccess> GetAccessAsync(int userId, int companyId, CancellationToken cancellationToken = default);

    /// <summary>
    /// La empresa que el usuario usó por última vez (o la primera, si nunca eligió una).
    /// </summary>
    /// <param name="userId">Valor de entrada 'userId'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<CompanyAccess> GetRecentAccessAsync(int userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marca la empresa como la usada más recientemente por el usuario.
    /// </summary>
    /// <param name="userId">Valor de entrada 'userId'.</param>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="now">Valor de entrada 'now'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task MarkUseAsync(int userId, int companyId, DateTime now, CancellationToken cancellationToken = default);

    /// <summary>
    /// Empresas del usuario: por RUC o razón social (sin distinguir tildes ni mayúsculas); sin texto, las usadas
    /// más recientemente primero.
    /// </summary>
    /// <param name="userId">Valor de entrada 'userId'.</param>
    /// <param name="text">Texto que se utilizará en la operación.</param>
    /// <param name="top">Valor de entrada 'top'.</param>
    /// <param name="skip">Valor de entrada 'skip'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<CompanyPage> SearchCompaniesAsync(int userId, string text, int top, int skip = 0, CancellationToken cancellationToken = default);

    /// <summary>Hash de las contraseñas anteriores más recientes del usuario.</summary>
    /// <param name="userId">Usuario.</param>
    /// <param name="quantity">Cuántas, de la más reciente a la más antigua.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Los hash encontrados.</returns>
    Task<IReadOnlyList<string>> GetPreviousPasswordsAsync(int userId, int quantity, CancellationToken cancellationToken = default);

    /// <summary>
    /// Guarda la contraseña que se reemplaza y borra las más antiguas, para conservar solo <paramref name="keep"/>
    /// (contando la que se agrega). Los cambios se guardan con <see cref="SaveChangesAsync"/>.
    /// </summary>
    /// <param name="password">Contraseña reemplazada.</param>
    /// <param name="keep">Cuántas contraseñas anteriores se conservan.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Tarea que termina cuando quedan marcadas para guardar.</returns>
    Task AddPasswordHistoryAsync(PasswordHistory password, int keep, CancellationToken cancellationToken = default);

    /// <summary>
    /// Guarda en la base los cambios pendientes del usuario y sus datos relacionados.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Tarea que termina cuando se guardan los cambios.</returns>
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}