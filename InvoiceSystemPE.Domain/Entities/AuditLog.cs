namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Registro de acciones relevantes. Solo se inserta; no se edita ni se borra.
/// </summary>
public class AuditLog
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int? AccountId { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int? CompanyId { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int? UserId { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int? ApiKeyId { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Action { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Entity { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string EntityId { get; set; }

    /// <summary>
    /// JSON con el detalle.
    /// </summary>
    public string Detail { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Ip { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DateTime Date { get; set; }

    /// <summary>
    /// Resultado de la acción (<c>exito</c>, <c>denegado</c> o <c>fallido</c>; ver <c>AuditResults</c>).
    /// </summary>
    public string Result { get; set; } = Common.Security.AuditResults.Success;

    /// <summary>
    /// Identificador de seguimiento de la solicitud o del ciclo que originó el registro, para relacionarlo con los
    /// eventos técnicos y con el código que ve el usuario en un error.
    /// </summary>
    public string Correlation { get; set; }
}