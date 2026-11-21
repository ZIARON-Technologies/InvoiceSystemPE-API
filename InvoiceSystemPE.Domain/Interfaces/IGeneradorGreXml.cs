using System.Security.Cryptography.X509Certificates;

using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Sunat;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Genera y firma el XML UBL de una Guía de Remisión Electrónica.</summary>
public interface IGeneradorGreXml
{
    DocumentoFirmado GenerarFirmado(GuiaRemision guia, Empresa empresa, X509Certificate2 certificado);
}