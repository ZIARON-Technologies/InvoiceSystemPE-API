namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Código de retorno de SUNAT (errores, rechazos y observaciones) con su descripción oficial. Tabla maestra
/// global: se carga desde la semilla y se puede corregir en la base sin desplegar.
/// </summary>
public class SunatResponseCode : AuditableEntity
{
    /// <summary>
    /// Identificador interno.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Código de cuatro dígitos ("0100", "2800").
    /// </summary>
    public string Code { get; set; }

    /// <summary>
    /// Descripción oficial publicada por SUNAT.
    /// </summary>
    public string Description { get; set; }

    /// <summary>
    /// Indica si el código sigue vigente para mostrarse.
    /// </summary>
    public bool Active { get; set; } = true;
}