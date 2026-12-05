using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Comprobante electrónico: factura (01), boleta (03), nota de crédito (07) o nota de débito (08).
/// Los datos del cliente se copian aquí porque el comprobante es un documento legal que no debe
/// cambiar si luego se edita al cliente. Nunca se borra.
/// </summary>
public class Comprobante : EntidadAuditable, IPerteneceAEmpresa
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Guid IdPublico { get; set; } = Guid.NewGuid();

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int EmpresaId { get; set; }

    // Identificación
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string TipoDocumento { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Serie { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int Numero { get; set; }

    /// <summary>
    /// Fecha y hora de emisión en hora de Perú (la que va en el XML).
    /// </summary>
    public DateTime FechaEmision { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DateOnly? FechaVencimiento { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Moneda { get; set; } = "PEN";

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public decimal? TipoCambio { get; set; }

    /// <summary>
    /// Catálogo 51: 0101 venta interna.
    /// </summary>
    public string TipoOperacion { get; set; } = "0101";

    // Cliente (copia)
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int? ClienteId { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string ClienteTipoDocumento { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string ClienteNumeroDocumento { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string ClienteNombre { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string ClienteDireccion { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string ClienteCorreo { get; set; }

    // Totales
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public decimal TotalGravado { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public decimal TotalExonerado { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public decimal TotalInafecto { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public decimal TotalGratuito { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public decimal TotalExportacion { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public decimal DescuentoGlobal { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public decimal TotalDescuentos { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public decimal TotalIgv { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public decimal TotalIcbper { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public decimal TotalImpuestos { get; set; }

    /// <summary>
    /// Porcentaje de IGV vigente al emitir.
    /// </summary>
    public decimal PorcentajeIgv { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public decimal Total { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string MontoEnLetras { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public FormaPago FormaPago { get; set; } = FormaPago.Contado;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Observaciones { get; set; }

    /// <summary>
    /// Total precio de venta (TaxInclusiveAmount): valor de venta más impuestos, antes de descontar los anticipos.
    /// </summary>
    public decimal TotalPrecioVenta { get; set; }

    /// <summary>
    /// La factura es por un anticipo: después se descuenta en la factura final.
    /// </summary>
    public bool EsAnticipo { get; set; }

    /// <summary>
    /// Total de los anticipos descontados (con impuestos).
    /// </summary>
    public decimal TotalAnticipos { get; set; }

    /// <summary>
    /// Valor de venta gravado de los anticipos descontados (cargo/descuento 04).
    /// </summary>
    public decimal AnticiposGravado { get; set; }

    /// <summary>
    /// Valor de venta exonerado de los anticipos descontados (cargo/descuento 05).
    /// </summary>
    public decimal AnticiposExonerado { get; set; }

    /// <summary>
    /// Valor de venta inafecto de los anticipos descontados (cargo/descuento 06).
    /// </summary>
    public decimal AnticiposInafecto { get; set; }

    /// <summary>
    /// Detracción: código del bien o servicio (catálogo 54).
    /// </summary>
    public string DetraccionCodigo { get; set; }

    /// <summary>
    /// Detracción: porcentaje.
    /// </summary>
    public decimal? DetraccionPorcentaje { get; set; }

    /// <summary>
    /// Detracción: monto a depositar, en soles y sin decimales.
    /// </summary>
    public decimal? DetraccionMonto { get; set; }

    /// <summary>
    /// Detracción: cuenta del emisor en el Banco de la Nación.
    /// </summary>
    public string DetraccionCuenta { get; set; }

    /// <summary>
    /// Detracción: medio de pago (catálogo 59; 001 depósito en cuenta).
    /// </summary>
    public string DetraccionMedioPago { get; set; }

    /// <summary>
    /// Percepción: régimen (catálogo 53: 51, 52 o 53).
    /// </summary>
    public string PercepcionCodigo { get; set; }

    /// <summary>
    /// Percepción: tasa como porcentaje (2, 1 o 0.5).
    /// </summary>
    public decimal? PercepcionPorcentaje { get; set; }

    /// <summary>
    /// Percepción: base imponible en soles (importe total).
    /// </summary>
    public decimal? PercepcionBase { get; set; }

    /// <summary>
    /// Percepción: monto percibido en soles.
    /// </summary>
    public decimal? PercepcionMonto { get; set; }

    /// <summary>
    /// Percepción: total a cobrar en soles (importe total más la percepción).
    /// </summary>
    public decimal? PercepcionTotal { get; set; }

    /// <summary>
    /// Retención del IGV: porcentaje (3).
    /// </summary>
    public decimal? RetencionPorcentaje { get; set; }

    /// <summary>
    /// Retención del IGV: importe de la operación, en la moneda del comprobante.
    /// </summary>
    public decimal? RetencionBase { get; set; }

    /// <summary>
    /// Retención del IGV: monto retenido, en la moneda del comprobante.
    /// </summary>
    public decimal? RetencionMonto { get; set; }

    // Documento que modifica (solo notas de crédito y débito)
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public long? DocumentoModificadoId { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string DocModificadoTipo { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string DocModificadoSerie { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int? DocModificadoNumero { get; set; }

    /// <summary>
    /// Catálogo 09 (crédito) o 10 (débito).
    /// </summary>
    public string MotivoCodigo { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string MotivoDescripcion { get; set; }

    // Envío a SUNAT
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public EstadoComprobante Estado { get; set; } = EstadoComprobante.Borrador;

    /// <summary>
    /// Resumen de la firma digital (va en el PDF y en el QR).
    /// </summary>
    public string CodigoHash { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string RutaXml { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string RutaCdr { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string RutaPdf { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string SunatCodigo { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string SunatMensaje { get; set; }

    /// <summary>
    /// JSON con las observaciones del CDR.
    /// </summary>
    public string SunatObservaciones { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DateTime? FechaEnvio { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DateTime? FechaRespuesta { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int IntentosEnvio { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public DateTime? ProximoIntento { get; set; }

    // Origen
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public OrigenComprobante Origen { get; set; } = OrigenComprobante.Panel;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int? ApiKeyId { get; set; }

    /// <summary>
    /// Evita duplicados si la API recibe dos veces el mismo pedido.
    /// </summary>
    public string ClaveIdempotencia { get; set; }

    /// <summary>Huella de la solicitud asociada a la clave de idempotencia.</summary>
    public string HuellaIdempotencia { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public byte[] RowVersion { get; set; } = [];

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Empresa Empresa { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Cliente Cliente { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public Comprobante DocumentoModificado { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public ApiKey ApiKey { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public ICollection<ComprobanteItem> Items { get; set; } = [];

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public ICollection<ComprobanteCuota> Cuotas { get; set; } = [];

    /// <summary>
    /// Anticipos descontados en esta factura.
    /// </summary>
    public ICollection<ComprobanteAnticipo> Anticipos { get; set; } = [];
}