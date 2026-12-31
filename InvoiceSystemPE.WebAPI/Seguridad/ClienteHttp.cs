using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.WebAPI.Seguridad;

/// <summary>IP, navegador, seguimiento y usuario de la solicitud web actual.</summary>
public sealed class ClienteHttp(IHttpContextAccessor accesor) : IClienteActual
{
    /// <inheritdoc />
    public string Ip => accesor.HttpContext?.Connection.RemoteIpAddress?.ToString();

    /// <inheritdoc />
    public string Navegador => accesor.HttpContext?.Request.Headers.UserAgent.ToString() is { Length: > 0 } agente ? agente : null;

    /// <inheritdoc />
    /// <remarks>Es el mismo código de seguimiento que ve el usuario en un error 500.</remarks>
    public string Correlacion => accesor.HttpContext?.TraceIdentifier;

    /// <inheritdoc />
    /// <remarks>Sale siempre del token validado, nunca de datos enviados por el cliente.</remarks>
    public Guid? UsuarioIdPublico => accesor.HttpContext?.User.UsuarioIdPublico();
}