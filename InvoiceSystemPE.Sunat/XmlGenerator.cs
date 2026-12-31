using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Sunat;
using InvoiceSystemPE.Sunat.Signing;
using InvoiceSystemPE.Sunat.Ubl;
using Microsoft.Extensions.Options;
using System.Security.Cryptography.X509Certificates;

namespace InvoiceSystemPE.Sunat;

/// <summary>
/// Une el generador del XML UBL (Etapa 1) con la firma digital.
/// </summary>
public sealed class XmlGenerator(IOptions<SunatOptions> options) : IXmlGenerator, IBatchXmlGenerator, IDespatchAdviceXmlGenerator
{
    /// <summary>
    /// Genera el XML del comprobante ya calculado y numerado, y lo firma con el certificado de la empresa.
    /// El resultado es determinista: con los mismos datos y el mismo certificado sale el mismo XML y el mismo hash,
    /// así que puede volver a generarse si se pierde el archivo.
    /// </summary>
    /// <param name="document">Comprobante con serie, número, ítems y totales.</param>
    /// <param name="company">Empresa emisora (RUC, razón social y domicilio fiscal).</param>
    /// <param name="certificate">Certificado con clave privada RSA.</param>
    /// <exception cref="ArgumentException">Si el tipo de comprobante no se puede generar todavía o faltan datos.</exception>
    /// <returns>El resultado de la operación.</returns>
    public SignedDocument GenerateSigned(Document document, Company company, X509Certificate2 certificate)
    {
        var xml = InvoiceXmlBuilder.Generate(document, company);
        var (content, hash) = XmlSigner.Sign(xml, certificate, InvoiceXmlBuilder.IdSignature, options.Value.SignatureAlgorithm);

        return new SignedDocument(InvoiceXmlBuilder.FileName(document, company), content, hash);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="summary">Valor de entrada 'summary'.</param>
    /// <param name="company">Valor de entrada 'company'.</param>
    /// <param name="certificate">Valor de entrada 'certificate'.</param>
    /// <returns>El resultado de la operación.</returns>
    public SignedDocument GenerateSigned(DailySummary summary, Company company, X509Certificate2 certificate)
    {
        var xml = BatchXmlBuilder.Generate(summary, company);
        var (content, hash) = XmlSigner.Sign(xml, certificate, BatchXmlBuilder.IdSignature, options.Value.SignatureAlgorithm);

        return new SignedDocument(BatchXmlBuilder.FileName(company, summary.Identifier), content, hash);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="voiding">Valor de entrada 'voiding'.</param>
    /// <param name="company">Valor de entrada 'company'.</param>
    /// <param name="certificate">Valor de entrada 'certificate'.</param>
    /// <returns>El resultado de la operación.</returns>
    public SignedDocument GenerateSigned(VoidingCommunication voiding, Company company, X509Certificate2 certificate)
    {
        var xml = BatchXmlBuilder.Generate(voiding, company);
        var (content, hash) = XmlSigner.Sign(xml, certificate, BatchXmlBuilder.IdSignature, options.Value.SignatureAlgorithm);

        return new SignedDocument(BatchXmlBuilder.FileName(company, voiding.Identifier), content, hash);
    }

    /// <summary>
    /// Genera el XML UBL de la guía de remisión y lo firma con el certificado de la empresa.
    /// </summary>
    /// <param name="despatchAdvice">Guía que se firma.</param>
    /// <param name="company">Empresa emisora.</param>
    /// <param name="certificate">Certificado digital de la empresa.</param>
    /// <returns>El documento firmado.</returns>
    public SignedDocument GenerateSigned(DespatchAdvice despatchAdvice, Company company, X509Certificate2 certificate)
    {
        var xml = DespatchAdviceXmlBuilder.Generate(despatchAdvice, company);
        var (content, hash) = XmlSigner.Sign(xml, certificate, DespatchAdviceXmlBuilder.IdSignature, options.Value.SignatureAlgorithm);

        return new SignedDocument(DespatchAdviceXmlBuilder.FileName(despatchAdvice, company), content, hash);
    }
}