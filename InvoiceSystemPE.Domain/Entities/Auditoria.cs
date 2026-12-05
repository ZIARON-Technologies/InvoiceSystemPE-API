namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Registro de acciones relevantes. Solo se inserta; no se edita ni se borra.
/// </summary>
public class Auditoria
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int? CuentaId { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int? EmpresaId { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int? UsuarioId { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int? ApiKeyId { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Accion { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Entidad { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string EntidadId { get; set; }

    /// <summary>
    /// JSON con el detalle.
    /// </summary>
    public string Detalle { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Ip { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DateTime Fecha { get; set; }

    /// <summary>
    /// Resultado de la acción (<c>exito</c>, <c>denegado</c> o <c>fallido</c>; ver <c>ResultadosAuditoria</c>).
    /// </summary>
    public string Resultado { get; set; } = Common.Seguridad.ResultadosAuditoria.Exito;

    /// <summary>
    /// Identificador de seguimiento de la solicitud o del ciclo que originó el registro, para relacionarlo con los
    /// eventos técnicos y con el código que ve el usuario en un error.
    /// </summary>
    public string Correlacion { get; set; }
}