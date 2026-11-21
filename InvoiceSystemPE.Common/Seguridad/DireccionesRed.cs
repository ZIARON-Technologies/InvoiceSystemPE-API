using System.Net;
using System.Net.Sockets;

namespace InvoiceSystemPE.Common.Seguridad;

/// <summary>
/// Reglas para las direcciones a las que el sistema se conecta por su cuenta (webhooks y cualquier URL que indique un
/// cliente): solo direcciones públicas de internet. Evita que alguien use el servidor para llegar a su red interna o
/// a los metadatos de la nube (SSRF).
/// </summary>
public static class DireccionesRed
{
    /// <summary>
    /// Rangos IPv4 que no son de internet: red propia, loopback, enlace local (metadatos de la nube), CGNAT,
    /// documentación, pruebas, multicast y reservados.
    /// </summary>
    private static readonly (uint Red, int Prefijo)[] RangosIpv4 =
    [
        (0x00000000, 8),   // 0.0.0.0/8
        (0x0A000000, 8),   // 10.0.0.0/8
        (0x64400000, 10),  // 100.64.0.0/10 (CGNAT)
        (0x7F000000, 8),   // 127.0.0.0/8
        (0xA9FE0000, 16),  // 169.254.0.0/16 (enlace local y metadatos de la nube)
        (0xAC100000, 12),  // 172.16.0.0/12
        (0xC0000000, 24),  // 192.0.0.0/24
        (0xC0000200, 24),  // 192.0.2.0/24
        (0xC0A80000, 16),  // 192.168.0.0/16
        (0xC6120000, 15),  // 198.18.0.0/15
        (0xC6336400, 24),  // 198.51.100.0/24
        (0xCB007100, 24),  // 203.0.113.0/24
        (0xE0000000, 4),   // 224.0.0.0/4 (multicast)
        (0xF0000000, 4)    // 240.0.0.0/4 (reservado y difusión)
    ];

    /// <summary>
    /// Sufijos de nombres que solo existen dentro de una red local.
    /// </summary>
    private static readonly string[] SufijosLocales = [".localhost", ".local", ".internal", ".home.arpa", ".lan", ".intranet"];

    /// <summary>
    /// Indica si la dirección es pública (de internet). Las IPv4 mapeadas en IPv6 se evalúan como IPv4.
    /// </summary>
    /// <param name="direccion">Dirección resuelta o escrita.</param>
    /// <returns>True si se puede usar para una conexión saliente.</returns>
    public static bool EsPublica(IPAddress direccion)
    {
        ArgumentNullException.ThrowIfNull(direccion);
        if (direccion.IsIPv4MappedToIPv6)
        {
            direccion = direccion.MapToIPv4();
        }

        return direccion.AddressFamily switch
        {
            AddressFamily.InterNetwork => EsPublicaIpv4(direccion),
            AddressFamily.InterNetworkV6 => EsPublicaIpv6(direccion),
            _ => false
        };
    }

    /// <summary>
    /// Revisión rápida del nombre de una URL antes de guardarla: rechaza IPs no públicas escritas tal cual y nombres
    /// locales. La revisión definitiva se hace al conectar, con la IP ya resuelta.
    /// </summary>
    /// <param name="host">Nombre o IP de la URL.</param>
    /// <returns>True si el nombre puede ser de internet.</returns>
    public static bool EsHostPublico(string host)
    {
        if (string.IsNullOrWhiteSpace(host))
        {
            return false;
        }

        var limpio = host.Trim().TrimEnd('.').Trim('[', ']');
        if (IPAddress.TryParse(limpio, out var direccion))
        {
            return EsPublica(direccion);
        }

        return !limpio.Equals("localhost", StringComparison.OrdinalIgnoreCase)
            && limpio.Contains('.', StringComparison.Ordinal)
            && !SufijosLocales.Any(s => limpio.EndsWith(s, StringComparison.OrdinalIgnoreCase));
    }

    private static bool EsPublicaIpv4(IPAddress direccion)
    {
        var bytes = direccion.GetAddressBytes();
        var valor = ((uint)bytes[0] << 24) | ((uint)bytes[1] << 16) | ((uint)bytes[2] << 8) | bytes[3];
        foreach (var (red, prefijo) in RangosIpv4)
        {
            var mascara = uint.MaxValue << (32 - prefijo);
            if ((valor & mascara) == red)
            {
                return false;
            }
        }

        return true;
    }

    private static bool EsPublicaIpv6(IPAddress direccion)
    {
        if (direccion.Equals(IPAddress.IPv6Any) || direccion.Equals(IPAddress.IPv6Loopback) || direccion.IsIPv6LinkLocal
            || direccion.IsIPv6SiteLocal || direccion.IsIPv6Multicast || direccion.IsIPv4MappedToIPv6)
        {
            return false;
        }

        var bytes = direccion.GetAddressBytes();
        var unicaLocal = (bytes[0] & 0xFE) == 0xFC;                                           // fc00::/7
        var documentacion = bytes[0] == 0x20 && bytes[1] == 0x01 && bytes[2] == 0x0D && bytes[3] == 0xB8; // 2001:db8::/32
        var compatibleIpv4 = bytes.Take(12).All(b => b == 0);                                // ::x.x.x.x
        var nat64 = bytes[0] == 0x00 && bytes[1] == 0x64 && bytes[2] == 0xFF && bytes[3] == 0x9B;   // 64:ff9b::/96
        return !unicaLocal && !documentacion && !compatibleIpv4 && !nat64;
    }
}