using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.WebAPI.Seguridad
{
    /// <summary>IP y navegador de la solicitud web actual.</summary>
    public sealed class ClienteHttp(IHttpContextAccessor accesor) : IClienteActual
    {
        /// <inheritdoc />
        public string Ip => accesor.HttpContext?.Connection.RemoteIpAddress?.ToString();

        /// <inheritdoc />
        public string Navegador => accesor.HttpContext?.Request.Headers.UserAgent.ToString() is { Length: > 0 } agente ? agente : null;
    }
}