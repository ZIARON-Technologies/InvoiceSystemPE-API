namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Comprobante privado de transferencia pendiente de revisión; no acredita el pago.</summary>
public sealed class VoucherTransferencia : EntidadAuditable
{
    /// <summary>Identificador interno.</summary>
    public long Id { get; set; }

    /// <summary>Identificador público.</summary>
    public Guid IdPublico { get; set; } = Guid.NewGuid();

    /// <summary>Cuenta titular.</summary>
    public int CuentaId { get; set; }

    /// <summary>Orden comercial asociada.</summary>
    public long OrdenContratacionId { get; set; }

    /// <summary>Destino indicado por el titular al adjuntar el voucher.</summary>
    public int DestinoTransferenciaId { get; set; }

    /// <summary>Destino bancario conservado para la revisión histórica.</summary>
    public DestinoTransferencia DestinoTransferencia { get; set; }

    /// <summary>Ruta privada relativa, generada por el servidor.</summary>
    public string Ruta { get; set; }

    /// <summary>Huella SHA-256 del archivo.</summary>
    public string HashSha256 { get; set; }

    /// <summary>Tipo del archivo comprobado por firma.</summary>
    public string TipoContenido { get; set; }

    /// <summary>Tamaño en bytes.</summary>
    public long Tamano { get; set; }

    /// <summary>Usuario propietario que adjuntó el archivo.</summary>
    public Guid EnviadoPor { get; set; }

    /// <summary>Indica que el voucher requiere revisión; no implica pago confirmado.</summary>
    public bool PendienteRevision { get; set; } = true;

    /// <summary>Resultado de la revisión; nulo mientras esté pendiente.</summary>
    public bool? Aprobado { get; set; }

    /// <summary>Identificador público del operador que resolvió el voucher.</summary>
    public Guid? ResueltoPor { get; set; }

    /// <summary>Instante UTC de la decisión.</summary>
    public DateTime? ResueltoEl { get; set; }

    /// <summary>Motivo de la decisión, sin datos sensibles.</summary>
    public string MotivoResolucion { get; set; }

    /// <summary>Huella de entidad y referencia bancaria verificada, para evitar duplicados.</summary>
    public string HashReferenciaBancaria { get; set; }

    /// <summary>Entidad financiera que recibió el abono, cuando se aprobó.</summary>
    public int? EntidadFinancieraId { get; set; }

    /// <summary>Entidad financiera asociada al abono.</summary>
    public EntidadFinanciera EntidadFinanciera { get; set; }

    /// <summary>Orden asociada.</summary>
    public OrdenContratacion Orden { get; set; }

    /// <summary>Cuenta titular.</summary>
    public Cuenta Cuenta { get; set; }
}