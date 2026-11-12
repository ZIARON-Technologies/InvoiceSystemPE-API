using System.Security.Claims;

using InvoiceSystemPE.Infrastructure.Seguridad;

namespace InvoiceSystemPE.WebAPI.Seguridad
{
    /// <summary>Lectura de los datos del token de acceso.</summary>
    public static class UsuarioClaims
    {
        /// <summary>IdPublico del usuario del token; null si no hay sesión.</summary>
        public static Guid? UsuarioIdPublico(this ClaimsPrincipal usuario) =>
            Guid.TryParse(usuario.FindFirst(ClaimsSesion.Usuario)?.Value, out var id) ? id : null;

        public static bool TienePermiso(this ClaimsPrincipal usuario, string permiso) =>
            usuario.HasClaim(ClaimsSesion.Permiso, permiso);
    }
}