using System.Net;

using Microsoft.AspNetCore.HttpOverrides;

namespace InvoiceSystemPE.WebAPI.Configuracion
{
    /// <summary>
    /// Sección <c>ProxyInverso</c>: cuando la API está detrás de un proxy (Azure Front Door, App Gateway, nginx), la IP del
    /// cliente y el esquema llegan en <c>X-Forwarded-For</c> / <c>X-Forwarded-Proto</c>. Solo se creen si vienen de un proxy
    /// conocido; si no, cualquiera podría cambiar su IP y saltarse los límites de peticiones o falsear la auditoría.
    /// </summary>
    public sealed class OpcionesProxyInverso
    {
        /// <summary>Nombre de la sección en la configuración.</summary>
        public const string Seccion = "ProxyInverso";

        /// <summary>Lee las cabeceras del proxy. Apagado por defecto (la API recibe las conexiones directamente).</summary>
        public bool Habilitado { get; init; }

        /// <summary>IP de los proxies confiables (por ejemplo, <c>10.0.0.4</c>).</summary>
        public string[] Proxies { get; init; } = [];

        /// <summary>Redes de los proxies confiables en notación CIDR (por ejemplo, <c>10.0.0.0/24</c>).</summary>
        public string[] Redes { get; init; } = [];

        /// <summary>
        /// Acepta las cabeceras de cualquier origen. Solo si la API no se puede alcanzar sin pasar por el proxy (por
        /// ejemplo, App Service con restricciones de acceso al Front Door); si no, deja que se falsee la IP.
        /// </summary>
        public bool ConfiarEnCualquierOrigen { get; init; }

        /// <summary>Cuántos proxies hay delante de la API (cada uno agrega una IP a <c>X-Forwarded-For</c>).</summary>
        public int LimiteSaltos { get; init; } = 1;

        /// <summary>
        /// Aplica la configuración a las opciones de ASP.NET Core. Falla si está habilitado sin decir en quién confiar.
        /// </summary>
        /// <param name="opciones">Opciones de cabeceras reenviadas.</param>
        public void Aplicar(ForwardedHeadersOptions opciones)
        {
            if (LimiteSaltos < 1)
            {
                throw new InvalidOperationException("ProxyInverso:LimiteSaltos debe ser 1 o más.");
            }

            if (!ConfiarEnCualquierOrigen && Proxies.Length == 0 && Redes.Length == 0)
            {
                throw new InvalidOperationException("ProxyInverso está habilitado: indica sus Proxies o Redes confiables (o ConfiarEnCualquierOrigen si la API solo se alcanza a través del proxy).");
            }

            opciones.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            opciones.ForwardLimit = LimiteSaltos;
            opciones.KnownProxies.Clear();
            opciones.KnownIPNetworks.Clear();
            foreach (var proxy in Proxies)
            {
                opciones.KnownProxies.Add(IPAddress.Parse(proxy));
            }

            foreach (var red in Redes)
            {
                opciones.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(red));
            }
        }
    }
}