using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Comprobante incluido en una comunicación de baja.</summary>
public class ComunicacionBajaDetalle : IPerteneceAEmpresa
{
    public long Id { get; set; }
    public int EmpresaId { get; set; }
    public long ComunicacionBajaId { get; set; }
    public long ComprobanteId { get; set; }
    public string Motivo { get; set; } = null!;

    public ComunicacionBaja ComunicacionBaja { get; set; } = null!;
    public Comprobante Comprobante { get; set; } = null!;
}