using System.Security.Cryptography;
using System.Text;

using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace InvoiceSystemPE.Infrastructure.Seguridad;

/// <summary>
/// Configuración de los tokens de acceso (sección <c>Jwt</c>). La clave es secreta: va en user-secrets (local)
/// o en Key Vault / variables de entorno (Azure), nunca en appsettings.json.
/// </summary>
public sealed class OpcionesJwt
{
    public const string Seccion = "Jwt";
    private const int LargoMinimoClave = 32;

    public string Emisor { get; init; } = "InvoiceSystemPE";
    public string Audiencia { get; init; } = "InvoiceSystemPE";
    public int MinutosAcceso { get; init; } = 15;
    public SymmetricSecurityKey ClaveFirma { get; init; } = null!;

    /// <summary>true si la clave se generó al arrancar (solo en desarrollo): las sesiones no sobreviven a un reinicio.</summary>
    public bool ClaveTemporal { get; init; }

    /// <summary>
    /// Lee la sección <c>Jwt</c>. Sin <c>Jwt:Clave</c>: en desarrollo se genera una clave temporal; en cualquier
    /// otro ambiente la API no arranca.
    /// </summary>
    public static OpcionesJwt Crear(IConfiguration configuration, bool esDesarrollo)
    {
        var seccion = configuration.GetSection(Seccion);
        var clave = seccion["Clave"];
        var temporal = false;

        if (string.IsNullOrWhiteSpace(clave))
        {
            if (!esDesarrollo)
            {
                throw new InvalidOperationException("Falta la clave de firma de los tokens (Jwt:Clave). Configúrela en Key Vault o en variables de entorno.");
            }

            clave = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
            temporal = true;
        }

        if (Encoding.UTF8.GetByteCount(clave) < LargoMinimoClave)
        {
            throw new InvalidOperationException($"La clave Jwt:Clave debe tener al menos {LargoMinimoClave} caracteres.");
        }

        return new OpcionesJwt
        {
            Emisor = seccion["Emisor"] ?? "InvoiceSystemPE",
            Audiencia = seccion["Audiencia"] ?? "InvoiceSystemPE",
            MinutosAcceso = int.TryParse(seccion["MinutosAcceso"], out var minutos) && minutos > 0 ? minutos : 15,
            ClaveFirma = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(clave)),
            ClaveTemporal = temporal
        };
    }

    /// <summary>Parámetros con los que la API valida los tokens que recibe.</summary>
    public TokenValidationParameters ParametrosValidacion() => new()
    {
        ValidateIssuer = true,
        ValidIssuer = Emisor,
        ValidateAudience = true,
        ValidAudience = Audiencia,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = ClaveFirma,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.FromSeconds(30),
        NameClaimType = ClaimsSesion.Usuario,
        RoleClaimType = ClaimsSesion.Perfil
    };
}