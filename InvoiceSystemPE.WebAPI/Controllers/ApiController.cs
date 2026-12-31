using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.WebAPI.Security;

using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>Base de los controladores con acceso al usuario y la empresa de la solicitud.</summary>
[ApiController]
public abstract class ApiController : ControllerBase
{
    /// <summary>
    /// PublicId del usuario de la sesión (los endpoints que lo usan exigen [Authorize]).
    /// </summary>
    protected Guid CurrentUser
    {
        get
        {
            return User.UserPublicId() ?? Guid.Empty;
        }
    }

    /// <summary>
    /// Empresa activa de la sesión (los endpoints que la usan llevan [RequiresPermission]).
    /// </summary>
    protected int CurrentCompany
    {
        get
        {
            return HttpContext.RequestServices.GetRequiredService<ICurrentCompany>().CompanyId ?? 0;
        }
    }
}