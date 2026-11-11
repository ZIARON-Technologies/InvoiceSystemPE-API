namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Registro de acciones relevantes. Solo se inserta; no se edita ni se borra.</summary>
public class AuditoriaEntity
{
    public long Id { get; set; }
    public int? CuentaId { get; set; }
    public int? EmpresaId { get; set; }
    public int? UsuarioId { get; set; }
    public int? ApiKeyId { get; set; }
    public string Accion { get; set; } = null!;
    public string? Entidad { get; set; }
    public string? EntidadId { get; set; }
    /// <summary>JSON con el detalle.</summary>
    public string? Detalle { get; set; }
    public string? Ip { get; set; }
    public DateTime Fecha { get; set; }
}
