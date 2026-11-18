using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Comprobante incluido en un resumen diario.
/// </summary>
public class ResumenDiarioDetalle : IPerteneceAEmpresa
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int EmpresaId { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public long ResumenDiarioId { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public long ComprobanteId { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public CondicionResumen Condicion { get; set; } = CondicionResumen.Adicionar;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public ResumenDiario ResumenDiario { get; set; } = null!;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Comprobante Comprobante { get; set; } = null!;
}