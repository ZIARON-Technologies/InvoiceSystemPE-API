using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;

using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

/// <summary>
/// Perfiles y accesos. Las consultas a <see cref="CompanyUser"/> filtran siempre por la empresa recibida
/// (la empresa activa de la sesión) y por eso ignoran el filtro global.
/// </summary>
public sealed class SecurityRepository(AppDbContext db) : ISecurityRepository
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<int?> CompanyAccountAsync(int companyId, CancellationToken cancellationToken = default)
    {
        return db.Companies.Where(e => e.Id == companyId && e.Active && e.Account.Active).Select(e => (int?)e.AccountId).FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="accountId">Valor de entrada 'accountId'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<List<Role>> RolesAsync(int accountId, CancellationToken cancellationToken = default)
    {
        return db.Roles.Include(p => p.Permissions).Where(p => p.AccountId == accountId)
            .OrderByDescending(p => p.IsAdmin).ThenBy(p => p.Name)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="accountId">Valor de entrada 'accountId'.</param>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<Role> RoleAsync(int accountId, Guid publicId, CancellationToken cancellationToken = default)
    {
        return db.Roles.Include(p => p.Permissions).FirstOrDefaultAsync(p => p.AccountId == accountId && p.PublicId == publicId, cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="accountId">Valor de entrada 'accountId'.</param>
    /// <param name="name">Valor de entrada 'name'.</param>
    /// <param name="except">Valor de entrada 'except'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<bool> ExistsRoleNameAsync(int accountId, string name, int? except, CancellationToken cancellationToken = default)
    {
        return db.Roles.AnyAsync(p => p.AccountId == accountId && p.Name == name && p.Id != except, cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="accountId">Valor de entrada 'accountId'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<Dictionary<int, int>> UsesByRoleAsync(int accountId, CancellationToken cancellationToken = default)
    {
        return db.UserCompanies.IgnoreQueryFilters()
            .Where(a => a.Role.AccountId == accountId && a.VoidedAt == null)
            .GroupBy(a => a.RoleId)
            .Select(g => new { g.Key, Quantity = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Quantity, cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="role">Valor de entrada 'role'.</param>
    public void AddRole(Role role)
    {
        db.Roles.Add(role);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="role">Valor de entrada 'role'.</param>
    public void RemoveRole(Role role)
    {
        db.Roles.Remove(role);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="permission">Valor de entrada 'permission'.</param>
    public void RemovePermission(RolePermission permission)
    {
        db.RolePermissions.Remove(permission);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<List<CompanyUser>> AccessesAsync(int companyId, CancellationToken cancellationToken = default)
    {
        return db.UserCompanies.IgnoreQueryFilters()
            .Include(a => a.User).Include(a => a.Role)
            .Where(a => a.CompanyId == companyId && a.VoidedAt == null)
            .OrderBy(a => a.User.Names).ThenBy(a => a.User.PaternalSurname).ThenBy(a => a.User.MaternalSurname)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="userPublicId">Valor de entrada 'userPublicId'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<CompanyUser> AccessAsync(int companyId, Guid userPublicId, CancellationToken cancellationToken = default)
    {
        return db.UserCompanies.IgnoreQueryFilters()
            .Include(a => a.User).Include(a => a.Role)
            .FirstOrDefaultAsync(a => a.CompanyId == companyId && a.VoidedAt == null && a.User.PublicId == userPublicId, cancellationToken);
    }

    /// <summary>Acceso dado de baja (para reactivarlo al volver a dar acceso), o null.</summary>
    /// <param name="companyId">Empresa.</param>
    /// <param name="userId">Usuario.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>La fila de baja, o null.</returns>
    public Task<CompanyUser> VoidingGivenAccessAsync(int companyId, int userId, CancellationToken cancellationToken = default)
    {
        return db.UserCompanies.IgnoreQueryFilters()
            .FirstOrDefaultAsync(a => a.CompanyId == companyId && a.UserId == userId && a.VoidedAt != null, cancellationToken);
    }

    /// <summary>
    /// De los usuarios dados, los que un administrador de la cuenta puede restablecer: no son dueños ni miembros de
    /// ninguna cuenta y todos sus accesos son de empresas de esta cuenta.
    /// </summary>
    /// <param name="accountId">Cuenta dueña de la empresa activa.</param>
    /// <param name="userIds">Usuarios a revisar.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Los identificadores administrables.</returns>
    public async Task<HashSet<int>> ManageableAsync(int accountId, IReadOnlyCollection<int> userIds, CancellationToken cancellationToken = default)
    {
        // Solo las personas que no son dueñas ni miembros de una cuenta y cuyos accesos (vigentes o de baja) son todos
        // de empresas de esta cuenta: así un administrador nunca restablece la cuenta de alguien que trabaja para otros.
        var ids = await db.Users.IgnoreQueryFilters().AsNoTracking()
            .Where(u => userIds.Contains(u.Id)
                && !u.Accounts.Any()
                && u.Companies.All(a => a.Company.AccountId == accountId))
            .Select(u => u.Id)
            .ToListAsync(cancellationToken);

        return [.. ids];
    }

    /// <summary>Comprueba si existen accesos históricos o vigentes que usan el perfil.</summary>
    /// <param name="roleId">Perfil.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Indica si existe algún acceso vinculado.</returns>
    public Task<bool> HasHistoricalAccessesAsync(int roleId, CancellationToken cancellationToken = default)
    {
        return db.UserCompanies.IgnoreQueryFilters().AnyAsync(a => a.RoleId == roleId, cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="companyId">Identificador interno de la empresa activa.</param>
    /// <param name="userId">Valor de entrada 'userId'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<bool> HasAccessAsync(int companyId, int userId, CancellationToken cancellationToken = default)
    {
        return db.UserCompanies.IgnoreQueryFilters().AnyAsync(a => a.CompanyId == companyId && a.UserId == userId && a.VoidedAt == null, cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="access">Valor de entrada 'access'.</param>
    public void AddAccess(CompanyUser access)
    {
        db.UserCompanies.Add(access);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return db.SaveChangesAsync(cancellationToken);
    }
}