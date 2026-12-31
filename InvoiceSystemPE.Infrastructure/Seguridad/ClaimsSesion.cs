namespace InvoiceSystemPE.Infrastructure.Seguridad;

/// <summary>
/// Nombres de los datos (claims) que lleva el token de acceso. Solo identificadores públicos.
/// </summary>
public static class ClaimsSesion
{
    /// <summary>
    /// IdPublico del usuario.
    /// </summary>
    public const string Usuario = "sub";

    /// <summary>
    /// Define el valor constante Correo.
    /// </summary>
    public const string Correo = "email";

    /// <summary>
    /// Define el valor constante Nombre.
    /// </summary>
    public const string Nombre = "name";

    /// <summary>
    /// Identificador de la sesión (TokenRefresco.Sesion): si se cierra, el token deja de servir al instante.
    /// </summary>
    public const string Sesion = "sid";

    /// <summary>
    /// IdPublico de la empresa activa (no va si el usuario aún no tiene empresas).
    /// </summary>
    public const string Empresa = "empresa";

    /// <summary>
    /// Nombre del perfil del usuario en la empresa activa.
    /// </summary>
    public const string Perfil = "perfil";

    /// <summary>
    /// Un claim por cada permiso del perfil en la empresa activa.
    /// </summary>
    public const string Permiso = "permiso";

    /// <summary>
    /// "true" si la contraseña es temporal: el token solo sirve para cambiarla.
    /// </summary>
    public const string DebeCambiarClave = "cambiar_clave";

    /// <summary>
    /// Hora (segundos Unix, UTC) en que el usuario volvió a confirmar su contraseña. Solo la llevan los tokens emitidos
    /// por una reautenticación; las acciones críticas la exigen reciente.
    /// </summary>
    public const string Reautenticado = "reauth";

    /// <summary>Indica que la reautenticación reciente incluyó un segundo factor.</summary>
    public const string ReautenticadoConMfa = "reauth_mfa";
}