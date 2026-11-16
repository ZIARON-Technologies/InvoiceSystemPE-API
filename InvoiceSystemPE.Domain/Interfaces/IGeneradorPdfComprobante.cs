using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Genera la representación impresa de un comprobante electrónico.</summary>
public interface IGeneradorPdfComprobante
{
    /// <summary>Genera un PDF A4 o ticket de 80 mm.</summary>
    byte[] Generar(Comprobante comprobante, Empresa empresa, FormatoPdfComprobante formato);
}

/// <summary>Formato de la representación impresa.</summary>
public enum FormatoPdfComprobante
{
    A4,
    Ticket
}