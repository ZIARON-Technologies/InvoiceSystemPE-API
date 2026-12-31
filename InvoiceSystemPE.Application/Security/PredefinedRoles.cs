using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Application.Security;

/// <summary>
/// Perfiles con los que nace cada cuenta, copiados de los perfiles predefinidos de la base
/// (<c>Security.RoleTemplate</c>). Cada cuenta los puede editar después sin afectar a las demás.
/// </summary>
public static class PredefinedRoles
{
    /// <summary>
    /// Crea los perfiles de una cuenta nueva a partir de los perfiles predefinidos.
    /// </summary>
    /// <param name="templates">Perfiles predefinidos, con los textos en el idioma del titular.</param>
    /// <returns>Los perfiles de la cuenta.</returns>
    public static List<Role> Create(IReadOnlyList<RoleTemplateOption> templates)
    {
        ArgumentNullException.ThrowIfNull(templates);

        return [.. templates.Select(t => new Role
        {
            Name = t.Name,
            Description = t.Description,
            IsAdmin = t.IsAdmin,
            IsPredefined = true,
            Permissions = t.IsAdmin ? [] : [.. t.Permissions.Select(code => new RolePermission { Permission = code })],
        })];
    }

    /// <summary>
    /// Agrega los perfiles predefinidos a una cuenta que todavía no tiene ninguno.
    /// </summary>
    /// <param name="account">Cuenta que se completa.</param>
    /// <param name="templates">Perfiles predefinidos, con los textos en el idioma del titular.</param>
    public static void Complete(Account account, IReadOnlyList<RoleTemplateOption> templates)
    {
        ArgumentNullException.ThrowIfNull(account);
        if (account.Roles.Any(r => r.IsPredefined))
        {
            return;
        }

        foreach (var role in Create(templates))
        {
            account.Roles.Add(role);
        }
    }
}