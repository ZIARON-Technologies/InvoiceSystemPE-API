using System.Net;
using System.Net.Sockets;

namespace InvoiceSystemPE.Common.Security;

/// <summary>
/// Reglas para las direcciones a las que el sistema se conecta por su cuenta (webhooks y cualquier URL que indique un
/// cliente): solo direcciones públicas de internet. Evita que alguien use el servidor para llegar a su red interna o
/// a los metadatos de la nube (SSRF).
/// </summary>
public static class NetworkAddresses
{
    /// <summary>
    /// Rangos IPv4 que no son de internet: red propia, loopback, enlace local (metadatos de la nube), CGNAT,
    /// documentación, pruebas, multicast y reservados.
    /// </summary>
    private static readonly (uint Red, int Prefix)[] Ipv4Ranges =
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
    private static readonly string[] LocalSuffixes = [".localhost", ".local", ".internal", ".home.arpa", ".lan", ".intranet"];

    /// <summary>
    /// Indica si la dirección es pública (de internet). Las IPv4 mapeadas en IPv6 se evalúan como IPv4.
    /// </summary>
    /// <param name="address">Dirección resuelta o escrita.</param>
    /// <returns>True si se puede usar para una conexión saliente.</returns>
    public static bool IsPublic(IPAddress address)
    {
        ArgumentNullException.ThrowIfNull(address);
        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        return address.AddressFamily switch
        {
            AddressFamily.InterNetwork => IsIpv4Public(address),
            AddressFamily.InterNetworkV6 => IsIpv6Public(address),
            _ => false
        };
    }

    /// <summary>
    /// Revisión rápida del nombre de una URL antes de guardarla: rechaza IPs no públicas escritas tal cual y nombres
    /// locales. La revisión definitiva se hace al conectar, con la IP ya resuelta.
    /// </summary>
    /// <param name="host">Nombre o IP de la URL.</param>
    /// <returns>True si el nombre puede ser de internet.</returns>
    public static bool IsPublicHost(string host)
    {
        if (string.IsNullOrWhiteSpace(host))
        {
            return false;
        }

        var clean = host.Trim().TrimEnd('.').Trim('[', ']');

        return IPAddress.TryParse(clean, out var address)
            ? IsPublic(address)
            : !clean.Equals("localhost", StringComparison.OrdinalIgnoreCase)
                && clean.Contains('.', StringComparison.Ordinal)
                && !LocalSuffixes.Any(s => clean.EndsWith(s, StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsIpv4Public(IPAddress address)
    {
        var bytes = address.GetAddressBytes();
        var value = ((uint)bytes[0] << 24) | ((uint)bytes[1] << 16) | ((uint)bytes[2] << 8) | bytes[3];
        foreach (var (red, prefix) in Ipv4Ranges)
        {
            var mask = uint.MaxValue << (32 - prefix);
            if ((value & mask) == red)
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsIpv6Public(IPAddress address)
    {
        if (address.Equals(IPAddress.IPv6Any) || address.Equals(IPAddress.IPv6Loopback) || address.IsIPv6LinkLocal
            || address.IsIPv6SiteLocal || address.IsIPv6Multicast || address.IsIPv4MappedToIPv6)
        {
            return false;
        }

        var bytes = address.GetAddressBytes();
        var localUnique = (bytes[0] & 0xFE) == 0xFC;                                           // fc00::/7
        var documentation = bytes[0] == 0x20 && bytes[1] == 0x01 && bytes[2] == 0x0D && bytes[3] == 0xB8; // 2001:db8::/32
        var compatibleIpv4 = bytes.Take(12).All(b => b == 0);                                // ::x.x.x.x
        var nat64 = bytes[0] == 0x00 && bytes[1] == 0x64 && bytes[2] == 0xFF && bytes[3] == 0x9B;   // 64:ff9b::/96
        return !localUnique && !documentation && !compatibleIpv4 && !nat64;
    }
}