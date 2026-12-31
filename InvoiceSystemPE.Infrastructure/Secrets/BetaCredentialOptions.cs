namespace InvoiceSystemPE.Infrastructure.Secrets;

/// <summary>
/// Credenciales del ambiente de pruebas de SUNAT (sección <c>Sunat:Beta</c>). Se configuran mediante user-secrets
/// en desarrollo o Key Vault en producción; nunca se incluyen en archivos versionados.
/// </summary>
public sealed class BetaCredentialOptions
{
    /// <summary>
    /// Nombre de la sección en la configuración.
    /// </summary>
    public const string Section = "Sunat:Beta";

    /// <summary>
    /// Usuario SOL de prueba (sin el RUC), obtenido desde configuración segura.
    /// </summary>
    public string SolUser { get; set; }

    /// <summary>
    /// Clave SOL de prueba, obtenida desde configuración segura.
    /// </summary>
    public string SolPassword { get; set; }

    /// <summary>
    /// Certificado de prueba (.pfx en Base64), opcional. Va en user-secrets, nunca en el repositorio. Si falta, se
    /// genera uno autofirmado para cada empresa (duda B7 de <c>docs/PENDIENTES.md</c>).
    /// </summary>
    public string Certificate { get; set; }

    /// <summary>
    /// Contraseña del certificado de prueba (user-secrets).
    /// </summary>
    public string CertificatePassword { get; set; }
}