using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Comprobante electrónico: factura (01), boleta (03), nota de crédito (07) o nota de débito (08).
/// Los datos del cliente se copian aquí porque el comprobante es un documento legal que no debe
/// cambiar si luego se edita al cliente. Nunca se borra.
/// </summary>
public class ComprobanteEntity : AuditableEntity, IPerteneceAEmpresa
{
    public long Id { get; set; }
    public Guid IdPublico { get; set; } = Guid.NewGuid();
    public int EmpresaId { get; set; }

    // Identificación
    public string TipoDocumento { get; set; } = null!;
    public string Serie { get; set; } = null!;
    public int Numero { get; set; }
    /// <summary>Fecha y hora de emisión en hora de Perú (la que va en el XML).</summary>
    public DateTime FechaEmision { get; set; }
    public DateOnly? FechaVencimiento { get; set; }
    public string Moneda { get; set; } = "PEN";
    public decimal? TipoCambio { get; set; }
    /// <summary>Catálogo 51: 0101 venta interna.</summary>
    public string TipoOperacion { get; set; } = "0101";

    // Cliente (copia)
    public int? ClienteId { get; set; }
    public string ClienteTipoDocumento { get; set; } = null!;
    public string ClienteNumeroDocumento { get; set; } = null!;
    public string ClienteNombre { get; set; } = null!;
    public string? ClienteDireccion { get; set; }
    public string? ClienteCorreo { get; set; }

    // Totales
    public decimal TotalGravado { get; set; }
    public decimal TotalExonerado { get; set; }
    public decimal TotalInafecto { get; set; }
    public decimal TotalGratuito { get; set; }
    public decimal TotalExportacion { get; set; }
    public decimal DescuentoGlobal { get; set; }
    public decimal TotalDescuentos { get; set; }
    public decimal TotalIgv { get; set; }
    public decimal TotalIcbper { get; set; }
    public decimal TotalImpuestos { get; set; }
    /// <summary>Porcentaje de IGV vigente al emitir.</summary>
    public decimal PorcentajeIgv { get; set; }
    public decimal Total { get; set; }
    public string MontoEnLetras { get; set; } = null!;
    public FormaPago FormaPago { get; set; } = FormaPago.Contado;
    public string? Observaciones { get; set; }

    // Documento que modifica (solo notas de crédito y débito)
    public long? DocumentoModificadoId { get; set; }
    public string? DocModificadoTipo { get; set; }
    public string? DocModificadoSerie { get; set; }
    public int? DocModificadoNumero { get; set; }
    /// <summary>Catálogo 09 (crédito) o 10 (débito).</summary>
    public string? MotivoCodigo { get; set; }
    public string? MotivoDescripcion { get; set; }

    // Envío a SUNAT
    public EstadoComprobante Estado { get; set; } = EstadoComprobante.Borrador;
    /// <summary>Resumen de la firma digital (va en el PDF y en el QR).</summary>
    public string? CodigoHash { get; set; }
    public string? RutaXml { get; set; }
    public string? RutaCdr { get; set; }
    public string? RutaPdf { get; set; }
    public string? SunatCodigo { get; set; }
    public string? SunatMensaje { get; set; }
    /// <summary>JSON con las observaciones del CDR.</summary>
    public string? SunatObservaciones { get; set; }
    public DateTime? FechaEnvio { get; set; }
    public DateTime? FechaRespuesta { get; set; }
    public int IntentosEnvio { get; set; }
    public DateTime? ProximoIntento { get; set; }

    // Origen
    public OrigenComprobante Origen { get; set; } = OrigenComprobante.Panel;
    public int? ApiKeyId { get; set; }
    /// <summary>Evita duplicados si la API recibe dos veces el mismo pedido.</summary>
    public string? ClaveIdempotencia { get; set; }

    public byte[] RowVersion { get; set; } = [];

    public EmpresaEntity Empresa { get; set; } = null!;
    public ClienteEntity? Cliente { get; set; }
    public ComprobanteEntity? DocumentoModificado { get; set; }
    public ApiKeyEntity? ApiKey { get; set; }
    public ICollection<ComprobanteItemEntity> Items { get; set; } = [];
    public ICollection<ComprobanteCuotaEntity> Cuotas { get; set; } = [];
}
