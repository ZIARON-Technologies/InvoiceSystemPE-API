using System.Security.Cryptography;
using System.Text.Json;

namespace InvoiceSystemPE.Application.Comun;

/// <summary>Genera una huella de los datos recibidos para detectar usos incompatibles de una clave.</summary>
public static class HuellaSolicitud
{
    /// <summary>Calcula SHA-256 sobre la representación serializada de la solicitud tipada.</summary>
    public static string Calcular<T>(T solicitud)
    {
        return Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(solicitud)));
    }
}