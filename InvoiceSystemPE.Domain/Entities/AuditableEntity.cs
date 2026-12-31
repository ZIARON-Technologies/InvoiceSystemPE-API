namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Campos de auditoría comunes. Las fechas se guardan en UTC y las completa el contexto de datos.
/// </summary>
public abstract class AuditableEntity
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Id del usuario que creó el registro (null si fue un proceso o la API).
    /// </summary>
    public int? CreatedBy { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DateTime? ModifiedAt { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int? ModifiedBy { get; set; }
}