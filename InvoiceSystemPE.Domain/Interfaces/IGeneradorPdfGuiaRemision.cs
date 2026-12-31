using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Genera la representación impresa A4 o ticket de una Guía de Remisión Electrónica.</summary>
public interface IGeneradorPdfGuiaRemision
{
    /// <summary>Genera el PDF con QR de la GRE.</summary>
    byte[] Generar(GuiaRemision guia, Empresa empresa, FormatoPdfComprobante formato);
}