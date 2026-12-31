using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.WebAPI.Security;

/// <summary>IP, navegador, seguimiento y usuario de la solicitud web actual.</summary>
public sealed class HttpCurrentClient(IHttpContextAccessor accessor) : ICurrentClient
{
    /// <summary>Representación sin información sensible.</summary>
    public string Ip => accessor.HttpContext?.Connection.RemoteIpAddress?.ToString();

    /// <summary>Representación sin información sensible.</summary>
    public string Browser => accessor.HttpContext?.Request.Headers.UserAgent.ToString() is { Length: > 0 } agent ? agent : null;

    /// <summary>Identificador de seguimiento de la solicitud o del ciclo actual (el mismo que se muestra en un error 500).</summary>
    /// <remarks>Es el mismo código de seguimiento que ve el usuario en un error 500.</remarks>
    public string Correlation => accessor.HttpContext?.TraceIdentifier;

    /// <remarks>Sale siempre del token validado, nunca de datos enviados por el cliente.</remarks>
    /// <remarks>Sale siempre del token validado, nunca de datos enviados por el cliente.</remarks>
    public Guid? UserPublicId => accessor.HttpContext?.User.UserPublicId();
}