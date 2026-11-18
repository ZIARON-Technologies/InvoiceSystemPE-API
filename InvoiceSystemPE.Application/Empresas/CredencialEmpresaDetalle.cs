namespace InvoiceSystemPE.Application.Empresas;

/// <summary>
/// Resume la configuración de credenciales SUNAT de una empresa sin exponer secretos.
/// </summary>
/// <param name="UsuarioSol">Usuario SOL configurado para el envío a SUNAT.</param>
/// <param name="CertificadoVence">Fecha UTC de vencimiento del certificado digital.</param>
/// <param name="CertificadoTitular">Titular declarado en el certificado digital.</param>
/// <param name="Configurada">Indica si la empresa ya tiene credenciales almacenadas.</param>
public sealed record CredencialEmpresaDetalle(string UsuarioSol, DateTime? CertificadoVence, string CertificadoTitular, bool Configurada);