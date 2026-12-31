using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Genera la representación impresa A4 o ticket de una Guía de Remisión Electrónica.</summary>
public interface IDespatchAdvicePdfGenerator
{
    /// <summary>Genera el PDF con QR de la GRE.</summary>
    /// <param name="despatchAdvice">Guía que se imprime.</param>
    /// <param name="company">Empresa emisora.</param>
    /// <param name="format">A4 o ticket.</param>
    /// <param name="transferReasonName">Descripción del motivo de traslado (catálogo 20 de la tabla); si es nula, se imprime el código.</param>
    /// <returns>El contenido del PDF.</returns>
    byte[] Generate(DespatchAdvice despatchAdvice, Company company, DocumentPdfFormat format, string transferReasonName);
}