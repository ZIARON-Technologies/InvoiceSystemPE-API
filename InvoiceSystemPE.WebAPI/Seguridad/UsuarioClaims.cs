using System.Security.Claims;

using InvoiceSystemPE.Infrastructure.Seguridad;

namespace InvoiceSystemPE.WebAPI.Seguridad
{
    /// <summary>
    /// Lectura de los datos del token de acceso.
    /// </summary>
    public static class UsuarioClaims
    {
        /// <summary>
        /// IdPublico del usuario del token; null si no hay sesión.
        /// </summary>
        /// <param name="usuario">Valor de entrada 'usuario'.</param>
        /// <returns>El resultado de la operación.</returns>
        public static Guid? UsuarioIdPublico(this ClaimsPrincipal usuario)
        {
            return Guid.TryParse(usuario.FindFirst(ClaimsSesion.Usuario)?.Value, out var id) ? id : null;
        }

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        /// <param name="usuario">Valor de entrada 'usuario'.</param>
        /// <param name="permiso">Valor de entrada 'permiso'.</param>
        /// <returns>El resultado de la operación.</returns>
        public static bool TienePermiso(this ClaimsPrincipal usuario, string permiso)
        {
            return usuario.HasClaim(ClaimsSesion.Permiso, permiso);
        }
    }
}