namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Plan comercial: define los límites de una cuenta.</summary>
public class PlanEntity : AuditableEntity
{
    public short Id { get; set; }
    public string Codigo { get; set; } = null!;
    public string Nombre { get; set; } = null!;
    /// <summary>null = sin límite.</summary>
    public int? MaxEmpresas { get; set; }
    public int? MaxUsuarios { get; set; }
    public int? MaxComprobantesMes { get; set; }
    public bool PermiteApi { get; set; }
    public bool Activo { get; set; } = true;
}
