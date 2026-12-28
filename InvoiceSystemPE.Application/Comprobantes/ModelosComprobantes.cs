using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Application.Comprobantes;

/// <summary>Cliente del comprobante: uno ya registrado (<paramref name="IdPublico"/>) o los datos escritos al emitir.</summary>
/// <param name="IdPublico">Cliente registrado. Si se envía, los demás campos se ignoran.</param>
/// <param name="TipoDocumento">Catálogo 06: 6 RUC, 1 DNI, 4 carné de extranjería, 7 pasaporte, 0 sin documento (solo boleta).</param>
/// <param name="NumeroDocumento">Número del documento.</param>
/// <param name="Nombre">Nombre o razón social.</param>
/// <param name="Direccion">Dirección (opcional).</param>
/// <param name="Correo">Correo para enviarle el comprobante (opcional).</param>
public sealed record DatosClienteComprobante(
    Guid? IdPublico,
    string TipoDocumento,
    string NumeroDocumento,
    string Nombre,
    string Direccion,
    string Correo);

/// <summary>
/// Un ítem tal como lo ingresa el usuario.
/// </summary>
/// <param name="Codigo">Código interno del producto (opcional).</param>
/// <param name="Descripcion">Descripción que aparece en el comprobante.</param>
/// <param name="UnidadMedida">Catálogo 03: NIU unidad, ZZ servicio… Por defecto NIU.</param>
/// <param name="Cantidad">Cantidad (hasta 10 decimales).</param>
/// <param name="PrecioUnitario">Precio unitario <b>con IGV</b>; en operaciones gratuitas, el valor referencial.</param>
/// <param name="TipoAfectacionIgv">Catálogo 07: 10 gravado, 20 exonerado, 30 inafecto… Por defecto 10.</param>
/// <param name="DescuentoPorcentaje">Descuento del ítem, de 0 a 100.</param>
/// <param name="AfectoIcbper">Si es una bolsa de plástico (la cantidad es el número de bolsas).</param>
/// <param name="CodigoProductoSunat">Catálogo 25, 8 dígitos (opcional).</param>
public sealed record DatosItemComprobante(
    string Codigo,
    string Descripcion,
    string UnidadMedida,
    decimal Cantidad,
    decimal PrecioUnitario,
    string TipoAfectacionIgv,
    decimal DescuentoPorcentaje,
    bool AfectoIcbper,
    string CodigoProductoSunat)
{
    /// <summary>
    /// Descuento del ítem como importe <b>con IGV</b> (lo que el cliente deja de pagar por la línea); alternativa al
    /// porcentaje, no ambos.
    /// </summary>
    public decimal DescuentoMonto { get; init; }
}

/// <summary>
/// Cuota de una factura al crédito.
/// </summary>
/// <param name="Monto">Monto de la cuota.</param>
/// <param name="FechaVencimiento">Fecha de pago; posterior a la de emisión.</param>
public sealed record DatosCuota(decimal Monto, DateOnly FechaVencimiento);

/// <summary>
/// Documento y sustento obligatorios al emitir una nota electrónica.
/// </summary>
/// <param name="DocumentoModificadoIdPublico">Factura electrónica o boleta electrónica aceptada que la nota modifica.</param>
/// <param name="MotivoCodigo">Catálogo 09 para crédito o catálogo 10 para débito.</param>
/// <param name="Sustento">Motivo legible para SUNAT, de 1 a 500 caracteres sin saltos de línea.</param>
public sealed record DatosNota(Guid? DocumentoModificadoIdPublico, string MotivoCodigo, string Sustento);

/// <summary>
/// Lo que se necesita para emitir una factura, boleta o nota electrónica.
/// </summary>
/// <param name="TipoDocumento">01 factura, 03 boleta, 07 nota de crédito u 08 nota de débito.</param>
/// <param name="Serie">Serie activa del tipo de documento (F001, B001…). El número lo asigna el sistema.</param>
/// <param name="Moneda">PEN, USD o EUR. Por defecto PEN.</param>
/// <param name="Cliente">Cliente. En una boleta de hasta S/ 700 puede omitirse ("Clientes varios").</param>
/// <param name="Items">Ítems del comprobante (al menos uno).</param>
/// <param name="DescuentoGlobalPorcentaje">Descuento sobre el total, de 0 a 100.</param>
/// <param name="FormaPago">Contado (por defecto) o crédito. Solo aplica a la factura.</param>
/// <param name="Cuotas">Cuotas, si la factura es al crédito.</param>
/// <param name="FechaVencimiento">Fecha de vencimiento de la factura (opcional).</param>
/// <param name="Observaciones">Notas internas; no van al XML.</param>
/// <param name="ClaveIdempotencia">
/// Identificador único del pedido elegido por quien llama. Si llega dos veces (por ejemplo, un reintento por mala
/// conexión), se devuelve el comprobante ya creado en lugar de emitir otro.
/// </param>
/// <param name="EnviarAhora">Si se envía a SUNAT en la misma petición (por defecto sí). Si no, lo envía el Worker.</param>
/// <param name="FechaEmision">
/// Fecha de la venta (hora de Perú). Vacía: hoy. Puede ser anterior, hasta <see cref="OpcionesEmision.DiasAtrasoMaximo"/>
/// días (plazo de envío de SUNAT); nunca futura.
/// </param>
/// <param name="Nota">Referencia, motivo y sustento; obligatorio para los tipos 07 y 08.</param>
/// <param name="TipoOperacion">
/// Catálogo 51. Vacío: venta interna (0101). Factura: 0200/0201 exportación, 1001 sujeta a detracción, 2001 sujeta a
/// percepción. Las notas toman el del comprobante que modifican.
/// </param>
/// <param name="TipoCambio">Soles por unidad de la moneda; obligatorio si la moneda no es PEN (hasta 3 decimales).</param>
/// <param name="Detraccion">Datos de la detracción; obligatorio con la operación 1001.</param>
/// <param name="Percepcion">Régimen de percepción; obligatorio con la operación 2001 (solo al contado).</param>
/// <param name="RetencionIgv">Si el cliente, agente de retención, retiene el 3 % del IGV (factura de más de S/ 700).</param>
/// <param name="EsAnticipo">Si la factura documenta un anticipo recibido.</param>
/// <param name="Anticipos">Facturas de anticipo aceptadas del mismo cliente y moneda que se deducen en esta factura.</param>
public sealed record DatosEmision(
    string TipoDocumento,
    string Serie,
    string Moneda,
    DatosClienteComprobante Cliente,
    IReadOnlyList<DatosItemComprobante> Items,
    decimal DescuentoGlobalPorcentaje,
    FormaPago? FormaPago,
    IReadOnlyList<DatosCuota> Cuotas,
    DateOnly? FechaVencimiento,
    string Observaciones,
    string ClaveIdempotencia,
    bool? EnviarAhora,
    DateOnly? FechaEmision = null,
    DatosNota Nota = null,
    string TipoOperacion = null,
    decimal? TipoCambio = null,
    DatosDetraccion Detraccion = null,
    DatosPercepcion Percepcion = null,
    bool RetencionIgv = false,
    bool EsAnticipo = false,
    IReadOnlyList<Guid> Anticipos = null);

/// <summary>
/// Detracción de una factura con tipo de operación 1001.
/// </summary>
/// <param name="Codigo">Catálogo 54: bien o servicio sujeto a detracción.</param>
/// <param name="Porcentaje">Porcentaje de detracción.</param>
/// <param name="Cuenta">Cuenta de detracciones en el Banco de la Nación (si se omite, se usa la de la empresa).</param>
/// <param name="MedioPago">Catálogo 59 (001 depósito en cuenta por defecto).</param>
public sealed record DatosDetraccion(string Codigo, decimal Porcentaje, string Cuenta, string MedioPago);

/// <summary>
/// Percepción de una factura con tipo de operación 2001 (solo al contado).
/// </summary>
/// <param name="Codigo">51 venta interna (2 %), 52 combustible (1 %) o 53 agente de percepción (0,5 %).</param>
public sealed record DatosPercepcion(string Codigo);

/// <summary>
/// Factura de anticipo que todavía se puede descontar en una factura final.
/// </summary>
/// <param name="IdPublico">Identificador público de la factura de anticipo.</param>
/// <param name="SerieNumero">Serie y número.</param>
/// <param name="FechaEmision">Fecha de emisión.</param>
/// <param name="Moneda">Moneda.</param>
/// <param name="Total">Importe total (con impuestos).</param>
/// <param name="ValorVenta">Valor de venta (sin impuestos).</param>
public sealed record AnticipoDisponible(Guid IdPublico, string SerieNumero, DateTime FechaEmision, string Moneda, decimal Total, decimal ValorVenta);

/// <summary>
/// Anticipo descontado en una factura.
/// </summary>
/// <param name="SerieNumero">Serie y número de la factura de anticipo.</param>
/// <param name="FechaPago">Fecha del anticipo.</param>
/// <param name="Total">Importe total del anticipo.</param>
public sealed record AnticipoDetalle(string SerieNumero, DateOnly FechaPago, decimal Total);

/// <summary>
/// Detracción informada en la factura.
/// </summary>
/// <param name="Codigo">Catálogo 54.</param>
/// <param name="Porcentaje">Porcentaje.</param>
/// <param name="Monto">Monto a depositar en soles.</param>
/// <param name="Cuenta">Cuenta en el Banco de la Nación.</param>
/// <param name="MedioPago">Catálogo 59.</param>
public sealed record DetraccionDetalle(string Codigo, decimal Porcentaje, decimal Monto, string Cuenta, string MedioPago);

/// <summary>
/// Percepción informada en la factura (importes en soles).
/// </summary>
/// <param name="Codigo">Régimen (catálogo 53).</param>
/// <param name="Porcentaje">Tasa.</param>
/// <param name="Base">Base imponible.</param>
/// <param name="Monto">Monto percibido.</param>
/// <param name="Total">Total a cobrar con la percepción.</param>
public sealed record PercepcionDetalle(string Codigo, decimal Porcentaje, decimal Base, decimal Monto, decimal Total);

/// <summary>
/// Retención del IGV informada en la factura (en la moneda del comprobante).
/// </summary>
/// <param name="Porcentaje">Tasa (3 %).</param>
/// <param name="Base">Importe de la operación.</param>
/// <param name="Monto">Monto retenido.</param>
public sealed record RetencionDetalle(decimal Porcentaje, decimal Base, decimal Monto);

/// <summary>
/// Filtros de la lista de comprobantes.
/// </summary>
public sealed record FiltroLista(string TipoDocumento, EstadoComprobante? Estado, DateOnly? Desde, DateOnly? Hasta, string Buscar)
{
    /// <summary>Notas o anulación del comprobante.</summary>
    public SituacionComprobanteFiltro? Situacion { get; init; }
}

/// <summary>
/// Un comprobante en la lista.
/// </summary>
/// <param name="IdPublico">Identificador para la API.</param>
/// <param name="TipoDocumento">Catálogo 01.</param>
/// <param name="Serie">Serie.</param>
/// <param name="Numero">Número.</param>
/// <param name="SerieNumero">Para mostrar, con el número a 8 dígitos: "F001-00000025".</param>
/// <param name="FechaEmision">Fecha y hora de emisión (hora de Perú).</param>
/// <param name="ClienteTipoDocumento">Tipo de documento del cliente.</param>
/// <param name="ClienteNumeroDocumento">Número de documento del cliente.</param>
/// <param name="ClienteNombre">Nombre del cliente.</param>
/// <param name="Moneda">Moneda.</param>
/// <param name="Total">Importe total.</param>
/// <param name="Estado">Estado en SUNAT.</param>
/// <param name="SunatMensaje">Último mensaje de SUNAT, en lenguaje claro.</param>
/// <param name="ProximoIntento">Cuándo se reintentará el envío solo (UTC); <c>null</c> si no se reintentará.</param>
public sealed record ComprobanteResumen(
    Guid IdPublico,
    string TipoDocumento,
    string Serie,
    int Numero,
    string SerieNumero,
    DateTime FechaEmision,
    string ClienteTipoDocumento,
    string ClienteNumeroDocumento,
    string ClienteNombre,
    string Moneda,
    decimal Total,
    EstadoComprobante Estado,
    string SunatMensaje,
    DateTime? ProximoIntento)
{
    /// <summary>Anulación solicitada, notas que lo modifican y, en una nota, el comprobante que modifica.</summary>
    public SituacionComprobante Situacion { get; init; }
}

/// <summary>
/// Lo que le pasó a un comprobante después de emitirlo, para mostrarlo en el listado y el detalle.
/// </summary>
/// <param name="Anulacion"><c>EnProceso</c> (pedida y sin respuesta final de SUNAT), <c>Rechazada</c> (SUNAT no la aceptó; se puede volver a pedir) o <c>null</c>.</param>
/// <param name="LoteAnulacion">Identificador del lote de la última anulación (RA-… o RC-…).</param>
/// <param name="MensajeAnulacion">Mensaje de SUNAT de ese lote (por ejemplo, el motivo del rechazo).</param>
/// <param name="NotasCredito">Notas de crédito vigentes que lo modifican.</param>
/// <param name="NotasDebito">Notas de débito vigentes que lo modifican.</param>
/// <param name="DocumentoModificado">En una nota, el comprobante que modifica ("F001-00000001"); si no, <c>null</c>.</param>
public sealed record SituacionComprobante(
    string Anulacion,
    string LoteAnulacion,
    string MensajeAnulacion,
    int NotasCredito,
    int NotasDebito,
    string DocumentoModificado);

/// <summary>
/// Nota asociada a un comprobante, para mostrar su trazabilidad.
/// </summary>
public sealed record NotaResumen(
    Guid IdPublico,
    string TipoDocumento,
    string SerieNumero,
    DateTime FechaEmision,
    string MotivoCodigo,
    string MotivoDescripcion,
    decimal Total,
    EstadoComprobante Estado);

/// <summary>
/// Un ítem del comprobante emitido.
/// </summary>
public sealed record ItemDetalle(
    int Orden,
    string Codigo,
    string Descripcion,
    string UnidadMedida,
    decimal Cantidad,
    decimal ValorUnitario,
    decimal PrecioUnitario,
    string TipoAfectacionIgv,
    decimal Descuento,
    decimal ValorVenta,
    decimal Igv,
    decimal Icbper,
    decimal Total,
    string CodigoProductoSunat)
{
    /// <summary>Precio unitario con IGV antes del descuento (igual a <c>PrecioUnitario</c> si no tiene).</summary>
    public decimal PrecioLista { get; init; }

    /// <summary>Descuento del ítem con IGV: lo que el cliente dejó de pagar por la línea.</summary>
    public decimal DescuentoConIgv { get; init; }
}

/// <summary>
/// Una cuota del comprobante emitido.
/// </summary>
public sealed record CuotaDetalle(int Numero, decimal Monto, DateOnly FechaVencimiento);

/// <summary>
/// Observación de SUNAT sobre un comprobante aceptado.
/// </summary>
public sealed record ObservacionDetalle(string Codigo, string Mensaje);

/// <summary>
/// Detalle completo de un comprobante, con su estado en SUNAT.
/// </summary>
/// <param name="IdPublico">Identificador para la API.</param>
/// <param name="TipoDocumento">Catálogo 01: 01 factura, 03 boleta.</param>
/// <param name="Serie">Serie.</param>
/// <param name="Numero">Número correlativo.</param>
/// <param name="SerieNumero">Para mostrar, con el número a 8 dígitos: "F001-00000025".</param>
/// <param name="FechaEmision">Fecha y hora de emisión (hora de Perú).</param>
/// <param name="FechaVencimiento">Fecha de vencimiento (solo factura, opcional).</param>
/// <param name="Moneda">PEN, USD o EUR.</param>
/// <param name="TipoOperacion">Catálogo 51: 0101 venta interna.</param>
/// <param name="ClienteTipoDocumento">Catálogo 06: 6 RUC, 1 DNI, 0 sin documento…</param>
/// <param name="ClienteNumeroDocumento">Número de documento del cliente ("-" si no se identificó).</param>
/// <param name="ClienteNombre">Nombre o razón social del cliente.</param>
/// <param name="ClienteDireccion">Dirección del cliente.</param>
/// <param name="ClienteCorreo">Correo del cliente.</param>
/// <param name="FormaPago">Contado o crédito.</param>
/// <param name="TotalGravado">Base de las operaciones gravadas.</param>
/// <param name="TotalExonerado">Total de las operaciones exoneradas.</param>
/// <param name="TotalInafecto">Total de las operaciones inafectas.</param>
/// <param name="TotalGratuito">Valor referencial de las operaciones gratuitas (no se cobra).</param>
/// <param name="DescuentoGlobal">Descuento global, sin IGV.</param>
/// <param name="TotalDescuentos">Descuentos de ítem y global.</param>
/// <param name="PorcentajeIgv">Tasa del IGV aplicada.</param>
/// <param name="TotalIgv">IGV total.</param>
/// <param name="TotalIcbper">Impuesto a las bolsas plásticas.</param>
/// <param name="TotalImpuestos">IGV + ICBPER.</param>
/// <param name="Total">Importe total a pagar.</param>
/// <param name="MontoEnLetras">Importe total en letras.</param>
/// <param name="Observaciones">Notas internas.</param>
/// <param name="Estado">Estado en SUNAT.</param>
/// <param name="Hash">Código hash de la firma (va en la representación impresa).</param>
/// <param name="SunatCodigo">Código de la última respuesta de SUNAT ("0" aceptado).</param>
/// <param name="SunatMensaje">Mensaje para el usuario, en lenguaje claro.</param>
/// <param name="ObservacionesSunat">Observaciones del CDR.</param>
/// <param name="IntentosEnvio">Veces que se intentó enviar.</param>
/// <param name="FechaEnvio">Último envío (UTC).</param>
/// <param name="FechaRespuesta">Respuesta de SUNAT (UTC).</param>
/// <param name="ProximoIntento">Cuándo se reintentará solo (UTC); <c>null</c> si no se reintentará.</param>
/// <param name="TieneXml">Si se puede descargar el XML firmado.</param>
/// <param name="TieneCdr">Si se puede descargar la constancia de SUNAT.</param>
/// <param name="Items">Ítems, en orden.</param>
/// <param name="Cuotas">Cuotas (factura al crédito).</param>
public sealed record ComprobanteDetalle(
    Guid IdPublico,
    string TipoDocumento,
    string Serie,
    int Numero,
    string SerieNumero,
    DateTime FechaEmision,
    DateOnly? FechaVencimiento,
    string Moneda,
    string TipoOperacion,
    string ClienteTipoDocumento,
    string ClienteNumeroDocumento,
    string ClienteNombre,
    string ClienteDireccion,
    string ClienteCorreo,
    FormaPago FormaPago,
    decimal TotalGravado,
    decimal TotalExonerado,
    decimal TotalInafecto,
    decimal TotalGratuito,
    decimal DescuentoGlobal,
    decimal TotalDescuentos,
    decimal PorcentajeIgv,
    decimal TotalIgv,
    decimal TotalIcbper,
    decimal TotalImpuestos,
    decimal Total,
    string MontoEnLetras,
    string Observaciones,
    EstadoComprobante Estado,
    string Hash,
    string SunatCodigo,
    string SunatMensaje,
    IReadOnlyList<ObservacionDetalle> ObservacionesSunat,
    int IntentosEnvio,
    DateTime? FechaEnvio,
    DateTime? FechaRespuesta,
    DateTime? ProximoIntento,
    bool TieneXml,
    bool TieneCdr,
    IReadOnlyList<ItemDetalle> Items,
    IReadOnlyList<CuotaDetalle> Cuotas)
{
    /// <summary>
    /// Tipo de cambio (moneda distinta de soles).
    /// </summary>
    public decimal? TipoCambio { get; init; }

    /// <summary>Anulación solicitada, notas que lo modifican y, en una nota, el comprobante que modifica.</summary>
    public SituacionComprobante Situacion { get; init; }

    /// <summary>Acciones permitidas (baja y notas) y, si no, por qué.</summary>
    public AccionesComprobante Acciones { get; init; }

    /// <summary>
    /// Total valor de venta de exportación.
    /// </summary>
    public decimal TotalExportacion { get; init; }

    /// <summary>
    /// La factura es por un anticipo.
    /// </summary>
    public bool EsAnticipo { get; init; }

    /// <summary>
    /// Total precio de venta antes de descontar los anticipos.
    /// </summary>
    public decimal TotalPrecioVenta { get; init; }

    /// <summary>
    /// Total de anticipos descontados.
    /// </summary>
    public decimal TotalAnticipos { get; init; }

    /// <summary>
    /// Anticipos descontados.
    /// </summary>
    public IReadOnlyList<AnticipoDetalle> Anticipos { get; init; } = [];

    /// <summary>
    /// Detracción (tipo de operación 1001).
    /// </summary>
    public DetraccionDetalle Detraccion { get; init; }

    /// <summary>
    /// Percepción (tipo de operación 2001).
    /// </summary>
    public PercepcionDetalle Percepcion { get; init; }

    /// <summary>
    /// Retención del IGV.
    /// </summary>
    public RetencionDetalle Retencion { get; init; }

    /// <summary>
    /// Monto neto pendiente de pago (importe total menos detracción y retención).
    /// </summary>
    public decimal NetoPendiente { get; init; }
}

/// <summary>
/// Archivo para descargar.
/// </summary>
/// <param name="Nombre">Nombre con extensión.</param>
/// <param name="TipoContenido">Tipo MIME.</param>
/// <param name="Contenido">Bytes del archivo.</param>
public sealed record ArchivoDescarga(string Nombre, string TipoContenido, byte[] Contenido);