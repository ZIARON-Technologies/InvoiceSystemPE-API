namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Solicitud comercial de una cuenta; no modifica la suscripción ni genera cobros.</summary>
public sealed class CustomPlanRequest
{
    /// <summary>Identificador interno.</summary>
    public long Id { get; set; }

    /// <summary>Identificador público de la solicitud.</summary>
    public Guid PublicId { get; set; } = Guid.NewGuid();

    /// <summary>Cuenta que solicita la cotización.</summary>
    public int AccountId { get; set; }

    /// <summary>Clave para evitar duplicados por reintentos.</summary>
    public Guid IdempotencyKey { get; set; }

    /// <summary>Propietario que realizó la solicitud.</summary>
    public Guid RequestedBy { get; set; }

    /// <summary>Cantidad estimada de empresas.</summary>
    public int Companies { get; set; }

    /// <summary>Cantidad estimada de usuarios.</summary>
    public int Users { get; set; }

    /// <summary>Cantidad estimada de comprobantes mensuales.</summary>
    public int MonthlyDocuments { get; set; }

    /// <summary>Indica si la cuenta requiere integración mediante API.</summary>
    public bool RequiresApi { get; set; }

    /// <summary>Descripción adicional de las necesidades.</summary>
    public string Detail { get; set; }

    /// <summary>Fecha UTC de la solicitud.</summary>
    public DateTime RequestedAt { get; set; }

    /// <summary>Instante UTC de retiro de la solicitud por su titular.</summary>
    public DateTime? WithdrawnAt { get; set; }

    /// <summary>Titular que retiró la solicitud.</summary>
    public Guid? WithdrawnBy { get; set; }

    /// <summary>Fecha del cierre administrativo sin contratación.</summary>
    public DateTime? ClosedAt { get; set; }

    /// <summary>Operador que cerró la solicitud.</summary>
    public Guid? ClosedBy { get; set; }

    /// <summary>Motivo informado al titular al cerrar la solicitud.</summary>
    public string ClosingReason { get; set; }

    /// <summary>Versiones históricas de la propuesta comercial.</summary>
    public ICollection<CustomPlanProposal> Proposals { get; set; } = [];

    /// <summary>Cuenta propietaria.</summary>
    public Account Account { get; set; }
}