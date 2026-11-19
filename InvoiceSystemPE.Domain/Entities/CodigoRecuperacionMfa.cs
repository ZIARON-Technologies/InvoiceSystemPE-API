namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Código de recuperación de un solo uso para una cuenta con MFA.</summary>
public class CodigoRecuperacionMfa
{
    /// <summary>Identificador interno.</summary>
    public int Id { get; set; }

    /// <summary>Usuario propietario del código.</summary>
    public int UsuarioId { get; set; }

    /// <summary>Hash SHA-256 del código entregado una sola vez.</summary>
    public string HashCodigo { get; set; } = null!;

    /// <summary>Fecha UTC en que el código fue usado; nula mientras siga disponible.</summary>
    public DateTime? UsadoEl { get; set; }

    /// <summary>Usuario propietario.</summary>
    public Usuario Usuario { get; set; } = null!;
}