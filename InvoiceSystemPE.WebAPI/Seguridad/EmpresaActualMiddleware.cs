using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.Seguridad;

using Microsoft.AspNetCore.Mvc;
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
        /// <summary>Cabecera con el IdPublico de la empresa que ve el usuario en pantalla.</summary>
        public const string CabeceraEmpresa = "X-Empresa";

        /// <summary>Código del 409 cuando la empresa de la pantalla no es la de la sesión.</summary>
        public const string CodigoEmpresaCambiada = "empresa-cambiada";

        private static readonly TimeSpan Duracion = TimeSpan.FromMinutes(1);

        public async Task Invoke(HttpContext context, EmpresaActual empresaActual, IRepositorioUsuarios usuarios, IMemoryCache cache)
        {
            var usuarioClaim = context.User.FindFirst(ClaimsSesion.Usuario)?.Value;
            var empresaClaim = context.User.FindFirst(ClaimsSesion.Empresa)?.Value;

            if (context.User.Identity?.IsAuthenticated == true
                && context.Request.Headers.TryGetValue(CabeceraEmpresa, out var enPantalla)
                && !string.Equals(enPantalla.ToString(), empresaClaim ?? string.Empty, StringComparison.OrdinalIgnoreCase))
            {
                var problema = new ProblemDetails
                {
                    Status = StatusCodes.Status409Conflict,
                    Title = "Cambiaste de empresa en otra pestaña. Revisa los datos de la pantalla antes de continuar: no se guardó nada."
                };
                problema.Extensions["codigo"] = CodigoEmpresaCambiada;
                context.Response.StatusCode = StatusCodes.Status409Conflict;
                await context.Response.WriteAsJsonAsync(problema, options: null, contentType: "application/problem+json");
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