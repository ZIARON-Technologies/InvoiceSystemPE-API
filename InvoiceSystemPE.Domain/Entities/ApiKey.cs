using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Clave de acceso a la API pública. Solo se guarda su hash.
/// </summary>
public class ApiKey : AuditableEntity
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Identificador seguro para la API; nunca se expone la clave interna.
    /// </summary>
    public Guid PublicId { get; set; } = Guid.NewGuid();

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int AccountId { get; set; }

    /// <summary>
    /// Empresa autorizada. Las claves sin empresa se rechazan y no sirven para operar toda la cuenta.
    /// </summary>
    public int? CompanyId { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// Parte visible que permite identificarla.
    /// </summary>
    public string Prefix { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string KeyHash { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public ApiKeyEnvironment Environment { get; set; } = ApiKeyEnvironment.Test;

    /// <summary>Permite consultar y descargar documentos de la empresa autorizada.</summary>
    public bool AllowsQuery { get; set; }

    /// <summary>Permite emitir comprobantes y crear o enviar guías de la empresa autorizada.</summary>
    public bool AllowsIssuance { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DateTime? Expires { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DateTime? LastUsedAt { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public bool Revoked { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Account Account { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Company Company { get; set; }
}