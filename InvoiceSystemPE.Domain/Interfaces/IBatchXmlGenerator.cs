using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Sunat;
using System.Security.Cryptography.X509Certificates;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Genera y firma los documentos UBL de resumen diario y comunicación de baja.
/// </summary>
public interface IBatchXmlGenerator
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="summary">Valor de entrada 'summary'.</param>
    /// <param name="company">Valor de entrada 'company'.</param>
    /// <param name="certificate">Valor de entrada 'certificate'.</param>
    /// <returns>El resultado de la operación.</returns>
    SignedDocument GenerateSigned(DailySummary summary, Company company, X509Certificate2 certificate);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="voiding">Valor de entrada 'voiding'.</param>
    /// <param name="company">Valor de entrada 'company'.</param>
    /// <param name="certificate">Valor de entrada 'certificate'.</param>
    /// <returns>El resultado de la operación.</returns>
    SignedDocument GenerateSigned(VoidingCommunication voiding, Company company, X509Certificate2 certificate);
}