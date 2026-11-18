using System.Security.Cryptography.X509Certificates;

using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Sunat;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Arma el XML UBL 2.1 de un comprobante y lo firma digitalmente (lo implementa la capa Sunat).
/// </summary>
public interface IGeneradorXml
{
    /// <summary>
    /// Genera el XML del comprobante ya calculado y numerado, y lo firma con el certificado de la empresa.
    /// El resultado es determinista: con los mismos datos y el mismo certificado sale el mismo XML y el mismo hash,
    /// así que puede volver a generarse si se pierde el archivo.
    /// </summary>
    /// <param name="comprobante">Comprobante con serie, número, ítems y totales.</param>
    /// <param name="empresa">Empresa emisora (RUC, razón social y domicilio fiscal).</param>
    /// <param name="certificado">Certificado con clave privada RSA.</param>
    /// <exception cref="ArgumentException">Si el tipo de comprobante no se puede generar todavía o faltan datos.</exception>
    /// <returns>El resultado de la operación.</returns>
    DocumentoFirmado GenerarFirmado(Comprobante comprobante, Empresa empresa, X509Certificate2 certificado);
}