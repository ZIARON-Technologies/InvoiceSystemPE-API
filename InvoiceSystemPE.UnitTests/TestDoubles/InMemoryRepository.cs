using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Security;

namespace InvoiceSystemPE.UnitTests.TestDoubles;

/// <summary>
/// Repositorio en memoria con el mismo comportamiento que el de EF Core.
/// </summary>
internal sealed class InMemoryRepository : IUserRepository
{
    public Task RevokeSessionAsync(int userId, Guid session, DateTime now, CancellationToken cancellationToken = default)
    {
        foreach (var token in Tokens.Where(x => x.UserId == userId && x.Session == session && x.RevokedAt is null))
        {
            token.Revoke(now, RevocationReason.SessionClosing);
        }

        return Task.CompletedTask;
    }

    public Task ReloadTokenAsync(RefreshToken token, CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }

    public Task<bool> ConsumeTotpIntervalAsync(AppUser user, long interval, CancellationToken cancellationToken = default)
    {
        if (!user.Active || !user.MfaEnabled || user.ProtectedTotpSecret is null || user.LastAcceptedTotpInterval >= interval)
        {
            return Task.FromResult(false);
        }

        user.LastAcceptedTotpInterval = interval;
        return Task.FromResult(true);
    }
    public Task<T> RunWithLockAsync<T>(AppUser user, Func<Task<T>> operation, CancellationToken cancellationToken = default)
    {
        return operation();
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public List<AppUser> Users { get; } = [];

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public List<Account> Accounts { get; } = [];

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public List<RefreshToken> Tokens { get; } = [];

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public List<(int UserId, CompanyAccess Access, DateTime? LastUsedAt)> Accesses { get; } = [];

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int Saved { get; private set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="email">Valor de entrada 'email'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<bool> ExistsEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Users.Exists(u => u.Email == email));
    }

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="email">Valor de entrada 'email'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<AppUser> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Users.Find(u => u.Email == email));
    }

    /// <summary>Busca al usuario asociado a un hash de confirmación de correo.</summary>
    public Task<AppUser> GetByEmailConfirmationHashAsync(string hashToken, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Users.Find(u => u.EmailConfirmationTokenHash == hashToken));
    }

    /// <summary>Busca al usuario asociado a un hash de recuperación de contraseña.</summary>
    public Task<AppUser> GetByPasswordRecoveryHashAsync(string hashToken, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Users.Find(u => u.PasswordRecoveryTokenHash == hashToken));
    }

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<AppUser> GetByPublicIdAsync(Guid publicId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Users.Find(u => u.PublicId == publicId));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="user">Valor de entrada 'user'.</param>
    /// <param name="account">Valor de entrada 'account'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task RegisterAsync(AppUser user, Account account, CancellationToken cancellationToken = default)
    {
        user.Id = Users.Count + 1;
        Users.Add(user);
        Accounts.Add(account);
        Saved++;

        return Task.CompletedTask;
    }

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="hashToken">Valor de entrada 'hashToken'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<RefreshToken> GetTokenAsync(string hashToken, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Tokens.Find(t => t.HashToken == hashToken));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="token">Valor de entrada 'token'.</param>
    public void AddToken(RefreshToken token)
    {
        token.Id = Tokens.Count + 1;
        Tokens.Add(token);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="user">Valor de entrada 'user'.</param>
    public void Add(AppUser user)
    {
        user.Id = Users.Count + 1;
        Users.Add(user);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="userId">Valor de entrada 'userId'.</param>
    /// <param name="now">Valor de entrada 'now'.</param>
    /// <param name="reason">Valor de entrada 'reason'.</param>
    /// <param name="except">Valor de entrada 'except'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task RevokeTokensAsync(int userId, DateTime now, RevocationReason reason, long? except = null, CancellationToken cancellationToken = default)
    {
        Tokens.Where(t => t.UserId == userId && t.RevokedAt is null && t.Id != except).ToList().ForEach(t => t.Revoke(now, reason));

        return Task.CompletedTask;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="session">Valor de entrada 'session'.</param>
    /// <param name="now">Valor de entrada 'now'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<bool> CurrentSessionAsync(Guid session, DateTime now, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Tokens.Exists(t => t.Session == session && t.IsCurrent(now)));
    }

    /// <summary>
    /// Historial de sesiones del usuario para detectar un inicio de sesión desde un navegador o equipo nuevo.
    /// </summary>
    /// <param name="userId">Usuario.</param>
    /// <param name="browser">Agente del navegador de la sesión que se abre.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Si ya tuvo sesiones y si alguna fue desde ese mismo navegador.</returns>
    public Task<(bool SessionHad, bool KnownBrowser)> BrowserHistoryAsync(int userId, string browser, CancellationToken cancellationToken = default)
    {
        var ownItems = Tokens.Where(t => t.UserId == userId).ToList();
        return Task.FromResult((ownItems.Count > 0, ownItems.Exists(t => t.Browser == browser)));
    }

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="userId">Valor de entrada 'userId'.</param>
    /// <param name="companyPublicId">Valor de entrada 'companyPublicId'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<CompanyAccess> GetAccessAsync(int userId, Guid companyPublicId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Accesses.Where(a => a.UserId == userId && a.Access.PublicId == companyPublicId).Select(a => a.Access).FirstOrDefault());
    }

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="userId">Valor de entrada 'userId'.</param>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<CompanyAccess> GetAccessAsync(int userId, int companyId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Accesses.Where(a => a.UserId == userId && a.Access.CompanyId == companyId).Select(a => a.Access).FirstOrDefault());
    }

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="userId">Valor de entrada 'userId'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<CompanyAccess> GetRecentAccessAsync(int userId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(ByUse(userId).FirstOrDefault());
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="userId">Valor de entrada 'userId'.</param>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="now">Valor de entrada 'now'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task MarkUseAsync(int userId, int companyId, DateTime now, CancellationToken cancellationToken = default)
    {
        var i = Accesses.FindIndex(a => a.UserId == userId && a.Access.CompanyId == companyId);
        if (i >= 0)
        {
            Accesses[i] = Accesses[i] with
            {
                LastUsedAt = now
            };
        }

        return Task.CompletedTask;
    }

    /// <summary>
    /// Busca la información que cumple los criterios indicados.
    /// </summary>
    /// <param name="userId">Valor de entrada 'userId'.</param>
    /// <param name="text">Texto que se utilizará en la operación.</param>
    /// <param name="top">Valor de entrada 'top'.</param>
    /// <param name="skip">Valor de entrada 'skip'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<CompanyPage> SearchCompaniesAsync(int userId, string text, int top, int skip = 0, CancellationToken cancellationToken = default)
    {
        var list = ByUse(userId)
            .Where(a => string.IsNullOrEmpty(text) || a.Ruc.Contains(text) || a.LegalName.Contains(text, StringComparison.OrdinalIgnoreCase))
            .ToList();

        return Task.FromResult(new CompanyPage([.. list.Skip(skip).Take(top)], list.Count));
    }

    /// <summary>Contraseñas anteriores guardadas.</summary>
    public List<PasswordHistory> PreviousPasswords { get; } = [];

    /// <summary>Hash de las contraseñas anteriores más recientes del usuario.</summary>
    /// <param name="userId">Usuario.</param>
    /// <param name="quantity">Cuántas.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Los hash.</returns>
    public Task<IReadOnlyList<string>> GetPreviousPasswordsAsync(int userId, int quantity, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<string> hashes = [.. PreviousPasswords.Where(c => c.UserId == userId).OrderByDescending(c => c.ReplacedAt).Take(quantity).Select(c => c.PasswordHash)];
        return Task.FromResult(hashes);
    }

    /// <summary>Guarda la contraseña reemplazada y conserva solo las más recientes.</summary>
    /// <param name="password">Contraseña reemplazada.</param>
    /// <param name="keep">Cuántas se conservan.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Tarea completada.</returns>
    public Task AddPasswordHistoryAsync(PasswordHistory password, int keep, CancellationToken cancellationToken = default)
    {
        var leftover = PreviousPasswords.Where(c => c.UserId == password.UserId).OrderByDescending(c => c.ReplacedAt).Skip(Math.Max(keep - 1, 0)).ToList();
        PreviousPasswords.RemoveAll(leftover.Contains);
        PreviousPasswords.Add(password);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        Saved++;

        return Task.CompletedTask;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="userId">Valor de entrada 'userId'.</param>
    /// <returns>El resultado de la operación.</returns>
    private IEnumerable<CompanyAccess> ByUse(int userId)
    {
        return Accesses.Where(a => a.UserId == userId)
            .OrderBy(a => a.LastUsedAt is null).ThenByDescending(a => a.LastUsedAt).ThenBy(a => a.Access.LegalName)
            .Select(a => a.Access);
    }
}