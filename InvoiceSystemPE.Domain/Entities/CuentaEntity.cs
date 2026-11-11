namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Cliente de la plataforma: quien se registra, se suscribe y agrupa empresas.</summary>
public class CuentaEntity : AuditableEntity
{
    public int Id { get; set; }
    public Guid IdPublico { get; set; } = Guid.NewGuid();
    public string Nombre { get; set; } = null!;
    public string CorreoContacto { get; set; } = null!;
    public string? Telefono { get; set; }
    /// <summary>Cuenta de la demo sin registro.</summary>
    public bool EsDemo { get; set; }
    public bool Activo { get; set; } = true;

    public ICollection<SuscripcionEntity> Suscripciones { get; set; } = [];
    public ICollection<EmpresaEntity> Empresas { get; set; } = [];
    public ICollection<CuentaUsuarioEntity> Usuarios { get; set; } = [];
    public ICollection<ApiKeyEntity> ApiKeys { get; set; } = [];
}
