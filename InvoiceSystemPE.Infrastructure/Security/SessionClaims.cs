namespace InvoiceSystemPE.Infrastructure.Security;

/// <summary>
/// Nombres de los datos (claims) que lleva el token de acceso. Solo identificadores públicos.
/// </summary>
public static class SessionClaims
{
    /// <summary>
    /// PublicId del usuario.
    /// </summary>
    public const string User = "sub";

    /// <summary>
    /// Define el valor constante Correo.
    /// </summary>
    public const string Email = "email";

    /// <summary>
    /// Define el valor constante Nombre.
    /// </summary>
    public const string Name = "name";

    /// <summary>
    /// Identificador de la sesión (RefreshToken.Sesion): si se cierra, el token deja de servir al instante.
    /// </summary>
    public const string Session = "sid";

    /// <summary>
    /// PublicId de la empresa activa (no va si el usuario aún no tiene empresas).
    /// </summary>
    public const string Company = "company";

    /// <summary>
    /// Nombre del perfil del usuario en la empresa activa.
    /// </summary>
    public const string Role = "role";

    /// <summary>
    /// Idioma del perfil del usuario (BCP 47, claim estándar de OpenID Connect): la API lo usa cuando la solicitud no
    /// trae <c>Accept-Language</c>.
    /// </summary>
    public const string Language = "locale";

    /// <summary>
    /// Un claim por cada permiso del perfil en la empresa activa.
    /// </summary>
    public const string Permission = "permission";

    /// <summary>
    /// "true" si la contraseña es temporal: el token solo sirve para cambiarla.
    /// </summary>
    public const string ForcedCredentialChange = "password_change_required";

    /// <summary>
    /// Hora (segundos Unix, UTC) en que el usuario volvió a confirmar su contraseña. Solo la llevan los tokens emitidos
    /// por una reautenticación; las acciones críticas la exigen reciente.
    /// </summary>
    public const string Reauthenticated = "reauth";

    /// <summary>Indica que la reautenticación reciente incluyó un segundo factor.</summary>
    public const string ReauthenticatedWithMfa = "reauth_mfa";
}