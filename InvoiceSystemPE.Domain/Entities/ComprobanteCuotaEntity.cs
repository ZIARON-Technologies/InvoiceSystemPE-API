using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Cuota de un comprobante con forma de pago al crédito.</summary>
public class ComprobanteCuotaEntity : IPerteneceAEmpresa
{
    public long Id { get; set; }
    public int EmpresaId { get; set; }
    public long ComprobanteId { get; set; }
    public int Numero { get; set; }
    public decimal Monto { get; set; }
    public DateOnly FechaVencimiento { get; set; }

    public ComprobanteEntity Comprobante { get; set; } = null!;
}
