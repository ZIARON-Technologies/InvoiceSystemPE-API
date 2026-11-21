using System.Security.Cryptography.X509Certificates;

using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Sunat;
using InvoiceSystemPE.Sunat.Signing;
using InvoiceSystemPE.Sunat.Ubl;

using Microsoft.Extensions.Options;

namespace InvoiceSystemPE.Sunat;

/// <summary>
/// Une el generador del XML UBL (Etapa 1) con la firma digital.
/// </summary>
public sealed class GeneradorXml(IOptions<OpcionesSunat> opciones) : IGeneradorXml, IGeneradorLotesXml, IGeneradorGreXml
{
    /// <inheritdoc />
    /// <param name="comprobante">Valor de entrada 'comprobante'.</param>
    /// <param name="empresa">Valor de entrada 'empresa'.</param>
    /// <param name="certificado">Valor de entrada 'certificado'.</param>
    /// <returns>El resultado de la operación.</returns>
    public DocumentoFirmado GenerarFirmado(Comprobante comprobante, Empresa empresa, X509Certificate2 certificado)
    {
        var xml = FacturaBoletaXmlBuilder.Generar(comprobante, empresa);
        var (contenido, hash) = FirmadorXml.Firmar(xml, certificado, FacturaBoletaXmlBuilder.IdFirma, opciones.Value.AlgoritmoFirma);

        return new DocumentoFirmado(FacturaBoletaXmlBuilder.NombreArchivo(comprobante, empresa), contenido, hash);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="resumen">Valor de entrada 'resumen'.</param>
    /// <param name="empresa">Valor de entrada 'empresa'.</param>
    /// <param name="certificado">Valor de entrada 'certificado'.</param>
    /// <returns>El resultado de la operación.</returns>
    public DocumentoFirmado GenerarFirmado(ResumenDiario resumen, Empresa empresa, X509Certificate2 certificado)
    {
        var xml = LotesXmlBuilder.Generar(resumen, empresa);
        var (contenido, hash) = FirmadorXml.Firmar(xml, certificado, LotesXmlBuilder.IdFirma, opciones.Value.AlgoritmoFirma);

        return new DocumentoFirmado(LotesXmlBuilder.NombreArchivo(empresa, resumen.Identificador), contenido, hash);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="baja">Valor de entrada 'baja'.</param>
    /// <param name="empresa">Valor de entrada 'empresa'.</param>
    /// <param name="certificado">Valor de entrada 'certificado'.</param>
    /// <returns>El resultado de la operación.</returns>
    public DocumentoFirmado GenerarFirmado(ComunicacionBaja baja, Empresa empresa, X509Certificate2 certificado)
    {
        var xml = LotesXmlBuilder.Generar(baja, empresa);
        var (contenido, hash) = FirmadorXml.Firmar(xml, certificado, LotesXmlBuilder.IdFirma, opciones.Value.AlgoritmoFirma);

        return new DocumentoFirmado(LotesXmlBuilder.NombreArchivo(empresa, baja.Identificador), contenido, hash);
    }

    /// <inheritdoc />
    public DocumentoFirmado GenerarFirmado(GuiaRemision guia, Empresa empresa, X509Certificate2 certificado)
    {
        var xml = GuiaRemisionXmlBuilder.Generar(guia, empresa);
        var (contenido, hash) = FirmadorXml.Firmar(xml, certificado, GuiaRemisionXmlBuilder.IdFirma, opciones.Value.AlgoritmoFirma);

        return new DocumentoFirmado(GuiaRemisionXmlBuilder.NombreArchivo(guia, empresa), contenido, hash);
    }
}