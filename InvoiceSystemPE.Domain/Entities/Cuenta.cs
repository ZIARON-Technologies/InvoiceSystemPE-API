namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Cliente de la plataforma: quien se registra, se suscribe y agrupa empresas.</summary>
public class Cuenta : EntidadAuditable
{
    public int Id { get; set; }
    public Guid IdPublico { get; set; } = Guid.NewGuid();
    public string Nombre { get; set; } = null!;
    public string CorreoContacto { get; set; } = null!;
    public string? Telefono { get; set; }
    /// <summary>Cuenta de la demo sin registro.</summary>
    public bool EsDemo { get; set; }
    public bool Activo { get; set; } = true;

    public ICollection<Suscripcion> Suscripciones { get; set; } = [];
    public ICollection<Empresa> Empresas { get; set; } = [];
    public ICollection<CuentaUsuario> Usuarios { get; set; } = [];
    public ICollection<ApiKey> ApiKeys { get; set; } = [];
    public ICollection<Perfil> Perfiles { get; set; } = [];
}