using InvoiceSystemPE.Common;
using Microsoft.Extensions.Configuration;

namespace InvoiceSystemPE.Infrastructure.Correo;

/// <summary>Medio por el que salen los correos.</summary>
public enum TransporteCorreo
{
    /// <summary>No se envía nada (sin proveedor). Los flujos que dependen del correo no generan códigos ni enlaces.</summary>
    Deshabilitado = 0,

    /// <summary>
    /// Solo desarrollo: cada correo se guarda como archivo (.html, .txt y adjuntos) en <see cref="OpcionesEnvioCorreo.CarpetaLocal"/>
    /// para revisar plantillas y probar los flujos sin proveedor. Nunca se permite fuera de Development.
    /// </summary>
    CarpetaLocal = 1,

    /// <summary>
    /// Azure Communication Services (Email). Requiere <see cref="OpcionesEnvioCorreo.Remitente"/> de un dominio verificado
    /// y <see cref="OpcionesCorreoAzure.Endpoint"/> o <see cref="OpcionesCorreoAzure.CadenaConexion"/>.
    /// </summary>
    Azure = 2
}

/// <summary>Conexión con Azure Communication Services (sección <c>Correo:Azure</c>).</summary>
public sealed class OpcionesCorreoAzure
{
    /// <summary>
    /// Endpoint del recurso Communication Services (por ejemplo, <c>https://&lt;recurso&gt;.communication.azure.com</c>).
    /// Con él se entra con la identidad de Azure, sin secretos. No es secreto.
    /// </summary>
    public string Endpoint { get; init; } = string.Empty;

    /// <summary>
    /// Cadena de conexión del recurso (incluye la clave de acceso). SECRETA: solo en User Secrets o Key Vault, nunca en
    /// appsettings. Si está, tiene prioridad sobre <see cref="Endpoint"/>.
    /// </summary>
    public string CadenaConexion { get; init; } = string.Empty;
}

/// <summary>
/// Opciones no secretas para armar y enviar correos (sección <c>Correo</c>, la misma que usa la aplicación). Las
/// credenciales del proveedor, cuando exista, van solo en User Secrets o Key Vault.
/// </summary>
public sealed class OpcionesEnvioCorreo
{
    /// <summary>Medio de envío.</summary>
    public TransporteCorreo Transporte { get; init; }

    /// <summary>Dirección remitente (por ejemplo, no-responder@dominio). Obligatoria con un proveedor real.</summary>
    public string Remitente { get; init; } = string.Empty;

    /// <summary>Nombre que ve el destinatario y marca de las plantillas.</summary>
    public string NombreRemitente { get; init; } = string.Empty;

    /// <summary>Dirección de la aplicación web, sin barra final; con ella se arman los enlaces y botones.</summary>
    public string UrlAplicacion { get; init; } = string.Empty;

    /// <summary>Correo de soporte que se muestra en el pie (opcional).</summary>
    public string CorreoSoporte { get; init; } = string.Empty;

    /// <summary>
    /// Sitio web de la empresa que firma el producto (por ejemplo <c>https://ziaron.com</c>), enlazado al pie de los
    /// correos junto a su nombre. Vacío: el pie muestra solo el nombre.
    /// </summary>
    public string UrlEmpresa { get; init; } = string.Empty;

    /// <summary>Ruta de la pantalla que confirma el correo con el token del enlace.</summary>
    public string RutaConfirmacion { get; init; } = "/auth/confirm-email";

    /// <summary>Ruta de la pantalla que crea la contraseña nueva con el token del enlace.</summary>
    public string RutaRestablecimiento { get; init; } = "/auth/reset-password";

    /// <summary>Ruta de la pantalla de seguridad de la cuenta (botón de los avisos).</summary>
    public string RutaSeguridad { get; init; } = "/perfil";

    /// <summary>
    /// Carpeta para <see cref="TransporteCorreo.CarpetaLocal"/>. Si no se configura, es
    /// <c>%LOCALAPPDATA%/InvoiceSystemPE/correos</c>: fuera del repositorio, porque contiene códigos y enlaces de prueba.
    /// </summary>
    public string CarpetaLocal { get; init; } = string.Empty;

    /// <summary>Conexión con Azure Communication Services, para <see cref="TransporteCorreo.Azure"/>.</summary>
    public OpcionesCorreoAzure Azure { get; init; } = new();

    /// <summary>Carpeta efectiva de <see cref="TransporteCorreo.CarpetaLocal"/>, con el valor por defecto aplicado.</summary>
    public string CarpetaLocalEfectiva => string.IsNullOrWhiteSpace(CarpetaLocal)
        ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "InvoiceSystemPE", "correos")
        : CarpetaLocal;

    /// <summary>Lee la sección <c>Correo</c> y valida que las opciones sean coherentes con el medio elegido.</summary>
    /// <param name="configuration">Configuración de la aplicación.</param>
    /// <param name="esDesarrollo">Si el entorno es Development.</param>
    /// <returns>Las opciones validadas.</returns>
    public static OpcionesEnvioCorreo Crear(IConfiguration configuration, bool esDesarrollo)
    {
        var opciones = configuration.GetSection("Correo").Get<OpcionesEnvioCorreo>() ?? new OpcionesEnvioCorreo();
        if (opciones.Transporte == TransporteCorreo.Deshabilitado)
        {
            return opciones;
        }

        if (opciones.Transporte == TransporteCorreo.CarpetaLocal && !esDesarrollo)
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message018);
        }

        if (string.IsNullOrWhiteSpace(opciones.NombreRemitente)
            || (opciones.Transporte != TransporteCorreo.CarpetaLocal && string.IsNullOrWhiteSpace(opciones.Remitente)))
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message019);
        }

        if (opciones.Transporte == TransporteCorreo.Azure
            && string.IsNullOrWhiteSpace(opciones.Azure.CadenaConexion)
            && (!Uri.TryCreate(opciones.Azure.Endpoint, UriKind.Absolute, out var endpoint) || endpoint.Scheme != Uri.UriSchemeHttps))
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message129);
        }

        if (!Uri.TryCreate(opciones.UrlAplicacion, UriKind.Absolute, out var url) || url.Scheme is not ("https" or "http") || opciones.UrlAplicacion.EndsWith('/'))
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message020);
        }

        if (!string.IsNullOrWhiteSpace(opciones.UrlEmpresa)
            && (!Uri.TryCreate(opciones.UrlEmpresa, UriKind.Absolute, out var web) || web.Scheme != Uri.UriSchemeHttps))
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message130);
        }

        return opciones;
    }
}