using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Comprobante incluido en un resumen diario.</summary>
public class ResumenDiarioDetalle : IPerteneceAEmpresa
{
    public long Id { get; set; }
    public int EmpresaId { get; set; }
    public long ResumenDiarioId { get; set; }
    public long ComprobanteId { get; set; }
    public CondicionResumen Condicion { get; set; } = CondicionResumen.Adicionar;

    public ResumenDiario ResumenDiario { get; set; } = null!;
    public Comprobante Comprobante { get; set; } = null!;
}