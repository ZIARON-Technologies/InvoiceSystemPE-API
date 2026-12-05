namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Distrito del Perú con su código de ubigeo del INEI (tabla maestra global).
/// </summary>
public class Ubigeo
{
    /// <summary>
    /// Código de 6 dígitos (departamento, provincia, distrito).
    /// </summary>
    public string Codigo { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Departamento { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Provincia { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Distrito { get; set; }
}