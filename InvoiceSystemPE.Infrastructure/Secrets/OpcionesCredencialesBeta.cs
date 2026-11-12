namespace InvoiceSystemPE.Infrastructure.Secrets;

/// <summary>
/// Credenciales del ambiente de pruebas de SUNAT (sección <c>Sunat:Beta</c>). Según las "Pautas servicio BETA" de
/// SUNAT, el usuario es el RUC seguido de <c>MODDATOS</c>, la clave es <c>MODDATOS</c> y no se necesita un
/// certificado registrado en SUNAT.
/// </summary>
public sealed class OpcionesCredencialesBeta
{
    /// <summary>Nombre de la sección en la configuración.</summary>
    public const string Seccion = "Sunat:Beta";

    /// <summary>Usuario SOL de prueba (sin el RUC).</summary>
    public string UsuarioSol { get; set; } = "MODDATOS";

    /// <summary>Clave SOL de prueba. Es pública (la publica SUNAT), por eso puede ir en appsettings.</summary>
    public string ClaveSol { get; set; } = "MODDATOS";

    /// <summary>
    /// Certificado de prueba (.pfx en Base64), opcional. Va en user-secrets, nunca en el repositorio. Si falta, se
    /// genera uno autofirmado para cada empresa (duda B7 de <c>docs/PENDIENTES.md</c>).
    /// </summary>
    public string? Certificado { get; set; }

    /// <summary>Contraseña del certificado de prueba (user-secrets).</summary>
    public string? ClaveCertificado { get; set; }
}