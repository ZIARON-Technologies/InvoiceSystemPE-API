using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Genera la representación impresa de un comprobante electrónico.
/// </summary>
public interface IDocumentPdfGenerator
{
    /// <summary>
    /// Genera un PDF A4 o ticket de 80 mm.
    /// </summary>
    /// <param name="document">Valor de entrada 'document'.</param>
    /// <param name="company">Valor de entrada 'company'.</param>
    /// <param name="format">Valor de entrada 'format'.</param>
    /// <param name="logo">Logo de la empresa (PNG o JPG); <c>null</c> si no tiene.</param>
    /// <returns>El resultado de la operación.</returns>
    byte[] Generate(Document document, Company company, DocumentPdfFormat format, byte[] logo = null);
}