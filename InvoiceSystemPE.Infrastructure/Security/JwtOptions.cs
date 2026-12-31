using InvoiceSystemPE.Common;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System.Security.Cryptography;
using System.Text;

namespace InvoiceSystemPE.Infrastructure.Security;

/// <summary>
/// Configuración de los tokens de acceso (sección <c>Jwt</c>). La clave es secreta: va en user-secrets (local)
/// o en Key Vault / variables de entorno (Azure), nunca en appsettings.json.
/// </summary>
public sealed class JwtOptions
{

    /// <summary>
    /// Define el valor constante Seccion.
    /// </summary>
    public const string Section = "Jwt";

    /// <summary>
    /// Define el valor constante MinSigningKeyLength.
    /// </summary>
    private const int MinSigningKeyLength = 32;

    /// <summary>Nombre predeterminado del emisor y la audiencia.</summary>
    private const string DefaultName = "InvoiceSystemPE";

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Issuer { get; init; } = DefaultName;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Audience { get; init; } = DefaultName;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int AccessMinutes { get; init; } = 15;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public SymmetricSecurityKey SigningKey { get; init; }

    /// <summary>
    /// true si la clave se generó al arrancar (solo en desarrollo): las sesiones no sobreviven a un reinicio.
    /// </summary>
    public bool TemporaryPassword { get; init; }

    /// <summary>
    /// Lee la sección <c>Jwt</c>. Sin <c>Jwt:SigningKey</c>: en desarrollo se genera una clave temporal; en cualquier
    /// otro ambiente la API no arranca.
    /// </summary>
    /// <param name="configuration">Valor de entrada 'configuration'.</param>
    /// <param name="isDevelopment">Valor de entrada 'isDevelopment'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static JwtOptions Create(IConfiguration configuration, bool isDevelopment)
    {
        var section = configuration.GetSection(Section);
        var signingKey = section["SigningKey"];
        var temporary = false;

        if (string.IsNullOrWhiteSpace(signingKey))
        {
            if (!isDevelopment)
            {
                throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message105);
            }

            signingKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
            temporary = true;
        }

        if (Encoding.UTF8.GetByteCount(signingKey) < MinSigningKeyLength)
        {
            throw new InvalidOperationException(string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.TechnicalTemplates.Message014, (object)(MinSigningKeyLength)));
        }

        return new JwtOptions
        {
            Issuer = section["Emisor"] ?? DefaultName,
            Audience = section["Audiencia"] ?? DefaultName,
            AccessMinutes = int.TryParse(section["AccessMinutes"], out var minutes) && minutes > 0 ? minutes : 15,
            SigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
            TemporaryPassword = temporary
        };
    }

    /// <summary>
    /// Parámetros con los que la API valida los tokens que recibe.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    public TokenValidationParameters ValidationParameters()
    {
        return new()
        {
            ValidateIssuer = true,
            ValidIssuer = Issuer,
            ValidateAudience = true,
            ValidAudience = Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = SigningKey,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = SessionClaims.User,
            RoleClaimType = SessionClaims.Role
        }
        ;
    }
}