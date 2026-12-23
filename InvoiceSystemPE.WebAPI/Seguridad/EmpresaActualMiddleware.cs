using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.Seguridad;
using InvoiceSystemPE.WebAPI.Respuestas;
using System.Text.Json;

namespace InvoiceSystemPE.WebAPI.Seguridad;

/// <summary>
/// Toma la empresa del token de acceso y la fija como empresa activa de la petición (filtro de
/// <c>AppDbContext</c>). Antes comprueba que el usuario siga teniendo acceso en cada solicitud.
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
    public const string CodigoEmpresaCambiada = AppResponseCodes.CompanyChangedError;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="context">Valor de entrada 'context'.</param>
    /// <param name="empresaActual">Valor de entrada 'empresaActual'.</param>
    /// <param name="usuarios">Valor de entrada 'usuarios'.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task Invoke(HttpContext context, EmpresaActual empresaActual, IRepositorioUsuarios usuarios)
    {
        var usuarioClaim = context.User.FindFirst(ClaimsSesion.Usuario)?.Value;
        var empresaClaim = context.User.FindFirst(ClaimsSesion.Empresa)?.Value;

        if (context.User.Identity?.IsAuthenticated == true
            && context.Request.Headers.TryGetValue(CabeceraEmpresa, out var enPantalla)
            && !string.Equals(enPantalla.ToString(), empresaClaim ?? string.Empty, StringComparison.OrdinalIgnoreCase))
        {
            context.Response.StatusCode = StatusCodes.Status409Conflict;
            await context.Response.WriteAsJsonAsync(
                new ApiResponse<object>(false, null, AppResponseMessages.Error.CompanyChanged, CodigoEmpresaCambiada, messageCode: AppResponseCodes.Messages.Error.CompanyChanged),
                options: new JsonSerializerOptions(JsonSerializerDefaults.Web),
                contentType: "application/json",
                cancellationToken: context.RequestAborted);
            return;
        }

        if (context.User.Identity?.IsAuthenticated == true
            && Guid.TryParse(usuarioClaim, out var usuarioId)
            && Guid.TryParse(empresaClaim, out var empresaIdPublico))
        {
            var usuario = await usuarios.ObtenerPorIdPublicoAsync(usuarioId, context.RequestAborted);
            var acceso = usuario is { Activo: true }
                ? await usuarios.ObtenerAccesoAsync(usuario.Id, empresaIdPublico, context.RequestAborted)
                : null;

            if (acceso is not null)
            {
                empresaActual.Establecer(acceso.EmpresaId);
                foreach (var identidad in context.User.Identities)
                {
                    foreach (var permiso in identidad.FindAll(ClaimsSesion.Permiso).Where(c => !acceso.Permisos.Contains(c.Value, StringComparer.Ordinal)).ToArray())
                    {
                        identidad.TryRemoveClaim(permiso);
                    }
                }
            }
        }

        await next(context);
    }
}