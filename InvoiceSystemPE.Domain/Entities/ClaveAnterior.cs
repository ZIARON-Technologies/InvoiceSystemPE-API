namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Contraseña que el usuario ya usó, para no permitir que la vuelva a elegir. Solo se guarda su hash (el mismo que
/// tenía en <see cref="Usuario.PasswordHash"/>); se conservan solo las más recientes.
/// </summary>
public class ClaveAnterior
{
    /// <summary>Identificador interno.</summary>
    public long Id { get; set; }

    /// <summary>Usuario dueño de la contraseña.</summary>
    public int UsuarioId { get; set; }

    /// <summary>Hash con sal de la contraseña reemplazada.</summary>
    public string PasswordHash { get; set; }

    /// <summary>Fecha UTC en que se reemplazó por otra.</summary>
    public DateTime ReemplazadaEl { get; set; }

    /// <summary>Usuario dueño de la contraseña.</summary>
    public Usuario Usuario { get; set; }
}