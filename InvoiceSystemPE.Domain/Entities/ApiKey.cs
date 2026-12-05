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
    /// Empresa autorizada. Las claves sin empresa se rechazan y no sirven para operar toda la cuenta.
    /// </summary>
    public int? EmpresaId { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Nombre { get; set; }

    /// <summary>
    /// Parte visible que permite identificarla.
    /// </summary>
    public string Prefijo { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string HashClave { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public AmbienteApiKey Ambiente { get; set; } = AmbienteApiKey.Prueba;

    /// <summary>Permite consultar y descargar documentos de la empresa autorizada.</summary>
    public bool PermiteConsulta { get; set; }

    /// <summary>Permite emitir comprobantes y crear o enviar guías de la empresa autorizada.</summary>
    public bool PermiteEmision { get; set; }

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
    public Cuenta Cuenta { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Empresa Empresa { get; set; }
}