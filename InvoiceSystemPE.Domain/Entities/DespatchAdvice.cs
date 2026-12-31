using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Guía de Remisión Electrónica (GRE) remitente o transportista de la empresa activa.
/// Conserva una copia legal de las partes y del traslado tal como fueron enviados a SUNAT.
/// </summary>
public class DespatchAdvice : AuditableEntity, ICompanyOwned
{
    /// <summary>Identificador interno.</summary>
    public long Id { get; set; }

    /// <summary>Identificador público expuesto por la API.</summary>
    public Guid PublicId { get; set; } = Guid.NewGuid();

    /// <summary>Empresa emisora de la guía.</summary>
    public int CompanyId { get; set; }

    /// <summary>Tipo de GRE: remitente (09) o transportista (31).</summary>
    public DespatchAdviceType Type { get; set; }

    /// <summary>Serie asignada por el SEE del contribuyente.</summary>
    public string Series { get; set; }

    /// <summary>Número correlativo de la serie.</summary>
    public int Number { get; set; }

    /// <summary>Fecha y hora de emisión en hora de Perú (se informa a SUNAT como fecha y hora de emisión).</summary>
    public DateTime IssueDate { get; set; }

    /// <summary>
    /// Fecha del traslado: inicio del traslado (transporte privado y guía transportista) o entrega de los bienes al
    /// transportista (transporte público).
    /// </summary>
    public DateTime TransferStartDate { get; set; }

    /// <summary>Catálogo 20 de SUNAT: motivo del traslado.</summary>
    public string TransferReason { get; set; }

    /// <summary>Descripción del motivo cuando es "13 - Otros".</summary>
    public string ReasonDescription { get; set; }

    /// <summary>Observaciones que se informan a SUNAT (hasta 250 caracteres).</summary>
    public string Observations { get; set; }

    /// <summary>El traslado se hace en un vehículo de categoría M1 o L (auto o moto): no se informa vehículo ni conductor.</summary>
    public bool LM1Vehicle { get; set; }

    /// <summary>Modalidad de transporte declarada ante SUNAT.</summary>
    public string TransportMode { get; set; }

    /// <summary>Documento del destinatario o del remitente, según el tipo de guía.</summary>
    public string RecipientDocumentType { get; set; }

    /// <summary>Número de documento del destinatario o remitente.</summary>
    public string RecipientDocumentNumber { get; set; }

    /// <summary>Nombre o razón social del destinatario o remitente.</summary>
    public string RecipientName { get; set; }

    /// <summary>Dirección del punto de partida.</summary>
    public string DepartureAddress { get; set; }

    /// <summary>Ubigeo del punto de partida, cuando aplica.</summary>
    public string DepartureUbigeo { get; set; }

    /// <summary>Dirección del punto de llegada.</summary>
    public string ArrivalAddress { get; set; }

    /// <summary>Ubigeo del punto de llegada, cuando aplica.</summary>
    public string ArrivalUbigeo { get; set; }

    /// <summary>RUC del transportista cuando el traslado es público.</summary>
    public string CarrierRuc { get; set; }

    /// <summary>Razón social del transportista cuando el traslado es público.</summary>
    public string CarrierLegalName { get; set; }

    /// <summary>Número de registro MTC del transportista (en la guía transportista, el de la empresa emisora).</summary>
    public string CarrierMtcRecord { get; set; }

    /// <summary>Proveedor de los bienes (motivos 02 Compra y 07 Recojo de bienes transformados).</summary>
    public string ProviderDocumentType { get; set; }

    /// <summary>Número de documento del proveedor.</summary>
    public string ProviderDocumentNumber { get; set; }

    /// <summary>Nombre o razón social del proveedor.</summary>
    public string ProviderName { get; set; }

    /// <summary>Comprador (motivo 03 Venta con entrega a terceros).</summary>
    public string BuyerDocumentType { get; set; }

    /// <summary>Número de documento del comprador.</summary>
    public string BuyerDocumentNumber { get; set; }

    /// <summary>Nombre o razón social del comprador.</summary>
    public string BuyerName { get; set; }

    /// <summary>Remitente de los bienes (solo guía transportista).</summary>
    public string SenderDocumentType { get; set; }

    /// <summary>Número de documento del remitente.</summary>
    public string SenderDocumentNumber { get; set; }

    /// <summary>Nombre o razón social del remitente.</summary>
    public string SenderName { get; set; }

    /// <summary>Quién paga el flete en la guía transportista: Remitente o Tercero.</summary>
    public string FreightPayer { get; set; }

    /// <summary>Documento de quien paga el flete cuando es un tercero.</summary>
    public string PayerDocumentType { get; set; }

    /// <summary>Número de documento de quien paga el flete cuando es un tercero.</summary>
    public string PayerDocumentNumber { get; set; }

    /// <summary>Nombre o razón social de quien paga el flete cuando es un tercero.</summary>
    public string PayerName { get; set; }

    /// <summary>Código de establecimiento SUNAT del punto de partida (motivo 04; 0000 es el domicilio fiscal).</summary>
    public string DepartureEstablishmentCode { get; set; }

    /// <summary>Código de establecimiento SUNAT del punto de llegada (motivo 04).</summary>
    public string ArrivalEstablishmentCode { get; set; }

    /// <summary>Placa del vehículo principal cuando el traslado es privado.</summary>
    public string VehiclePlate { get; set; }

    /// <summary>Tipo de documento del conductor principal (catálogo 06).</summary>
    public string DriverDocumentType { get; set; }

    /// <summary>Documento del conductor principal, cuando corresponde.</summary>
    public string DriverDocumentNumber { get; set; }

    /// <summary>Nombres del conductor principal.</summary>
    public string DriverNames { get; set; }

    /// <summary>Apellidos del conductor principal.</summary>
    public string DriverSurnames { get; set; }

    /// <summary>Número de licencia del conductor principal, cuando corresponde.</summary>
    public string DriverLicense { get; set; }

    /// <summary>Peso bruto total declarado para el traslado.</summary>
    public decimal GrossWeight { get; set; }

    /// <summary>Unidad de medida del peso bruto, normalmente KGM.</summary>
    public string WeightUnit { get; set; }

    /// <summary>Estado de la guía ante SUNAT.</summary>
    public DespatchAdviceStatus Status { get; set; } = DespatchAdviceStatus.Draft;

    /// <summary>Hash de la firma digital para el QR y la representación impresa.</summary>
    public string HashCode { get; set; }

    /// <summary>Ruta del XML firmado.</summary>
    public string XmlPath { get; set; }

    /// <summary>Ruta del CDR devuelto por SUNAT.</summary>
    public string CdrPath { get; set; }

    /// <summary>Ruta de la representación PDF.</summary>
    public string PdfPath { get; set; }

    /// <summary>Código de la última respuesta de SUNAT.</summary>
    public string SunatCode { get; set; }

    /// <summary>Mensaje claro de la última respuesta de SUNAT.</summary>
    public string SunatMessage { get; set; }

    /// <summary>Ticket devuelto por SUNAT para consultar el CDR de la GRE.</summary>
    public string SunatTicket { get; set; }

    /// <summary>Fecha y hora UTC del último intento de envío.</summary>
    public DateTime? SubmissionDate { get; set; }

    /// <summary>Fecha y hora UTC de la última respuesta.</summary>
    public DateTime? ResponseDate { get; set; }

    /// <summary>Cantidad de intentos de envío realizados.</summary>
    public int SubmissionAttempts { get; set; }

    /// <summary>Próximo reintento UTC, si corresponde.</summary>
    public DateTime? NextAttemptAt { get; set; }

    /// <summary>Evita duplicar la emisión cuando un integrador reintenta la misma solicitud.</summary>
    public string IdempotencyKey { get; set; }

    /// <summary>Huella de la solicitud asociada a la clave de idempotencia.</summary>
    public string IdempotencyFingerprint { get; set; }

    /// <summary>Enlace de consulta que SUNAT devuelve en el CDR; va en el QR de la representación impresa.</summary>
    public string QrLink { get; set; }

    /// <summary>Control de concurrencia optimista.</summary>
    public byte[] RowVersion { get; set; } = [];

    /// <summary>Empresa emisora.</summary>
    public Company Company { get; set; }

    /// <summary>Bienes trasladados.</summary>
    public ICollection<DespatchAdviceLine> Items { get; set; } = [];

    /// <summary>Documentos relacionados al traslado (factura, boleta, otra guía, etc.).</summary>
    public ICollection<DespatchAdviceRelatedDocument> Documents { get; set; } = [];
}