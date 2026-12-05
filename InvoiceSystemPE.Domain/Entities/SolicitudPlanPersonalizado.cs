namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Solicitud comercial de una cuenta; no modifica la suscripción ni genera cobros.</summary>
public sealed class SolicitudPlanPersonalizado
{
    /// <summary>Identificador interno.</summary>
    public long Id { get; set; }

    /// <summary>Identificador público de la solicitud.</summary>
    public Guid IdPublico { get; set; } = Guid.NewGuid();

    /// <summary>Cuenta que solicita la cotización.</summary>
    public int CuentaId { get; set; }

    /// <summary>Clave para evitar duplicados por reintentos.</summary>
    public Guid ClaveIdempotencia { get; set; }

    /// <summary>Propietario que realizó la solicitud.</summary>
    public Guid SolicitadoPor { get; set; }

    /// <summary>Cantidad estimada de empresas.</summary>
    public int Empresas { get; set; }

    /// <summary>Cantidad estimada de usuarios.</summary>
    public int Usuarios { get; set; }

    /// <summary>Cantidad estimada de comprobantes mensuales.</summary>
    public int ComprobantesMensuales { get; set; }

    /// <summary>Indica si la cuenta requiere integración mediante API.</summary>
    public bool RequiereApi { get; set; }

    /// <summary>Descripción adicional de las necesidades.</summary>
    public string Detalle { get; set; }

    /// <summary>Fecha UTC de la solicitud.</summary>
    public DateTime SolicitadoEl { get; set; }

    /// <summary>Instante UTC de retiro de la solicitud por su titular.</summary>
    public DateTime? RetiradaEl { get; set; }

    /// <summary>Titular que retiró la solicitud.</summary>
    public Guid? RetiradaPor { get; set; }

    /// <summary>Fecha del cierre administrativo sin contratación.</summary>
    public DateTime? CerradaEl { get; set; }

    /// <summary>Operador que cerró la solicitud.</summary>
    public Guid? CerradaPor { get; set; }

    /// <summary>Motivo informado al titular al cerrar la solicitud.</summary>
    public string MotivoCierre { get; set; }

    /// <summary>Versiones históricas de la propuesta comercial.</summary>
    public ICollection<PropuestaPlanPersonalizado> Propuestas { get; set; } = [];

    /// <summary>Cuenta propietaria.</summary>
    public Cuenta Cuenta { get; set; }
}