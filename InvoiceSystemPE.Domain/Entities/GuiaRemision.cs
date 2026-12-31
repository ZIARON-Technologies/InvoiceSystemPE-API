using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Guía de Remisión Electrónica (GRE) remitente o transportista de la empresa activa.
/// Conserva una copia legal de las partes y del traslado tal como fueron enviados a SUNAT.
/// </summary>
public class GuiaRemision : EntidadAuditable, IPerteneceAEmpresa
{
    /// <summary>Identificador interno.</summary>
    public long Id { get; set; }

    /// <summary>Identificador público expuesto por la API.</summary>
    public Guid IdPublico { get; set; } = Guid.NewGuid();

    /// <summary>Empresa emisora de la guía.</summary>
    public int EmpresaId { get; set; }

    /// <summary>Tipo de GRE: remitente (09) o transportista (31).</summary>
    public TipoGuiaRemision Tipo { get; set; }

    /// <summary>Serie asignada por el SEE del contribuyente.</summary>
    public string Serie { get; set; }

    /// <summary>Número correlativo de la serie.</summary>
    public int Numero { get; set; }

    /// <summary>Fecha y hora de emisión en hora de Perú (se informa a SUNAT como fecha y hora de emisión).</summary>
    public DateTime FechaEmision { get; set; }

    /// <summary>
    /// Fecha del traslado: inicio del traslado (transporte privado y guía transportista) o entrega de los bienes al
    /// transportista (transporte público).
    /// </summary>
    public DateTime FechaInicioTraslado { get; set; }

    /// <summary>Catálogo 20 de SUNAT: motivo del traslado.</summary>
    public string MotivoTraslado { get; set; }

    /// <summary>Descripción del motivo cuando es "13 - Otros".</summary>
    public string DescripcionMotivo { get; set; }

    /// <summary>Observaciones que se informan a SUNAT (hasta 250 caracteres).</summary>
    public string Observaciones { get; set; }

    /// <summary>El traslado se hace en un vehículo de categoría M1 o L (auto o moto): no se informa vehículo ni conductor.</summary>
    public bool VehiculoM1L { get; set; }

    /// <summary>Modalidad de transporte declarada ante SUNAT.</summary>
    public string ModalidadTransporte { get; set; }

    /// <summary>Documento del destinatario o del remitente, según el tipo de guía.</summary>
    public string DestinatarioTipoDocumento { get; set; }

    /// <summary>Número de documento del destinatario o remitente.</summary>
    public string DestinatarioNumeroDocumento { get; set; }

    /// <summary>Nombre o razón social del destinatario o remitente.</summary>
    public string DestinatarioNombre { get; set; }

    /// <summary>Dirección del punto de partida.</summary>
    public string DireccionPartida { get; set; }

    /// <summary>Ubigeo del punto de partida, cuando aplica.</summary>
    public string UbigeoPartida { get; set; }

    /// <summary>Dirección del punto de llegada.</summary>
    public string DireccionLlegada { get; set; }

    /// <summary>Ubigeo del punto de llegada, cuando aplica.</summary>
    public string UbigeoLlegada { get; set; }

    /// <summary>RUC del transportista cuando el traslado es público.</summary>
    public string TransportistaRuc { get; set; }

    /// <summary>Razón social del transportista cuando el traslado es público.</summary>
    public string TransportistaRazonSocial { get; set; }

    /// <summary>Número de registro MTC del transportista (en la guía transportista, el de la empresa emisora).</summary>
    public string TransportistaRegistroMtc { get; set; }

    /// <summary>Proveedor de los bienes (motivos 02 Compra y 07 Recojo de bienes transformados).</summary>
    public string ProveedorTipoDocumento { get; set; }

    /// <summary>Número de documento del proveedor.</summary>
    public string ProveedorNumeroDocumento { get; set; }

    /// <summary>Nombre o razón social del proveedor.</summary>
    public string ProveedorNombre { get; set; }

    /// <summary>Comprador (motivo 03 Venta con entrega a terceros).</summary>
    public string CompradorTipoDocumento { get; set; }

    /// <summary>Número de documento del comprador.</summary>
    public string CompradorNumeroDocumento { get; set; }

    /// <summary>Nombre o razón social del comprador.</summary>
    public string CompradorNombre { get; set; }

    /// <summary>Remitente de los bienes (solo guía transportista).</summary>
    public string RemitenteTipoDocumento { get; set; }

    /// <summary>Número de documento del remitente.</summary>
    public string RemitenteNumeroDocumento { get; set; }

    /// <summary>Nombre o razón social del remitente.</summary>
    public string RemitenteNombre { get; set; }

    /// <summary>Quién paga el flete en la guía transportista: Remitente o Tercero.</summary>
    public string PagadorFlete { get; set; }

    /// <summary>Documento de quien paga el flete cuando es un tercero.</summary>
    public string PagadorTipoDocumento { get; set; }

    /// <summary>Número de documento de quien paga el flete cuando es un tercero.</summary>
    public string PagadorNumeroDocumento { get; set; }

    /// <summary>Nombre o razón social de quien paga el flete cuando es un tercero.</summary>
    public string PagadorNombre { get; set; }

    /// <summary>Código de establecimiento SUNAT del punto de partida (motivo 04; 0000 es el domicilio fiscal).</summary>
    public string CodigoEstablecimientoPartida { get; set; }

    /// <summary>Código de establecimiento SUNAT del punto de llegada (motivo 04).</summary>
    public string CodigoEstablecimientoLlegada { get; set; }

    /// <summary>Placa del vehículo principal cuando el traslado es privado.</summary>
    public string VehiculoPlaca { get; set; }

    /// <summary>Tipo de documento del conductor principal (catálogo 06).</summary>
    public string ConductorTipoDocumento { get; set; }

    /// <summary>Documento del conductor principal, cuando corresponde.</summary>
    public string ConductorNumeroDocumento { get; set; }

    /// <summary>Nombres del conductor principal.</summary>
    public string ConductorNombres { get; set; }

    /// <summary>Apellidos del conductor principal.</summary>
    public string ConductorApellidos { get; set; }

    /// <summary>Número de licencia del conductor principal, cuando corresponde.</summary>
    public string ConductorLicencia { get; set; }

    /// <summary>Peso bruto total declarado para el traslado.</summary>
    public decimal PesoBruto { get; set; }

    /// <summary>Unidad de medida del peso bruto, normalmente KGM.</summary>
    public string UnidadPeso { get; set; }

    /// <summary>Estado de la guía ante SUNAT.</summary>
    public EstadoGuiaRemision Estado { get; set; } = EstadoGuiaRemision.Borrador;

    /// <summary>Hash de la firma digital para el QR y la representación impresa.</summary>
    public string CodigoHash { get; set; }

    /// <summary>Ruta del XML firmado.</summary>
    public string RutaXml { get; set; }

    /// <summary>Ruta del CDR devuelto por SUNAT.</summary>
    public string RutaCdr { get; set; }

    /// <summary>Ruta de la representación PDF.</summary>
    public string RutaPdf { get; set; }

    /// <summary>Código de la última respuesta de SUNAT.</summary>
    public string SunatCodigo { get; set; }

    /// <summary>Mensaje claro de la última respuesta de SUNAT.</summary>
    public string SunatMensaje { get; set; }

    /// <summary>Ticket devuelto por SUNAT para consultar el CDR de la GRE.</summary>
    public string TicketSunat { get; set; }

    /// <summary>Fecha y hora UTC del último intento de envío.</summary>
    public DateTime? FechaEnvio { get; set; }

    /// <summary>Fecha y hora UTC de la última respuesta.</summary>
    public DateTime? FechaRespuesta { get; set; }

    /// <summary>Cantidad de intentos de envío realizados.</summary>
    public int IntentosEnvio { get; set; }

    /// <summary>Próximo reintento UTC, si corresponde.</summary>
    public DateTime? ProximoIntento { get; set; }

    /// <summary>Evita duplicar la emisión cuando un integrador reintenta la misma solicitud.</summary>
    public string ClaveIdempotencia { get; set; }

    /// <summary>Huella de la solicitud asociada a la clave de idempotencia.</summary>
    public string HuellaIdempotencia { get; set; }

    /// <summary>Enlace de consulta que SUNAT devuelve en el CDR; va en el QR de la representación impresa.</summary>
    public string EnlaceQr { get; set; }

    /// <summary>Control de concurrencia optimista.</summary>
    public byte[] RowVersion { get; set; } = [];

    /// <summary>Empresa emisora.</summary>
    public Empresa Empresa { get; set; }

    /// <summary>Bienes trasladados.</summary>
    public ICollection<GuiaRemisionItem> Items { get; set; } = [];

    /// <summary>Documentos relacionados al traslado (factura, boleta, otra guía, etc.).</summary>
    public ICollection<GuiaRemisionDocumento> Documentos { get; set; } = [];
}