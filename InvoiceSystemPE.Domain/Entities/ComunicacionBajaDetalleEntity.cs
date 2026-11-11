using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Comprobante incluido en una comunicación de baja.</summary>
public class ComunicacionBajaDetalleEntity : IPerteneceAEmpresa
{
    public long Id { get; set; }
    public int EmpresaId { get; set; }
    public long ComunicacionBajaId { get; set; }
    public long ComprobanteId { get; set; }
    public string Motivo { get; set; } = null!;

    public ComunicacionBajaEntity ComunicacionBaja { get; set; } = null!;
    public ComprobanteEntity Comprobante { get; set; } = null!;
}
