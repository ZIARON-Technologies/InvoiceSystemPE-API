namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Desafío efímero creado después de validar contraseña y antes de abrir una sesión MFA.</summary>
public class DesafioMfa
{
    /// <summary>Identificador interno.</summary>
    public int Id { get; set; }

    /// <summary>Identificador público impredecible que conoce el navegador.</summary>
    public Guid IdPublico { get; set; } = Guid.NewGuid();

    /// <summary>Usuario que inició el desafío.</summary>
    public int UsuarioId { get; set; }

    /// <summary>Vencimiento UTC del desafío.</summary>
    public DateTime Expira { get; set; }

    /// <summary>Intentos de código realizados en este desafío.</summary>
    public int Intentos { get; set; }

    /// <summary>
    /// Se pidió un código al celular verificado (respaldo); desde entonces el segundo paso también acepta ese código,
    /// que comprueba el proveedor.
    /// </summary>
    public bool CodigoTelefonoEnviado { get; set; }

    /// <summary>Fecha UTC de consumo; impide reutilizar el desafío.</summary>
    public DateTime? ConsumidoEl { get; set; }

    /// <summary>Usuario que inició el desafío.</summary>
    public Usuario Usuario { get; set; } = null!;
}