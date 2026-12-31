namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Comprobante privado de transferencia pendiente de revisión; no acredita el pago.</summary>
public sealed class TransferVoucher : AuditableEntity
{
    /// <summary>Identificador interno.</summary>
    public long Id { get; set; }

    /// <summary>Identificador público.</summary>
    public Guid PublicId { get; set; } = Guid.NewGuid();

    /// <summary>Cuenta titular.</summary>
    public int AccountId { get; set; }

    /// <summary>Orden comercial asociada.</summary>
    public long SubscriptionOrderId { get; set; }

    /// <summary>Destino indicado por el titular al adjuntar el voucher.</summary>
    public int TransferDestinationId { get; set; }

    /// <summary>Destino bancario conservado para la revisión histórica.</summary>
    public TransferDestination TransferDestination { get; set; }

    /// <summary>Ruta privada relativa, generada por el servidor.</summary>
    public string Path { get; set; }

    /// <summary>Huella SHA-256 del archivo.</summary>
    public string HashSha256 { get; set; }

    /// <summary>Tipo del archivo comprobado por firma.</summary>
    public string ContentType { get; set; }

    /// <summary>Tamaño en bytes.</summary>
    public long Size { get; set; }

    /// <summary>Usuario propietario que adjuntó el archivo.</summary>
    public Guid SentBy { get; set; }

    /// <summary>Indica que el voucher requiere revisión; no implica pago confirmado.</summary>
    public bool ReviewPending { get; set; } = true;

    /// <summary>Resultado de la revisión; nulo mientras esté pendiente.</summary>
    public bool? Approved { get; set; }

    /// <summary>Identificador público del operador que resolvió el voucher.</summary>
    public Guid? ResolvedBy { get; set; }

    /// <summary>Instante UTC de la decisión.</summary>
    public DateTime? ResolvedAt { get; set; }

    /// <summary>Motivo de la decisión, sin datos sensibles.</summary>
    public string ResolutionReason { get; set; }

    /// <summary>Huella de entidad y referencia bancaria verificada, para evitar duplicados.</summary>
    public string BankReferenceHash { get; set; }

    /// <summary>Entidad financiera que recibió el abono, cuando se aprobó.</summary>
    public int? FinancialInstitutionId { get; set; }

    /// <summary>Entidad financiera asociada al abono.</summary>
    public FinancialInstitution FinancialInstitution { get; set; }

    /// <summary>Orden asociada.</summary>
    public SubscriptionOrder Order { get; set; }

    /// <summary>Cuenta titular.</summary>
    public Account Account { get; set; }
}