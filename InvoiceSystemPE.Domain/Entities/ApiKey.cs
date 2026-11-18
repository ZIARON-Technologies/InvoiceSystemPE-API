using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Clave de acceso a la API pública. Solo se guarda su hash.
/// </summary>
public class ApiKey : EntidadAuditable
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Identificador seguro para la API; nunca se expone la clave interna.
    /// </summary>
    public Guid IdPublico { get; set; } = Guid.NewGuid();

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int CuentaId { get; set; }

    /// <summary>
    /// null = sirve para todas las empresas de la cuenta.
    /// </summary>
    public int? EmpresaId { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Nombre { get; set; } = null!;

    /// <summary>
    /// Parte visible que permite identificarla.
    /// </summary>
    public string Prefijo { get; set; } = null!;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string HashClave { get; set; } = null!;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public AmbienteApiKey Ambiente { get; set; } = AmbienteApiKey.Prueba;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DateTime? Expira { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DateTime? UltimoUso { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public bool Revocada { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Cuenta Cuenta { get; set; } = null!;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Empresa Empresa { get; set; }
}