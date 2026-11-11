using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Comprobante incluido en un resumen diario.</summary>
public class ResumenDiarioDetalleEntity : IPerteneceAEmpresa
{
    public long Id { get; set; }
    public int EmpresaId { get; set; }
    public long ResumenDiarioId { get; set; }
    public long ComprobanteId { get; set; }
    public CondicionResumen Condicion { get; set; } = CondicionResumen.Adicionar;

    public ResumenDiarioEntity ResumenDiario { get; set; } = null!;
    public ComprobanteEntity Comprobante { get; set; } = null!;
}
