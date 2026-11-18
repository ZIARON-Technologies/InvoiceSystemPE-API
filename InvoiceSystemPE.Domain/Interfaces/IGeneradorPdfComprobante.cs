using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Genera la representación impresa de un comprobante electrónico.
/// </summary>
public interface IGeneradorPdfComprobante
{
    /// <summary>
    /// Genera un PDF A4 o ticket de 80 mm.
    /// </summary>
    /// <param name="comprobante">Valor de entrada 'comprobante'.</param>
    /// <param name="empresa">Valor de entrada 'empresa'.</param>
    /// <param name="formato">Valor de entrada 'formato'.</param>
    /// <returns>El resultado de la operación.</returns>
    byte[] Generar(Comprobante comprobante, Empresa empresa, FormatoPdfComprobante formato);
}

/// <summary>
/// Formato de la representación impresa.
/// </summary>
public enum FormatoPdfComprobante
{
    A4,
    Ticket
}