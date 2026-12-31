using InvoiceSystemPE.Common;
using Microsoft.AspNetCore.HttpOverrides;
using System.Net;

namespace InvoiceSystemPE.WebAPI.Settings;

/// <summary>
/// Sección <c>ProxyInverso</c>: cuando la API está detrás de un proxy (Azure Front Door, App Gateway, nginx), la IP del
/// cliente y el esquema llegan en <c>X-Forwarded-For</c> / <c>X-Forwarded-Proto</c>. Solo se creen si vienen de un proxy
/// conocido; si no, cualquiera podría cambiar su IP y saltarse los límites de peticiones o falsear la auditoría.
/// </summary>
public sealed class ReverseProxyOptions
{
    /// <summary>Nombre de la sección en la configuración.</summary>
    public const string Section = "ReverseProxy";

    /// <summary>Lee las cabeceras del proxy. Apagado por defecto (la API recibe las conexiones directamente).</summary>
    public bool Enabled { get; init; }

    /// <summary>IP de los proxies confiables (por ejemplo, <c>10.0.0.4</c>).</summary>
    public string[] Proxies { get; init; } = [];

    /// <summary>Redes de los proxies confiables en notación CIDR (por ejemplo, <c>10.0.0.0/24</c>).</summary>
    public string[] Networks { get; init; } = [];

    /// <summary>
    /// Acepta las cabeceras de cualquier origen. Solo si la API no se puede alcanzar sin pasar por el proxy (por
    /// ejemplo, App Service con restricciones de acceso al Front Door); si no, deja que se falsee la IP.
    /// </summary>
    public bool TrustAnyOrigin { get; init; }

    /// <summary>Cuántos proxies hay delante de la API (cada uno agrega una IP a <c>X-Forwarded-For</c>).</summary>
    public int ForwardLimit { get; init; } = 1;

    /// <summary>
    /// Aplica la configuración a las opciones de ASP.NET Core. Falla si está habilitado sin decir en quién confiar.
    /// </summary>
    /// <param name="options">Opciones de cabeceras reenviadas.</param>
    public void Apply(ForwardedHeadersOptions options)
    {
        if (ForwardLimit < 1)
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message122);
        }

        if (!TrustAnyOrigin && Proxies.Length == 0 && Networks.Length == 0)
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message123);
        }

        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.ForwardLimit = ForwardLimit;
        options.KnownProxies.Clear();
        options.KnownIPNetworks.Clear();
        foreach (var proxy in Proxies)
        {
            options.KnownProxies.Add(IPAddress.Parse(proxy));
        }

        foreach (var red in Networks)
        {
            options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(red));
        }
    }
}