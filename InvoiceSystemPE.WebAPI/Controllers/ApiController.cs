using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.WebAPI.Seguridad;

using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>Base de los controladores con acceso al usuario y la empresa de la solicitud.</summary>
[ApiController]
public abstract class ApiController : ControllerBase
{
    /// <summary>
    /// IdPublico del usuario de la sesión (los endpoints que lo usan exigen [Authorize]).
    /// </summary>
    protected Guid UsuarioActual
    {
        get
        {
            return User.UsuarioIdPublico() ?? Guid.Empty;
        }
    }

    /// <summary>
    /// Empresa activa de la sesión (los endpoints que la usan llevan [RequierePermiso]).
    /// </summary>
    protected int EmpresaActual
    {
        get
        {
            return HttpContext.RequestServices.GetRequiredService<IEmpresaActual>().EmpresaId ?? 0;
        }
    }
}