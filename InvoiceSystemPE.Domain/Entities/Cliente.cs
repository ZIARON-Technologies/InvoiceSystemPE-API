using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Cliente (receptor) registrado por una empresa.
/// </summary>
public class Cliente : EntidadAuditable, IPerteneceAEmpresa
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Guid IdPublico { get; set; } = Guid.NewGuid();

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int EmpresaId { get; set; }

    /// <summary>
    /// Catálogo 06: 1 DNI, 6 RUC, 0 sin documento…
    /// </summary>
    public string TipoDocumentoIdentidad { get; set; } = null!;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string NumeroDocumento { get; set; } = null!;

    /// <summary>
    /// Razón social o nombres y apellidos.
    /// </summary>
    public string Nombre { get; set; } = null!;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Direccion { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Correo { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Telefono { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public bool Activo { get; set; } = true;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Empresa Empresa { get; set; } = null!;
}