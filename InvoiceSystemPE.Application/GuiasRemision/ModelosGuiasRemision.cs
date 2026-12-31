using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Application.GuiasRemision;

/// <summary>Bien trasladado informado al crear una GRE.</summary>
/// <param name="Codigo">Código interno del bien (opcional).</param>
/// <param name="Descripcion">Descripción del bien.</param>
/// <param name="UnidadMedida">Unidad de medida (catálogo 03; NIU por defecto).</param>
/// <param name="Cantidad">Cantidad trasladada.</param>
public sealed record DatosItemGuiaRemision(string Codigo, string Descripcion, string UnidadMedida, decimal Cantidad);

/// <summary>Persona o empresa que participa en el traslado (destinatario, proveedor, comprador, remitente o pagador).</summary>
/// <param name="TipoDocumento">Catálogo 06: 6 RUC, 1 DNI, 4 carné de extranjería, 7 pasaporte.</param>
/// <param name="NumeroDocumento">Número de documento.</param>
/// <param name="Nombre">Nombre o razón social.</param>
public sealed record ParteGuiaRemision(string TipoDocumento, string NumeroDocumento, string Nombre);

/// <summary>Punto de partida o de llegada.</summary>
/// <param name="Ubigeo">Ubigeo INEI de 6 dígitos.</param>
/// <param name="Direccion">Dirección completa y detallada.</param>
/// <param name="CodigoEstablecimiento">Código de establecimiento SUNAT (4 dígitos; 0000 es el domicilio fiscal). Solo para el motivo 04.</param>
public sealed record PuntoGuiaRemision(string Ubigeo, string Direccion, string CodigoEstablecimiento = null);

/// <summary>Transportista cuando el transporte es público.</summary>
/// <param name="Ruc">RUC del transportista.</param>
/// <param name="RazonSocial">Razón social del transportista.</param>
/// <param name="RegistroMtc">Número de registro MTC (opcional; SUNAT lo observa si falta).</param>
public sealed record TransportistaGuiaRemision(string Ruc, string RazonSocial, string RegistroMtc);

/// <summary>Conductor principal (transporte privado o guía transportista).</summary>
/// <param name="TipoDocumento">Catálogo 06 (1 DNI, 4 carné de extranjería, 7 pasaporte).</param>
/// <param name="NumeroDocumento">Número de documento.</param>
/// <param name="Nombres">Nombres del conductor.</param>
/// <param name="Apellidos">Apellidos del conductor.</param>
/// <param name="Licencia">Número de licencia de conducir.</param>
public sealed record ConductorGuiaRemision(string TipoDocumento, string NumeroDocumento, string Nombres, string Apellidos, string Licencia);

/// <summary>Documento relacionado al traslado (catálogo 61).</summary>
/// <param name="TipoDocumento">01 factura, 03 boleta, 04 liquidación de compra, 09 guía remitente, 12 ticket, 48 comprobante de operaciones, 80 constancia de detracción, etc.</param>
/// <param name="Numero">Serie y número, por ejemplo F001-123.</param>
/// <param name="RucEmisor">RUC de quien emitió el documento (obligatorio para comprobantes y guías).</param>
public sealed record DocumentoRelacionadoGuia(string TipoDocumento, string Numero, string RucEmisor);

/// <summary>Datos de una Guía de Remisión Electrónica remitente (09) o transportista (31).</summary>
public sealed record DatosGuiaRemision
{
    /// <summary>Remitente (09) o Transportista (31).</summary>
    public TipoGuiaRemision Tipo { get; init; }

    /// <summary>Serie T### (remitente) o V### (transportista).</summary>
    public string Serie { get; init; }

    /// <summary>
    /// Fecha del traslado: inicio del traslado (privado y guía transportista) o entrega de los bienes al transportista
    /// (público). No puede ser anterior a hoy.
    /// </summary>
    public DateTime FechaInicioTraslado { get; init; }

    /// <summary>Catálogo 20 (solo guía remitente).</summary>
    public string MotivoTraslado { get; init; }

    /// <summary>Descripción del motivo cuando es 13 (Otros).</summary>
    public string DescripcionMotivo { get; init; }

    /// <summary>Catálogo 18: 01 público, 02 privado (solo guía remitente).</summary>
    public string ModalidadTransporte { get; init; }

    /// <summary>Traslado en vehículo de categoría M1 o L (auto o moto): no se informa vehículo ni conductor.</summary>
    public bool VehiculoM1L { get; init; }

    /// <summary>Observaciones (hasta 250 caracteres, sin saltos de línea).</summary>
    public string Observaciones { get; init; }

    /// <summary>Destinatario. En los motivos 02, 04, 07 y 18 es la propia empresa y se completa solo.</summary>
    public ParteGuiaRemision Destinatario { get; init; }

    /// <summary>Proveedor (obligatorio en los motivos 02 Compra y 07 Recojo de bienes transformados).</summary>
    public ParteGuiaRemision Proveedor { get; init; }

    /// <summary>Comprador (obligatorio en el motivo 03 Venta con entrega a terceros).</summary>
    public ParteGuiaRemision Comprador { get; init; }

    /// <summary>Remitente de los bienes (obligatorio en la guía transportista).</summary>
    public ParteGuiaRemision Remitente { get; init; }

    /// <summary>Guía transportista: quién paga el flete (Remitente o Tercero).</summary>
    public string PagadorFlete { get; init; }

    /// <summary>Guía transportista: datos de quien paga el flete cuando es un tercero.</summary>
    public ParteGuiaRemision Pagador { get; init; }

    /// <summary>Punto de partida.</summary>
    public PuntoGuiaRemision Partida { get; init; }

    /// <summary>Punto de llegada.</summary>
    public PuntoGuiaRemision Llegada { get; init; }

    /// <summary>Transportista (guía remitente con transporte público).</summary>
    public TransportistaGuiaRemision Transportista { get; init; }

    /// <summary>Guía transportista: número de registro MTC de la empresa emisora.</summary>
    public string RegistroMtc { get; init; }

    /// <summary>Placa del vehículo principal (transporte privado y guía transportista).</summary>
    public string VehiculoPlaca { get; init; }

    /// <summary>Conductor principal (transporte privado y guía transportista).</summary>
    public ConductorGuiaRemision Conductor { get; init; }

    /// <summary>Documentos relacionados (hasta 10).</summary>
    public IReadOnlyList<DocumentoRelacionadoGuia> Documentos { get; init; } = [];

    /// <summary>Bienes trasladados.</summary>
    public IReadOnlyList<DatosItemGuiaRemision> Items { get; init; } = [];

    /// <summary>Peso bruto total de la carga.</summary>
    public decimal PesoBruto { get; init; }

    /// <summary>KGM o TNE.</summary>
    public string UnidadPeso { get; init; } = "KGM";

    /// <summary>Evita registrar dos veces la misma guía si se repite el pedido.</summary>
    public string ClaveIdempotencia { get; init; }
}

/// <summary>Vista resumida de una GRE.</summary>
/// <param name="IdPublico">Identificador público.</param>
/// <param name="Tipo">Remitente o Transportista.</param>
/// <param name="Serie">Serie.</param>
/// <param name="Numero">Número.</param>
/// <param name="FechaInicioTraslado">Fecha del traslado.</param>
/// <param name="DestinatarioNombre">Destinatario.</param>
/// <param name="Estado">Estado en SUNAT.</param>
/// <param name="SunatMensaje">Último mensaje de SUNAT.</param>
public sealed record GuiaRemisionResumen(Guid IdPublico, TipoGuiaRemision Tipo, string Serie, int Numero, DateTime FechaInicioTraslado, string DestinatarioNombre, EstadoGuiaRemision Estado, string SunatMensaje);

/// <summary>Detalle de una GRE emitida.</summary>
public sealed record GuiaRemisionDetalle
{
    /// <summary>Identificador público.</summary>
    public Guid IdPublico { get; init; }

    /// <summary>Remitente o Transportista.</summary>
    public TipoGuiaRemision Tipo { get; init; }

    /// <summary>Serie.</summary>
    public string Serie { get; init; }

    /// <summary>Número.</summary>
    public int Numero { get; init; }

    /// <summary>Fecha y hora de emisión (hora de Perú).</summary>
    public DateTime FechaEmision { get; init; }

    /// <summary>Fecha del traslado.</summary>
    public DateTime FechaInicioTraslado { get; init; }

    /// <summary>Catálogo 20.</summary>
    public string MotivoTraslado { get; init; }

    /// <summary>Descripción del motivo 13.</summary>
    public string DescripcionMotivo { get; init; }

    /// <summary>Catálogo 18.</summary>
    public string ModalidadTransporte { get; init; }

    /// <summary>Vehículo de categoría M1 o L.</summary>
    public bool VehiculoM1L { get; init; }

    /// <summary>Observaciones.</summary>
    public string Observaciones { get; init; }

    /// <summary>Destinatario.</summary>
    public ParteGuiaRemision Destinatario { get; init; }

    /// <summary>Proveedor (motivos 02 y 07).</summary>
    public ParteGuiaRemision Proveedor { get; init; }

    /// <summary>Comprador (motivo 03).</summary>
    public ParteGuiaRemision Comprador { get; init; }

    /// <summary>Remitente (guía transportista).</summary>
    public ParteGuiaRemision Remitente { get; init; }

    /// <summary>Quién paga el flete (guía transportista).</summary>
    public string PagadorFlete { get; init; }

    /// <summary>Tercero que paga el flete.</summary>
    public ParteGuiaRemision Pagador { get; init; }

    /// <summary>Punto de partida.</summary>
    public PuntoGuiaRemision Partida { get; init; }

    /// <summary>Punto de llegada.</summary>
    public PuntoGuiaRemision Llegada { get; init; }

    /// <summary>Transportista (público) o datos MTC del emisor (guía transportista).</summary>
    public TransportistaGuiaRemision Transportista { get; init; }

    /// <summary>Placa del vehículo principal.</summary>
    public string VehiculoPlaca { get; init; }

    /// <summary>Conductor principal.</summary>
    public ConductorGuiaRemision Conductor { get; init; }

    /// <summary>Documentos relacionados.</summary>
    public IReadOnlyList<DocumentoRelacionadoGuia> Documentos { get; init; } = [];

    /// <summary>Bienes trasladados.</summary>
    public IReadOnlyList<DatosItemGuiaRemision> Items { get; init; } = [];

    /// <summary>Peso bruto total de la carga.</summary>
    public decimal PesoBruto { get; init; }

    /// <summary>Unidad del peso bruto (KGM o TNE).</summary>
    public string UnidadPeso { get; init; }

    /// <summary>Estado en SUNAT.</summary>
    public EstadoGuiaRemision Estado { get; init; }

    /// <summary>Código de respuesta de SUNAT.</summary>
    public string SunatCodigo { get; init; }

    /// <summary>Mensaje de SUNAT.</summary>
    public string SunatMensaje { get; init; }

    /// <summary>Cuándo se envió a SUNAT (UTC), o null si sigue en borrador.</summary>
    public DateTime? FechaEnvio { get; init; }

    /// <summary>Ya tiene XML firmado para descargar.</summary>
    public bool TieneXml { get; init; }

    /// <summary>SUNAT ya entregó el CDR.</summary>
    public bool TieneCdr { get; init; }

    /// <summary>Enlace de consulta de SUNAT (va en el QR de la representación impresa).</summary>
    public string EnlaceQr { get; init; }
}