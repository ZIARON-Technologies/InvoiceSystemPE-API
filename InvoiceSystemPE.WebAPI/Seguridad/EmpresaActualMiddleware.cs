using System.Text.Json;

using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.Seguridad;
using InvoiceSystemPE.WebAPI.Respuestas;

using Microsoft.Extensions.Caching.Memory;

namespace InvoiceSystemPE.WebAPI.Seguridad
{
    /// <summary>
    /// Toma la empresa del token de acceso y la fija como empresa activa de la petición (filtro de
    /// <c>AppDbContext</c>). Antes comprueba que el usuario siga teniendo acceso; el resultado se guarda un minuto.
    /// <para>
    /// Varias pestañas: el frontend manda en <see cref="CabeceraEmpresa"/> la empresa que muestra la pantalla. Si no
    /// es la del token (se cambió de empresa en otra pestaña), responde 409 con <c>codigo = "empresa-cambiada"</c> y
    /// no ejecuta nada: así una venta nunca se registra en otra empresa.
    /// </para>
    /// </summary>
    public class EmpresaActualMiddleware(RequestDelegate next)
    {
        /// <summary>
        /// Cabecera con el IdPublico de la empresa que ve el usuario en pantalla.
        /// </summary>
        public const string CabeceraEmpresa = "X-Empresa";

        /// <summary>
        /// Código del 409 cuando la empresa de la pantalla no es la de la sesión.
        /// </summary>
        public const string CodigoEmpresaCambiada = "empresa-cambiada";

        /// <summary>
        /// Almacena el estado asociado a Duracion.
        /// </summary>
        private static readonly TimeSpan Duracion = TimeSpan.FromMinutes(1);

        /// <summary>
        /// Ejecuta la operación correspondiente.
        /// </summary>
        /// <param name="context">Valor de entrada 'context'.</param>
        /// <param name="empresaActual">Valor de entrada 'empresaActual'.</param>
        /// <param name="usuarios">Valor de entrada 'usuarios'.</param>
        /// <param name="cache">Valor de entrada 'cache'.</param>
        /// <returns>El resultado de la operación.</returns>
        public async Task Invoke(HttpContext context, EmpresaActual empresaActual, IRepositorioUsuarios usuarios, IMemoryCache cache)
        {
            var usuarioClaim = context.User.FindFirst(ClaimsSesion.Usuario)?.Value;
            var empresaClaim = context.User.FindFirst(ClaimsSesion.Empresa)?.Value;

            if (context.User.Identity?.IsAuthenticated == true
                && context.Request.Headers.TryGetValue(CabeceraEmpresa, out var enPantalla)
                && !string.Equals(enPantalla.ToString(), empresaClaim ?? string.Empty, StringComparison.OrdinalIgnoreCase))
            {
                context.Response.StatusCode = StatusCodes.Status409Conflict;
                await context.Response.WriteAsJsonAsync(
                    new ApiResponse<object>(false, null, "Cambiaste de empresa en otra pestaña. Revisa los datos de la pantalla antes de continuar: no se guardó nada.", CodigoEmpresaCambiada),
                    options: new JsonSerializerOptions(JsonSerializerDefaults.Web),
                    contentType: "application/json");
                return;
            }

            if (context.User.Identity?.IsAuthenticated == true
                && Guid.TryParse(usuarioClaim, out var usuarioId)
                && Guid.TryParse(empresaClaim, out var empresaIdPublico))
            {
                var empresaId = await cache.GetOrCreateAsync($"acceso:{usuarioId}:{empresaIdPublico}", async entrada =>
                {
                    entrada.AbsoluteExpirationRelativeToNow = Duracion;
                    var usuario = await usuarios.ObtenerPorIdPublicoAsync(usuarioId, context.RequestAborted);
                    if (usuario is not { Activo: true })
                    {
                        return (int?)null;
                    }

                    return (await usuarios.ObtenerAccesoAsync(usuario.Id, empresaIdPublico, context.RequestAborted))?.EmpresaId;
                });

                if (empresaId is { } id)
                {
                    empresaActual.Establecer(id);
                }
            }

            await next(context);
        }
    }
}