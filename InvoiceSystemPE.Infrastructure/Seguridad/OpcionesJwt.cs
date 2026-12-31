using InvoiceSystemPE.Common;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System.Security.Cryptography;
using System.Text;

namespace InvoiceSystemPE.Infrastructure.Seguridad;

/// <summary>
/// Configuración de los tokens de acceso (sección <c>Jwt</c>). La clave es secreta: va en user-secrets (local)
/// o en Key Vault / variables de entorno (Azure), nunca en appsettings.json.
/// </summary>
public sealed class OpcionesJwt
{

    /// <summary>
    /// Define el valor constante Seccion.
    /// </summary>
    public const string Seccion = "Jwt";

    /// <summary>
    /// Define el valor constante LargoMinimoClave.
    /// </summary>
    private const int LargoMinimoClave = 32;

    /// <summary>Nombre predeterminado del emisor y la audiencia.</summary>
    private const string NombrePredeterminado = "InvoiceSystemPE";

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Emisor { get; init; } = NombrePredeterminado;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Audiencia { get; init; } = NombrePredeterminado;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int MinutosAcceso { get; init; } = 15;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public SymmetricSecurityKey ClaveFirma { get; init; }

    /// <summary>
    /// true si la clave se generó al arrancar (solo en desarrollo): las sesiones no sobreviven a un reinicio.
    /// </summary>
    public bool ClaveTemporal { get; init; }

    /// <summary>
    /// Lee la sección <c>Jwt</c>. Sin <c>Jwt:Clave</c>: en desarrollo se genera una clave temporal; en cualquier
    /// otro ambiente la API no arranca.
    /// </summary>
    /// <param name="configuration">Valor de entrada 'configuration'.</param>
    /// <param name="esDesarrollo">Valor de entrada 'esDesarrollo'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static OpcionesJwt Crear(IConfiguration configuration, bool esDesarrollo)
    {
        var seccion = configuration.GetSection(Seccion);
        var clave = seccion["Clave"];
        var temporal = false;

        if (string.IsNullOrWhiteSpace(clave))
        {
            if (!esDesarrollo)
            {
                throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message105);
            }

            clave = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
            temporal = true;
        }

        if (Encoding.UTF8.GetByteCount(clave) < LargoMinimoClave)
        {
            throw new InvalidOperationException(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.TechnicalTemplates.Message014, (object)(LargoMinimoClave)));
        }

        return new OpcionesJwt
        {
            Emisor = seccion["Emisor"] ?? NombrePredeterminado,
            Audiencia = seccion["Audiencia"] ?? NombrePredeterminado,
            MinutosAcceso = int.TryParse(seccion["MinutosAcceso"], out var minutos) && minutos > 0 ? minutos : 15,
            ClaveFirma = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(clave)),
            ClaveTemporal = temporal
        };
    }

    /// <summary>
    /// Parámetros con los que la API valida los tokens que recibe.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    public TokenValidationParameters ParametrosValidacion()
    {
        return new()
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
        }
        ;
    }
}