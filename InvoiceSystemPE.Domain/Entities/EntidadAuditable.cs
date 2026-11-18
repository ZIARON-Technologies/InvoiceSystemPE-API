namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Campos de auditoría comunes. Las fechas se guardan en UTC y las completa el contexto de datos.
/// </summary>
public abstract class EntidadAuditable
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DateTime CreadoEl { get; set; }

    /// <summary>
    /// Id del usuario que creó el registro (null si fue un proceso o la API).
    /// </summary>
    public int? CreadoPor { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DateTime? ModificadoEl { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int? ModificadoPor { get; set; }
}