using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using System.Globalization;
using System.Xml.Linq;

namespace InvoiceSystemPE.Sunat.Ubl;

/// <summary>
/// Construye el documento UBL 2.1 <c>DespatchAdvice</c> de una GRE 2.0 (remitente 09 o transportista 31) antes de
/// firmarlo, según las hojas "Guía-Remitente2_0" y "Guía-Transportista2_0" de SUNAT. El orden de los elementos sigue
/// el XSD oficial <c>UBL-DespatchAdvice-2.1</c>.
/// </summary>
public static class GuiaRemisionXmlBuilder
{
    /// <summary>Id de la firma digital (cac:Signature apunta a ella).</summary>
    public const string IdFirma = "SignatureGRE";

    private const string Modalidad01 = "01";
    private const string Modalidad02 = "02";
    private const string AgenciaSunat = "PE:SUNAT";
    private const string AtributoAgencia = "listAgencyName";
    private const string AtributoNombreLista = "listName";
    private const string AtributoUriLista = "listURI";
    private const string ElementoIdentificacion = "PartyIdentification";
    private const string NombreDocumentoIdentidad = "Documento de Identidad";
    private const string UriCatalogo06 = "urn:pe:gob:sunat:cpe:see:gem:catalogos:catalogo06";

    private static readonly XNamespace Raiz = "urn:oasis:names:specification:ubl:schema:xsd:DespatchAdvice-2";
    private static readonly XNamespace Cac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";
    private static readonly XNamespace Cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";
    private static readonly XNamespace Ext = "urn:oasis:names:specification:ubl:schema:xsd:CommonExtensionComponents-2";
    private static readonly XNamespace Ds = "http://www.w3.org/2000/09/xmldsig#";

    /// <summary>Nombre del archivo XML: RUC-TT-SERIE-NUMERO.</summary>
    /// <param name="guia">Guía.</param>
    /// <param name="empresa">Empresa emisora.</param>
    /// <returns>Nombre sin extensión.</returns>
    public static string NombreArchivo(GuiaRemision guia, Empresa empresa)
    {
        return $"{empresa.Ruc}-{(byte)guia.Tipo:00}-{guia.Serie}-{guia.Numero.ToString(CultureInfo.InvariantCulture)}";
    }

    /// <summary>Genera el XML sin firmar.</summary>
    /// <param name="guia">Guía con sus bienes y documentos relacionados.</param>
    /// <param name="empresa">Empresa emisora.</param>
    /// <returns>Documento XML.</returns>
    public static XDocument Generar(GuiaRemision guia, Empresa empresa)
    {
        ArgumentNullException.ThrowIfNull(guia);
        ArgumentNullException.ThrowIfNull(empresa);
        if (guia.Items.Count == 0)
        {
            throw new ArgumentException(AppResponseMessages.TechnicalErrors.Message119, nameof(guia));
        }

        var esRemitente = guia.Tipo == TipoGuiaRemision.Remitente;
        var emision = guia.FechaEmision == default ? guia.CreadoEl : guia.FechaEmision;

        var raiz = new XElement(Raiz + "DespatchAdvice",
            new XAttribute(XNamespace.Xmlns + "cac", Cac),
            new XAttribute(XNamespace.Xmlns + "cbc", Cbc),
            new XAttribute(XNamespace.Xmlns + "ds", Ds),
            new XAttribute(XNamespace.Xmlns + "ext", Ext),
            new XElement(Ext + "UBLExtensions", new XElement(Ext + "UBLExtension", new XElement(Ext + "ExtensionContent"))),
            new XElement(Cbc + "UBLVersionID", "2.1"),
            new XElement(Cbc + "CustomizationID", "2.0"),
            new XElement(Cbc + "ID", $"{guia.Serie}-{guia.Numero.ToString(CultureInfo.InvariantCulture)}"),
            new XElement(Cbc + "IssueDate", emision.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
            new XElement(Cbc + "IssueTime", emision.ToString("HH:mm:ss", CultureInfo.InvariantCulture)),
            new XElement(Cbc + "DespatchAdviceTypeCode",
                new XAttribute(AtributoAgencia, AgenciaSunat),
                new XAttribute(AtributoNombreLista, "Tipo de Documento"),
                new XAttribute(AtributoUriLista, "urn:pe:gob:sunat:cpe:see:gem:catalogos:catalogo01"),
                ((byte)guia.Tipo).ToString("00", CultureInfo.InvariantCulture)),
            string.IsNullOrWhiteSpace(guia.Observaciones) ? null : new XElement(Cbc + "Note", new XCData(guia.Observaciones)),
            guia.Documentos.OrderBy(d => d.Orden).Select(DocumentoRelacionado),
            Firma(empresa),
            Parte("DespatchSupplierParty", TipoDocumentoIdentidad.Ruc, empresa.Ruc, empresa.RazonSocial),
            Parte("DeliveryCustomerParty", guia.DestinatarioTipoDocumento, guia.DestinatarioNumeroDocumento, guia.DestinatarioNombre),
            string.IsNullOrWhiteSpace(guia.CompradorNumeroDocumento)
                ? null
                : Parte("BuyerCustomerParty", guia.CompradorTipoDocumento, guia.CompradorNumeroDocumento, guia.CompradorNombre),
            string.IsNullOrWhiteSpace(guia.ProveedorNumeroDocumento)
                ? null
                : Parte("SellerSupplierParty", guia.ProveedorTipoDocumento, guia.ProveedorNumeroDocumento, guia.ProveedorNombre),
            string.IsNullOrWhiteSpace(guia.PagadorNumeroDocumento)
                ? null
                : Parte("OriginatorCustomerParty", guia.PagadorTipoDocumento, guia.PagadorNumeroDocumento, guia.PagadorNombre),
            esRemitente ? EnvioRemitente(guia, empresa) : EnvioTransportista(guia, empresa),
            guia.Items.OrderBy(x => x.Orden).Select(Linea));

        return new XDocument(new XDeclaration("1.0", "UTF-8", null), raiz);
    }

    private static XElement EnvioRemitente(GuiaRemision guia, Empresa empresa)
    {
        var publico = guia.ModalidadTransporte == Modalidad01;
        var conTransportista = publico && !guia.VehiculoM1L && !string.IsNullOrWhiteSpace(guia.TransportistaRuc);
        var conVehiculo = guia.ModalidadTransporte == Modalidad02 && !guia.VehiculoM1L && !string.IsNullOrWhiteSpace(guia.VehiculoPlaca);

        return new XElement(Cac + "Shipment",
            new XElement(Cbc + "ID", "SUNAT_Envio"),
            new XElement(Cbc + "HandlingCode",
                new XAttribute(AtributoAgencia, AgenciaSunat),
                new XAttribute(AtributoNombreLista, "Motivo de traslado"),
                new XAttribute(AtributoUriLista, "urn:pe:gob:sunat:cpe:see:gem:catalogos:catalogo20"),
                guia.MotivoTraslado),
            string.IsNullOrWhiteSpace(guia.DescripcionMotivo) ? null : new XElement(Cbc + "HandlingInstructions", guia.DescripcionMotivo),
            Peso(guia),
            guia.VehiculoM1L ? new XElement(Cbc + "SpecialInstructions", "SUNAT_Envio_IndicadorTrasladoVehiculoM1L") : null,
            new XElement(Cac + "ShipmentStage",
                Modalidad(guia.ModalidadTransporte),
                publico ? null : Periodo(guia.FechaInicioTraslado),
                conTransportista
                    ? Transportista(guia.TransportistaRuc, guia.TransportistaRazonSocial, guia.TransportistaRegistroMtc)
                    : null,
                publico
                    ? new XElement(Cac + "LoadingTransportEvent", new XElement(Cbc + "OccurrenceDate", Fecha(guia.FechaInicioTraslado)))
                    : null,
                conVehiculo ? Conductor(guia) : null),
            Entrega(guia, empresa, null),
            conVehiculo ? Vehiculo(guia.VehiculoPlaca) : null);
    }

    private static XElement EnvioTransportista(GuiaRemision guia, Empresa empresa)
    {
        var pagador = guia.PagadorFlete == "Tercero"
            ? "SUNAT_Envio_IndicadorPagadorFlete_Tercero"
            : "SUNAT_Envio_IndicadorPagadorFlete_Remitente";

        return new XElement(Cac + "Shipment",
            new XElement(Cbc + "ID", "SUNAT_Envio"),
            Peso(guia),
            new XElement(Cbc + "SpecialInstructions", pagador),
            new XElement(Cac + "ShipmentStage",
                Periodo(guia.FechaInicioTraslado),
                string.IsNullOrWhiteSpace(guia.TransportistaRegistroMtc)
                    ? null
                    : Transportista(empresa.Ruc, empresa.RazonSocial, guia.TransportistaRegistroMtc),
                Conductor(guia)),
            Entrega(guia, empresa, Parte("DespatchParty", guia.RemitenteTipoDocumento, guia.RemitenteNumeroDocumento, guia.RemitenteNombre, sinEnvoltura: true)),
            Vehiculo(guia.VehiculoPlaca));
    }

    private static XElement Peso(GuiaRemision guia)
    {
        return new XElement(Cbc + "GrossWeightMeasure", new XAttribute("unitCode", guia.UnidadPeso), guia.PesoBruto.ToString("0.000", CultureInfo.InvariantCulture));
    }

    private static XElement Modalidad(string modalidad)
    {
        return new XElement(Cbc + "TransportModeCode",
            new XAttribute(AtributoNombreLista, "Modalidad de traslado"),
            new XAttribute(AtributoAgencia, AgenciaSunat),
            new XAttribute(AtributoUriLista, "urn:pe:gob:sunat:cpe:see:gem:catalogos:catalogo18"),
            modalidad);
    }

    private static XElement Periodo(DateTime fecha)
    {
        return new XElement(Cac + "TransitPeriod", new XElement(Cbc + "StartDate", Fecha(fecha)));
    }

    private static XElement Transportista(string ruc, string razonSocial, string registroMtc)
    {
        return new XElement(Cac + "CarrierParty",
            new XElement(Cac + ElementoIdentificacion, Documento(TipoDocumentoIdentidad.Ruc, ruc)),
            new XElement(Cac + "PartyLegalEntity",
                new XElement(Cbc + "RegistrationName", new XCData(razonSocial)),
                string.IsNullOrWhiteSpace(registroMtc) ? null : new XElement(Cbc + "CompanyID", registroMtc)));
    }

    private static XElement Conductor(GuiaRemision guia)
    {
        return new XElement(Cac + "DriverPerson",
            Documento(guia.ConductorTipoDocumento, guia.ConductorNumeroDocumento),
            new XElement(Cbc + "FirstName", new XCData(guia.ConductorNombres)),
            new XElement(Cbc + "FamilyName", new XCData(guia.ConductorApellidos)),
            new XElement(Cbc + "JobTitle", "Principal"),
            new XElement(Cac + "IdentityDocumentReference", new XElement(Cbc + "ID", guia.ConductorLicencia)));
    }

    private static XElement Entrega(GuiaRemision guia, Empresa empresa, XElement remitente)
    {
        return new XElement(Cac + "Delivery",
            new XElement(Cac + "DeliveryAddress", Direccion(guia.UbigeoLlegada, guia.CodigoEstablecimientoLlegada, empresa.Ruc, guia.DireccionLlegada)),
            new XElement(Cac + "Despatch",
                new XElement(Cac + "DespatchAddress", Direccion(guia.UbigeoPartida, guia.CodigoEstablecimientoPartida, empresa.Ruc, guia.DireccionPartida)),
                remitente));
    }

    private static IEnumerable<XElement> Direccion(string ubigeo, string establecimiento, string ruc, string direccion)
    {
        yield return new XElement(Cbc + "ID", new XAttribute("schemeAgencyName", "PE:INEI"), new XAttribute("schemeName", "Ubigeos"), ubigeo);
        if (!string.IsNullOrWhiteSpace(establecimiento))
        {
            yield return new XElement(Cbc + "AddressTypeCode",
                new XAttribute(AtributoAgencia, AgenciaSunat),
                new XAttribute(AtributoNombreLista, "Establecimientos anexos"),
                new XAttribute("listID", ruc),
                establecimiento);
        }

        yield return new XElement(Cac + "AddressLine", new XElement(Cbc + "Line", new XCData(direccion)));
    }

    private static XElement Vehiculo(string placa)
    {
        return new XElement(Cac + "TransportHandlingUnit",
            new XElement(Cac + "TransportEquipment", new XElement(Cbc + "ID", placa)));
    }

    private static XElement DocumentoRelacionado(GuiaRemisionDocumento documento)
    {
        return new XElement(Cac + "AdditionalDocumentReference",
            new XElement(Cbc + "ID", documento.Numero),
            new XElement(Cbc + "DocumentTypeCode",
                new XAttribute(AtributoAgencia, AgenciaSunat),
                new XAttribute(AtributoNombreLista, "Documento relacionado al transporte"),
                new XAttribute(AtributoUriLista, "urn:pe:gob:sunat:cpe:see:gem:catalogos:catalogo61"),
                documento.TipoDocumento),
            new XElement(Cbc + "DocumentType", NombreDocumento(documento.TipoDocumento)),
            string.IsNullOrWhiteSpace(documento.RucEmisor)
                ? null
                : new XElement(Cac + "IssuerParty", new XElement(Cac + ElementoIdentificacion, Documento(TipoDocumentoIdentidad.Ruc, documento.RucEmisor))));
    }

    private static string NombreDocumento(string tipo)
    {
        return tipo switch
        {
            "01" => "Factura",
            "03" => "Boleta de Venta",
            "04" => "Liquidación de Compra",
            "09" => "Guía de Remisión Remitente",
            "12" => "Ticket o cinta emitido por máquina registradora",
            "31" => "Guía de Remisión Transportista",
            "48" => "Comprobante de Operaciones - Ley N° 29972",
            "80" => "Constancia de Depósito - Detracción",
            _ => "Documento relacionado"
        };
    }

    private static XElement Linea(GuiaRemisionItem item)
    {
        var orden = item.Orden.ToString(CultureInfo.InvariantCulture);
        return new XElement(Cac + "DespatchLine",
            new XElement(Cbc + "ID", orden),
            new XElement(Cbc + "DeliveredQuantity",
                new XAttribute("unitCode", item.UnidadMedida),
                new XAttribute("unitCodeListID", "UN/ECE rec 20"),
                new XAttribute("unitCodeListAgencyName", "United Nations Economic Commission for Europe"),
                item.Cantidad.ToString("0.##########", CultureInfo.InvariantCulture)),
            new XElement(Cac + "OrderLineReference", new XElement(Cbc + "LineID", orden)),
            new XElement(Cac + "Item",
                new XElement(Cbc + "Description", new XCData(item.Descripcion)),
                string.IsNullOrWhiteSpace(item.Codigo)
                    ? null
                    : new XElement(Cac + "SellersItemIdentification", new XElement(Cbc + "ID", item.Codigo))));
    }

    private static XElement Firma(Empresa empresa)
    {
        return new XElement(Cac + "Signature",
            new XElement(Cbc + "ID", empresa.Ruc),
            new XElement(Cac + "SignatoryParty",
                new XElement(Cac + ElementoIdentificacion, new XElement(Cbc + "ID", empresa.Ruc)),
                new XElement(Cac + "PartyName", new XElement(Cbc + "Name", new XCData(empresa.RazonSocial)))),
            new XElement(Cac + "DigitalSignatureAttachment",
                new XElement(Cac + "ExternalReference", new XElement(Cbc + "URI", $"#{IdFirma}"))));
    }

    private static XElement Parte(string nombre, string tipoDocumento, string numeroDocumento, string nombreLegal, bool sinEnvoltura = false)
    {
        var contenido = new object[]
        {
            new XElement(Cac + ElementoIdentificacion, Documento(tipoDocumento, numeroDocumento)),
            new XElement(Cac + "PartyLegalEntity", new XElement(Cbc + "RegistrationName", new XCData(nombreLegal)))
        };

        return sinEnvoltura
            ? new XElement(Cac + nombre, contenido)
            : new XElement(Cac + nombre, new XElement(Cac + "Party", contenido));
    }

    private static XElement Documento(string tipo, string numero)
    {
        return new XElement(Cbc + "ID",
            new XAttribute("schemeID", tipo),
            new XAttribute("schemeName", NombreDocumentoIdentidad),
            new XAttribute("schemeAgencyName", AgenciaSunat),
            new XAttribute("schemeURI", UriCatalogo06),
            numero);
    }

    private static string Fecha(DateTime fecha)
    {
        return fecha.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }
}