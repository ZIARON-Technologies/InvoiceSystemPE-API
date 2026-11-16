using System.Security.Cryptography.X509Certificates;

using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Sunat;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Genera y firma los documentos UBL de resumen diario y comunicación de baja.</summary>
public interface IGeneradorLotesXml
{
    DocumentoFirmado GenerarFirmado(ResumenDiario resumen, Empresa empresa, X509Certificate2 certificado);
    DocumentoFirmado GenerarFirmado(ComunicacionBaja baja, Empresa empresa, X509Certificate2 certificado);
}