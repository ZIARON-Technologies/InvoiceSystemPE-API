namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Permiso operativo de plataforma asignado a una persona; no depende de una empresa cliente.</summary>
public sealed class PlatformUserPermission : AuditableEntity
{
    /// <summary>Identificador interno.</summary>
    public long Id { get; set; }

    /// <summary>Persona a la que se concedió el permiso.</summary>
    public int UserId { get; set; }

    /// <summary>Código de capacidad operativa.</summary>
    public string Code { get; set; }

    /// <summary>Indica si el permiso está habilitado.</summary>
    public bool Active { get; set; } = true;

    /// <summary>Instante UTC en que deja de estar vigente, si corresponde.</summary>
    public DateTime? ExpiresAt { get; set; }

    /// <summary>Persona titular del permiso.</summary>
    public AppUser User { get; set; }
}