using System.Security.Cryptography.X509Certificates;

using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Sunat;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Genera y firma los documentos UBL de resumen diario y comunicación de baja.
/// </summary>
public interface IGeneradorLotesXml
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="resumen">Valor de entrada 'resumen'.</param>
    /// <param name="empresa">Valor de entrada 'empresa'.</param>
    /// <param name="certificado">Valor de entrada 'certificado'.</param>
    /// <returns>El resultado de la operación.</returns>
    DocumentoFirmado GenerarFirmado(ResumenDiario resumen, Empresa empresa, X509Certificate2 certificado);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="baja">Valor de entrada 'baja'.</param>
    /// <param name="empresa">Valor de entrada 'empresa'.</param>
    /// <param name="certificado">Valor de entrada 'certificado'.</param>
    /// <returns>El resultado de la operación.</returns>
    DocumentoFirmado GenerarFirmado(ComunicacionBaja baja, Empresa empresa, X509Certificate2 certificado);
}