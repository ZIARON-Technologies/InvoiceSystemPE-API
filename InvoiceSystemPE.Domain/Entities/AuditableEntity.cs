namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Campos de auditoría comunes. Las fechas se guardan en UTC y las completa el contexto de datos.</summary>
public abstract class AuditableEntity
{
    public DateTime CreadoEl { get; set; }
    /// <summary>Id del usuario que creó el registro (null si fue un proceso o la API).</summary>
    public int? CreadoPor { get; set; }
    public DateTime? ModificadoEl { get; set; }
    public int? ModificadoPor { get; set; }
}
