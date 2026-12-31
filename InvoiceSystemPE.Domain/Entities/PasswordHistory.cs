namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Contraseña que el usuario ya usó, para no permitir que la vuelva a elegir. Solo se guarda su hash (el mismo que
/// tenía en <see cref="AppUser.PasswordHash"/>); se conservan solo las más recientes.
/// </summary>
public class PasswordHistory
{
    /// <summary>Identificador interno.</summary>
    public long Id { get; set; }

    /// <summary>Usuario dueño de la contraseña.</summary>
    public int UserId { get; set; }

    /// <summary>Hash con sal de la contraseña reemplazada.</summary>
    public string PasswordHash { get; set; }

    /// <summary>Fecha UTC en que se reemplazó por otra.</summary>
    public DateTime ReplacedAt { get; set; }

    /// <summary>Usuario dueño de la contraseña.</summary>
    public AppUser User { get; set; }
}