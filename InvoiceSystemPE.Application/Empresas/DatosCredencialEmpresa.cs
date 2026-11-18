namespace InvoiceSystemPE.Application.Empresas;

/// <summary>
/// Contiene las credenciales SUNAT y el certificado digital que una empresa solicita guardar.
/// </summary>
/// <param name="UsuarioSol">Usuario SOL de la empresa.</param>
/// <param name="ClaveSol">Clave SOL que se almacenará mediante el proveedor de secretos.</param>
/// <param name="CertificadoBase64">Contenido Base64 del certificado digital PFX.</param>
/// <param name="ClaveCertificado">Contraseña del certificado digital.</param>
public sealed record DatosCredencialEmpresa(string UsuarioSol, string ClaveSol, string CertificadoBase64, string ClaveCertificado);