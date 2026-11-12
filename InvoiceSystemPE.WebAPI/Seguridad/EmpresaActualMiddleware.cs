using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.Seguridad;

using Microsoft.Extensions.Caching.Memory;

namespace InvoiceSystemPE.WebAPI.Seguridad
{
    /// <summary>
    /// Toma la empresa del token de acceso y la fija como empresa activa de la petición (filtro de
    /// <c>AppDbContext</c>). Antes comprueba que el usuario siga teniendo acceso; el resultado se guarda un minuto.
    /// </summary>
    public class EmpresaActualMiddleware(RequestDelegate next)
    {
        private static readonly TimeSpan Duracion = TimeSpan.FromMinutes(1);

        public async Task Invoke(HttpContext context, EmpresaActual empresaActual, IRepositorioUsuarios usuarios, IMemoryCache cache)
        {
            var usuarioClaim = context.User.FindFirst(ClaimsSesion.Usuario)?.Value;
            var empresaClaim = context.User.FindFirst(ClaimsSesion.Empresa)?.Value;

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