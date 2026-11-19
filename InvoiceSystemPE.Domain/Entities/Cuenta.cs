namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Cliente de la plataforma: quien se registra, se suscribe y agrupa empresas.
/// </summary>
public class Cuenta : EntidadAuditable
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
    public string Nombre { get; set; } = null!;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string CorreoContacto { get; set; } = null!;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Telefono { get; set; }

    /// <summary>
    /// Cuenta de la demo sin registro: datos ficticios, una por visitante, sin API keys, credenciales de producción,
    /// invitaciones ni envío de correos.
    /// </summary>
    public bool EsDemo { get; set; }

    /// <summary>Vencimiento (UTC) de una cuenta demo; al pasar, su usuario se desactiva y sus sesiones se cierran.</summary>
    public DateTime? DemoExpira { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public bool Activo { get; set; } = true;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public ICollection<Suscripcion> Suscripciones { get; set; } = [];

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public ICollection<Empresa> Empresas { get; set; } = [];

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public ICollection<CuentaUsuario> Usuarios { get; set; } = [];

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public ICollection<ApiKey> ApiKeys { get; set; } = [];

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public ICollection<Perfil> Perfiles { get; set; } = [];
}