using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Security;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Emite los tokens de acceso (JWT) de corta duración.
/// </summary>
public interface ITokenIssuer
{
    /// <summary>
    /// Token para el usuario; si trabaja con una empresa, lleva la empresa, su perfil y sus permisos. Si el usuario
    /// debe cambiar su contraseña, el token solo sirve para eso.
    /// </summary>
    /// <param name="user">Usuario de la sesión.</param>
    /// <param name="company">Empresa activa, o null si aún no eligió (o no tiene) una.</param>
    /// <param name="session">Identificador de la sesión (<see cref="RefreshToken.Session"/>), para cerrarla al instante.</param>
    /// <param name="reauthenticatedAt">
    /// Momento (UTC) en que el usuario volvió a confirmar su contraseña, si el token se emite por una
    /// reautenticación; habilita las acciones críticas por unos minutos.
    /// </param>
    /// <returns>El resultado de la operación.</returns>
    AccessToken Issue(AppUser user, CompanyAccess company, Guid session, DateTime? reauthenticatedAt = null);
}