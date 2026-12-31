namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Permiso operativo de plataforma asignado a una persona; no depende de una empresa cliente.</summary>
public sealed class PermisoPlataformaUsuario : EntidadAuditable
{
    /// <summary>Identificador interno.</summary>
    public long Id { get; set; }

    /// <summary>Persona a la que se concedió el permiso.</summary>
    public int UsuarioId { get; set; }

    /// <summary>Código de capacidad operativa.</summary>
    public string Codigo { get; set; }

    /// <summary>Indica si el permiso está habilitado.</summary>
    public bool Activo { get; set; } = true;

    /// <summary>Instante UTC en que deja de estar vigente, si corresponde.</summary>
    public DateTime? ExpiraEl { get; set; }

    /// <summary>Persona titular del permiso.</summary>
    public Usuario Usuario { get; set; }
}