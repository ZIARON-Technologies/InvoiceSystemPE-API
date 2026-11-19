using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Código corto de un solo uso enviado por un canal (correo o, en el futuro, SMS). Solo se guarda su hash (PBKDF2 con
/// sal), su vencimiento y los intentos realizados: el valor original nunca llega a la base de datos.
/// </summary>
public class CodigoVerificacion
{
    /// <summary>Identificador interno.</summary>
    public int Id { get; set; }

    /// <summary>Usuario al que se envió el código.</summary>
    public int UsuarioId { get; set; }

    /// <summary>Para qué sirve el código.</summary>
    public PropositoCodigoVerificacion Proposito { get; set; }

    /// <summary>Hash con sal del código (el mismo algoritmo que las contraseñas).</summary>
    public string HashCodigo { get; set; } = null!;

    /// <summary>Fecha UTC de emisión.</summary>
    public DateTime CreadoEl { get; set; }

    /// <summary>Vencimiento UTC del código.</summary>
    public DateTime Expira { get; set; }

    /// <summary>Intentos fallidos con este código; al llegar al máximo deja de aceptarse.</summary>
    public int Intentos { get; set; }

    /// <summary>Fecha UTC en que se usó o se invalidó; impide reutilizarlo.</summary>
    public DateTime? ConsumidoEl { get; set; }

    /// <summary>Usuario al que se envió el código.</summary>
    public Usuario Usuario { get; set; } = null!;
}