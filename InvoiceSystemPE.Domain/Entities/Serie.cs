using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Serie de numeración por tipo de documento (F001, B001…).
/// </summary>
public class Serie : EntidadAuditable, IPerteneceAEmpresa
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int EmpresaId { get; set; }

    /// <summary>
    /// Catálogo 01: 01 factura, 03 boleta, 07 nota de crédito, 08 nota de débito.
    /// </summary>
    public string TipoDocumento { get; set; } = null!;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Codigo { get; set; } = null!;

    /// <summary>
    /// Último número usado; el siguiente comprobante toma UltimoNumero + 1.
    /// </summary>
    public int UltimoNumero { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public bool Activo { get; set; } = true;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public byte[] RowVersion { get; set; } = [];

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Empresa Empresa { get; set; } = null!;
}