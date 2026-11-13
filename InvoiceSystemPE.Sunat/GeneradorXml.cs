using System.Security.Cryptography.X509Certificates;

using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Sunat;
using InvoiceSystemPE.Sunat.Signing;
using InvoiceSystemPE.Sunat.Ubl;

using Microsoft.Extensions.Options;

namespace InvoiceSystemPE.Sunat;

/// <summary>Une el generador del XML UBL (Etapa 1) con la firma digital.</summary>
public sealed class GeneradorXml(IOptions<OpcionesSunat> opciones) : IGeneradorXml
{
    /// <inheritdoc />
    public DocumentoFirmado GenerarFirmado(Comprobante comprobante, Empresa empresa, X509Certificate2 certificado)
    {
        var xml = FacturaBoletaXmlBuilder.Generar(comprobante, empresa);
        var (contenido, hash) = FirmadorXml.Firmar(xml, certificado, FacturaBoletaXmlBuilder.IdFirma, opciones.Value.AlgoritmoFirma);
        return new DocumentoFirmado(FacturaBoletaXmlBuilder.NombreArchivo(comprobante, empresa), contenido, hash);
    }
}