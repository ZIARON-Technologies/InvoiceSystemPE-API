using InvoiceSystemPE.Infrastructure.Security;
using System.Security.Claims;

namespace InvoiceSystemPE.WebAPI.Security;

/// <summary>
/// Lectura de los datos del token de acceso.
/// </summary>
public static class ClaimUser
{
    /// <summary>
    /// PublicId del usuario del token; null si no hay sesión.
    /// </summary>
    /// <param name="user">Valor de entrada 'user'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static Guid? UserPublicId(this ClaimsPrincipal user)
    {
        return Guid.TryParse(user.FindFirst(SessionClaims.User)?.Value, out var id) ? id : null;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="user">Valor de entrada 'user'.</param>
    /// <param name="permission">Valor de entrada 'permission'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static bool HasPermission(this ClaimsPrincipal user, string permission)
    {
        return user.HasClaim(SessionClaims.Permission, permission);
    }
}