using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Security;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>
/// Usuarios, sesiones y accesos a empresas. Las consultas a <see cref="CompanyUser"/> ignoran el filtro por
/// empresa activa a propósito: aquí se busca entre TODAS las empresas del usuario, siempre filtrando por él.
/// </summary>
public sealed class UserRepository(AppDbContext db) : IUserRepository
{
    /// <summary>Revoca los tokens vigentes de una sola sesión del usuario.</summary>
    public async Task RevokeSessionAsync(int userId, Guid session, DateTime now, CancellationToken cancellationToken = default)
    {
        var tokens = await db.RefreshTokens.Where(x => x.UserId == userId && x.Session == session && x.RevokedAt == null).ToListAsync(cancellationToken);
        foreach (var token in tokens)
        {
            token.Revoke(now, RevocationReason.SessionClosing);
        }
    }

    /// <summary>Recarga un token después de adquirir el bloqueo de su usuario.</summary>
    public Task ReloadTokenAsync(RefreshToken token, CancellationToken cancellationToken = default)
    {
        return db.Entry(token).ReloadAsync(cancellationToken);
    }

    /// <summary>Consume una sola vez un intervalo TOTP del secreto activo del usuario.</summary>
    public async Task<bool> ConsumeTotpIntervalAsync(AppUser user, long interval, CancellationToken cancellationToken = default)
    {
        var secret = user.ProtectedTotpSecret;
        var query = db.Users.Where(x => x.Id == user.Id && x.Active && x.MfaEnabled && x.ProtectedTotpSecret == secret
            && (x.LastAcceptedTotpInterval == null || x.LastAcceptedTotpInterval < interval));
        if (db.Database.IsRelational())
        {
            if (await query.ExecuteUpdateAsync(x => x.SetProperty(u => u.LastAcceptedTotpInterval, interval), cancellationToken) != 1)
            {
                return false;
            }

            var property = db.Entry(user).Property(x => x.LastAcceptedTotpInterval);
            property.CurrentValue = interval;
            property.OriginalValue = interval;
            property.IsModified = false;
            return true;
        }

        var current = await query.FirstOrDefaultAsync(cancellationToken);
        if (current is null)
        {
            return false;
        }

        current.LastAcceptedTotpInterval = interval;
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    /// <summary>Serializa una actualización sensible del usuario y recarga sus datos bajo bloqueo.</summary>
    public async Task<T> RunWithLockAsync<T>(AppUser user, Func<Task<T>> operation, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsRelational() && !db.Database.IsSqlServer())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message056);
        }

        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted, cancellationToken) : null;
        if (db.Database.IsSqlServer())
        {
            var exists = await db.Users.FromSql($"SELECT * FROM [Security].[AppUser] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {user.Id}").AsNoTracking().AnyAsync(cancellationToken);
            if (!exists)
            {
                throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message057);
            }

            await db.Entry(user).ReloadAsync(cancellationToken);
        }

        var result = await operation();
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return result;
    }
    /// <summary>
    /// Intercalación sin distinción de mayúsculas ni tildes, para buscar "polleria" y hallar "Pollería".
    /// </summary>
    private const string WithoutAccents = "Latin1_General_CI_AI";

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="email">Valor de entrada 'email'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<bool> ExistsEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        return db.Users.AnyAsync(u => u.Email == email, cancellationToken);
    }

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="email">Valor de entrada 'email'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<AppUser> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        return db.Users.FirstOrDefaultAsync(u => u.Email == email, cancellationToken);
    }

    /// <summary>Busca al usuario asociado a un hash de confirmación de correo.</summary>
    public Task<AppUser> GetByEmailConfirmationHashAsync(string hashToken, CancellationToken cancellationToken = default)
    {
        return db.Users.FirstOrDefaultAsync(u => u.EmailConfirmationTokenHash == hashToken, cancellationToken);
    }

    /// <summary>Busca al usuario asociado a un hash de recuperación de contraseña.</summary>
    public Task<AppUser> GetByPasswordRecoveryHashAsync(string hashToken, CancellationToken cancellationToken = default)
    {
        return db.Users.FirstOrDefaultAsync(u => u.PasswordRecoveryTokenHash == hashToken, cancellationToken);
    }

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<AppUser> GetByPublicIdAsync(Guid publicId, CancellationToken cancellationToken = default)
    {
        return db.Users.FirstOrDefaultAsync(u => u.PublicId == publicId, cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="user">Valor de entrada 'user'.</param>
    /// <param name="account">Valor de entrada 'account'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task RegisterAsync(AppUser user, Account account, CancellationToken cancellationToken = default)
    {
        db.UserAccounts.Add(new AccountUser { Account = account, User = user, IsOwner = true });
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="user">Valor de entrada 'user'.</param>
    public void Add(AppUser user)
    {
        db.Users.Add(user);
    }

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="hashToken">Valor de entrada 'hashToken'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<RefreshToken> GetTokenAsync(string hashToken, CancellationToken cancellationToken = default)
    {
        return db.RefreshTokens.Include(t => t.User).FirstOrDefaultAsync(t => t.HashToken == hashToken, cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="token">Valor de entrada 'token'.</param>
    public void AddToken(RefreshToken token)
    {
        db.RefreshTokens.Add(token);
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
    public async Task RevokeTokensAsync(int userId, DateTime now, RevocationReason reason, long? except = null, CancellationToken cancellationToken = default)
    {
        var currentItems = await db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null && t.Id != except)
            .ToListAsync(cancellationToken);
        foreach (var token in currentItems)
        {
            token.Revoke(now, reason);
        }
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
        return db.RefreshTokens.AnyAsync(t => t.Session == session && t.RevokedAt == null && t.Expires > now && t.User.Active, cancellationToken);
    }

    /// <summary>
    /// Historial de sesiones del usuario para detectar un inicio de sesión desde un navegador o equipo nuevo.
    /// </summary>
    /// <param name="userId">Usuario.</param>
    /// <param name="browser">Agente del navegador de la sesión que se abre.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Si ya tuvo sesiones y si alguna fue desde ese mismo navegador.</returns>
    public async Task<(bool SessionHad, bool KnownBrowser)> BrowserHistoryAsync(int userId, string browser, CancellationToken cancellationToken = default)
    {
        var sessions = db.RefreshTokens.AsNoTracking().Where(t => t.UserId == userId);
        if (!await sessions.AnyAsync(cancellationToken))
        {
            return (false, false);
        }

        return (true, browser is not null && await sessions.AnyAsync(t => t.Browser == browser, cancellationToken));
    }

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="userId">Valor de entrada 'userId'.</param>
    /// <param name="companyPublicId">Valor de entrada 'companyPublicId'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<CompanyAccess> GetAccessAsync(int userId, Guid companyPublicId, CancellationToken cancellationToken = default)
    {
        return AccessAsA(await PermissionCodesAsync(cancellationToken), await Project(Accesses(userId).Where(a => a.Company.PublicId == companyPublicId)).FirstOrDefaultAsync(cancellationToken));
    }

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="userId">Valor de entrada 'userId'.</param>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<CompanyAccess> GetAccessAsync(int userId, int companyId, CancellationToken cancellationToken = default)
    {
        return AccessAsA(await PermissionCodesAsync(cancellationToken), await Project(Accesses(userId).Where(a => a.CompanyId == companyId)).FirstOrDefaultAsync(cancellationToken));
    }

    /// <summary>
    /// Obtiene la información solicitada.
    /// </summary>
    /// <param name="userId">Valor de entrada 'userId'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<CompanyAccess> GetRecentAccessAsync(int userId, CancellationToken cancellationToken = default)
    {
        return AccessAsA(await PermissionCodesAsync(cancellationToken), await Project(ByUse(Accesses(userId))).FirstOrDefaultAsync(cancellationToken));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="userId">Valor de entrada 'userId'.</param>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="now">Valor de entrada 'now'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task MarkUseAsync(int userId, int companyId, DateTime now, CancellationToken cancellationToken = default)
    {
        var access = await db.UserCompanies.IgnoreQueryFilters()
            .FirstOrDefaultAsync(a => a.UserId == userId && a.CompanyId == companyId, cancellationToken);
        access?.LastUsedAt = now;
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
    public async Task<CompanyPage> SearchCompaniesAsync(int userId, string text, int top, int skip = 0, CancellationToken cancellationToken = default)
    {
        var query = Accesses(userId);
        if (!string.IsNullOrWhiteSpace(text))
        {
            var pattern = $"%{EscapeLike(text)}%";
            var searched = text.Trim().ToUpperInvariant();
            // La intercalación sin tildes es de SQL Server; la base en memoria de las pruebas compara en mayúsculas.
            query = db.Database.IsRelational()
                ? query.Where(a =>
                    EF.Functions.Like(a.Company.Ruc, pattern)
                    || EF.Functions.Like(EF.Functions.Collate(a.Company.LegalName, WithoutAccents), pattern))
                : query.Where(a => a.Company.Ruc.Contains(searched) || a.Company.LegalName.Contains(searched, StringComparison.CurrentCultureIgnoreCase));
        }

        var total = await query.CountAsync(cancellationToken);
        var rows = await Project(ByUse(query).Skip(skip).Take(top)).ToListAsync(cancellationToken);

        var codes = await PermissionCodesAsync(cancellationToken);

        return new CompanyPage([.. rows.Select(f => AccessAsA(codes, f))], total);
    }

    /// <summary>Hash de las contraseñas anteriores más recientes del usuario.</summary>
    /// <param name="userId">Usuario.</param>
    /// <param name="quantity">Cuántas, de la más reciente a la más antigua.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Los hash encontrados.</returns>
    public async Task<IReadOnlyList<string>> GetPreviousPasswordsAsync(int userId, int quantity, CancellationToken cancellationToken = default)
    {
        return await db.PreviousPasswords.AsNoTracking()
            .Where(c => c.UserId == userId)
            .OrderByDescending(c => c.ReplacedAt)
            .ThenByDescending(c => c.Id)
            .Take(quantity)
            .Select(c => c.PasswordHash)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Guarda la contraseña que se reemplaza y borra las más antiguas, para conservar solo <paramref name="keep"/>
    /// (contando la que se agrega). Los cambios se guardan con <see cref="SaveChangesAsync"/>.
    /// </summary>
    /// <param name="password">Contraseña reemplazada.</param>
    /// <param name="keep">Cuántas contraseñas anteriores se conservan.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Tarea que termina cuando quedan marcadas para guardar.</returns>
    public async Task AddPasswordHistoryAsync(PasswordHistory password, int keep, CancellationToken cancellationToken = default)
    {
        var leftover = await db.PreviousPasswords
            .Where(c => c.UserId == password.UserId)
            .OrderByDescending(c => c.ReplacedAt)
            .ThenByDescending(c => c.Id)
            .Skip(Math.Max(keep - 1, 0))
            .ToListAsync(cancellationToken);
        db.PreviousPasswords.RemoveRange(leftover);
        db.PreviousPasswords.Add(password);
    }

    /// <summary>
    /// Guarda en la base los cambios pendientes del usuario y sus datos relacionados.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Tarea que termina cuando se guardan los cambios.</returns>
    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Accesos activos del usuario a empresas activas.
    /// </summary>
    /// <param name="userId">Valor de entrada 'userId'.</param>
    /// <returns>El resultado de la operación.</returns>
    private IQueryable<CompanyUser> Accesses(int userId)
    {
        return db.UserCompanies.IgnoreQueryFilters()
            .Where(a => a.UserId == userId && a.User.Active && a.Active && a.VoidedAt == null && a.Company.Active && a.Company.Account.Active);
    }

    /// <summary>
    /// Las usadas más recientemente primero; las nunca usadas, por razón social.
    /// </summary>
    /// <param name="query">Valor de entrada 'query'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static IOrderedQueryable<CompanyUser> ByUse(IQueryable<CompanyUser> query)
    {
        return query.OrderBy(a => a.LastUsedAt == null).ThenByDescending(a => a.LastUsedAt).ThenBy(a => a.Company.LegalName);
    }

    private sealed record AccessRow(int CompanyId, Guid PublicId, string Ruc, string LegalName, string Role, bool IsAdmin, List<string> Permissions,
        bool IsOwner, bool CompleteSettings);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="query">Valor de entrada 'query'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static IQueryable<AccessRow> Project(IQueryable<CompanyUser> query)
    {
        return query.Select(a => new AccessRow(a.CompanyId, a.Company.PublicId, a.Company.Ruc, a.Company.LegalName,
            a.Role.Name, a.Role.IsAdmin, a.Role.Permissions.Select(p => p.Permission).ToList(),
            a.Company.Account.Users.Any(u => u.UserId == a.UserId && u.IsOwner),
            a.Company.Series.Any(s => s.Active) && a.Company.Credential != null && a.Company.Credential.SolUser != null
                && a.Company.Credential.SolPasswordSecret != null && a.Company.Credential.CertificateSecret != null
                && a.Company.Credential.CertificateExpiresAt != null));
    }

    /// <summary>
    /// Códigos de todos los permisos de empresa (tabla <c>Security.Permission</c>), en el orden de la pantalla.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Los códigos.</returns>
    private async Task<List<string>> PermissionCodesAsync(CancellationToken cancellationToken)
    {
        return await db.Permissions.AsNoTracking()
            .OrderBy(p => p.PermissionGroup.SortOrder).ThenBy(p => p.SortOrder)
            .Select(p => p.Code)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// El perfil administrador tiene todos los permisos, también los que se agreguen después.
    /// </summary>
    /// <param name="codes">Códigos de todos los permisos de empresa, en orden.</param>
    /// <param name="f">Valor de entrada 'f'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static CompanyAccess AccessAsA(IReadOnlyList<string> codes, AccessRow f)
    {
        if (f is null)
        {
            return null;
        }

        IReadOnlyList<string> permissions = f.IsAdmin ? codes : [.. codes.Where(f.Permissions.Contains)];

        return new CompanyAccess(f.CompanyId, f.PublicId, f.Ruc, f.LegalName, f.Role, permissions)
        {
            IsOwner = f.IsOwner,
            CompleteSettings = f.CompleteSettings
        };
    }

    /// <summary>
    /// Evita que %, _ o [ escritos por el usuario actúen como comodines.
    /// </summary>
    /// <param name="text">Texto que se utilizará en la operación.</param>
    /// <returns>El resultado de la operación.</returns>
    private static string EscapeLike(string text)
    {
        return text.Replace("[", "[[]", StringComparison.Ordinal).Replace("%", "[%]", StringComparison.Ordinal).Replace("_", "[_]", StringComparison.Ordinal);
    }
}