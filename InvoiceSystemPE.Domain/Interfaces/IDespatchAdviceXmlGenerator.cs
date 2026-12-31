using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Sunat;
using System.Security.Cryptography.X509Certificates;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Genera y firma el XML UBL de una Guía de Remisión Electrónica.</summary>
public interface IDespatchAdviceXmlGenerator
{
    /// <summary>
    /// Genera el XML UBL de la guía de remisión y lo firma con el certificado de la empresa.
    /// </summary>
    /// <param name="despatchAdvice">Guía que se firma.</param>
    /// <param name="company">Empresa emisora.</param>
    /// <param name="certificate">Certificado digital de la empresa.</param>
    /// <returns>El documento firmado.</returns>
    SignedDocument GenerateSigned(DespatchAdvice despatchAdvice, Company company, X509Certificate2 certificate);
}