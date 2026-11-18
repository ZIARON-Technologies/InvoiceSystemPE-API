using InvoiceSystemPE.Domain.Interfaces;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace InvoiceSystemPE.WebAPI.Seguridad
{
    /// <summary>
    /// Exige sesión, una empresa activa y el permiso indicado en ella (claims <c>permiso</c> del token).
    /// Con varios permisos en el mismo atributo basta tener uno; varios atributos se exigen todos.
    /// Sin permiso responde 403 con un mensaje claro.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
    public sealed class RequierePermisoAttribute(params string[] permisos) : Attribute, IAuthorizationFilter
    {
        /// <summary>
        /// Permisos aceptados (basta uno).
        /// </summary>
        public IReadOnlyList<string> Permisos { get; } = permisos;

        /// <inheritdoc />
        /// <param name="context">Valor de entrada 'context'.</param>
        public void OnAuthorization(AuthorizationFilterContext context)
        {
            var usuario = context.HttpContext.User;
            if (usuario.Identity?.IsAuthenticated != true)
            {
                context.Result = new UnauthorizedResult();
                return;
            }

            var empresa = context.HttpContext.RequestServices.GetRequiredService<IEmpresaActual>();
            if (empresa.EmpresaId is null)
            {
                context.Result = Prohibido("Primero elige o registra una empresa.");
                return;
            }

            if (!Permisos.Any(usuario.TienePermiso))
            {
                context.Result = Prohibido("Tu perfil no tiene permiso para hacer esto. Pídeselo al administrador de la empresa.");
            }
        }

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        /// <param name="titulo">Valor de entrada 'titulo'.</param>
        /// <returns>El resultado de la operación.</returns>
        private static ObjectResult Prohibido(string titulo)
        {
            return new(new ProblemDetails { Status = StatusCodes.Status403Forbidden, Title = titulo })
            {
                StatusCode = StatusCodes.Status403Forbidden
            };
        }
    }
}