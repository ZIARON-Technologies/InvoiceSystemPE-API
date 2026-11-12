namespace InvoiceSystemPE.Common.Catalogs;

// Constantes de los códigos SUNAT de los que depende la lógica (el cálculo necesita saber qué significa
// cada código). La lista completa, las descripciones y las vigencias están en las tablas maestras
// (ICatalogosSunat); las pruebas verifican que cada constante exista en el catálogo oficial.

/// <summary>Catálogo 01: tipo de documento.</summary>
public static class TipoDocumento
{
    public const string Catalogo = "01";
    public const string Factura = "01";
    public const string Boleta = "03";
    public const string NotaCredito = "07";
    public const string NotaDebito = "08";

    /// <summary>Tipos que emite el MVP.</summary>
    public static readonly IReadOnlyList<string> Emitibles = [Factura, Boleta, NotaCredito, NotaDebito];

    public static bool EsNota(string codigo) => codigo is NotaCredito or NotaDebito;
}

/// <summary>Catálogo 02: moneda (ISO 4217). SUNAT remite a la norma ISO; aquí van las de uso habitual.</summary>
public static class Moneda
{
    public const string Catalogo = "02";
    public const string Soles = "PEN";
    public const string Dolares = "USD";
    public const string Euros = "EUR";

    public static readonly IReadOnlyDictionary<string, string> Soportadas = new Dictionary<string, string>
    {
        [Soles] = "Soles",
        [Dolares] = "Dólares americanos",
        [Euros] = "Euros",
    };
}

/// <summary>
/// Catálogo 03: unidad de medida (UN/ECE Recomendación 20). SUNAT remite a la norma internacional;
/// aquí van las de uso habitual en comercio.
/// </summary>
public static class UnidadMedida
{
    public const string Catalogo = "03";
    public const string Unidad = "NIU";
    public const string Servicio = "ZZ";
    public const string Kilogramo = "KGM";
    public const string Gramo = "GRM";
    public const string Litro = "LTR";
    public const string Mililitro = "MLT";
    public const string Metro = "MTR";
    public const string MetroCuadrado = "MTK";
    public const string MetroCubico = "MTQ";
    public const string Galon = "GLL";
    public const string Caja = "BX";
    public const string Paquete = "PK";
    public const string Docena = "DZN";
    public const string Bolsa = "BG";
    public const string Botella = "BO";
    public const string Tonelada = "TNE";
    public const string Hora = "HUR";

    public static readonly IReadOnlyDictionary<string, string> Habituales = new Dictionary<string, string>
    {
        [Unidad] = "Unidad",
        [Servicio] = "Servicio",
        [Kilogramo] = "Kilogramo",
        [Gramo] = "Gramo",
        [Litro] = "Litro",
        [Mililitro] = "Mililitro",
        [Metro] = "Metro",
        [MetroCuadrado] = "Metro cuadrado",
        [MetroCubico] = "Metro cúbico",
        [Galon] = "Galón",
        [Caja] = "Caja",
        [Paquete] = "Paquete",
        [Docena] = "Docena",
        [Bolsa] = "Bolsa",
        [Botella] = "Botella",
        [Tonelada] = "Tonelada",
        [Hora] = "Hora",
    };
}

/// <summary>Catálogo 05: tributos.</summary>
public static class Tributo
{
    public const string Catalogo = "05";
    public const string Igv = "1000";
    public const string Ivap = "1016";
    public const string Isc = "2000";
    public const string ImpuestoRenta = "3000";
    public const string Icbper = "7152";
    public const string Exportacion = "9995";
    public const string Gratuito = "9996";
    public const string Exonerado = "9997";
    public const string Inafecto = "9998";
    public const string Otros = "9999";

    /// <summary>Nombre del tributo que exige SUNAT en el XML (columna "Nombre" del catálogo 05).</summary>
    public static string Nombre(string codigo) => codigo switch
    {
        Igv => "IGV",
        Ivap => "IVAP",
        Isc => "ISC",
        ImpuestoRenta => "IR",
        Icbper => "ICBPER",
        Exportacion => "EXP",
        Gratuito => "GRA",
        Exonerado => "EXO",
        Inafecto => "INA",
        Otros => "OTROS",
        _ => throw new ArgumentException($"Tributo no reconocido: '{codigo}'.", nameof(codigo))
    };

    /// <summary>Código internacional del tributo (columna "Código internacional" del catálogo 05).</summary>
    public static string CodigoInternacional(string codigo) => codigo switch
    {
        Igv or Ivap or Exonerado => "VAT",
        Isc => "EXC",
        ImpuestoRenta => "TOX",
        Exportacion or Gratuito or Inafecto => "FRE",
        Icbper or Otros => "OTH",
        _ => throw new ArgumentException($"Tributo no reconocido: '{codigo}'.", nameof(codigo))
    };
}

/// <summary>Catálogo 06: tipo de documento de identidad.</summary>
public static class TipoDocumentoIdentidad
{
    public const string Catalogo = "06";
    public const string SinDocumento = "0";
    public const string Dni = "1";
    public const string CarnetExtranjeria = "4";
    public const string Ruc = "6";
    public const string Pasaporte = "7";
}

/// <summary>Catálogo 07: tipo de afectación del IGV.</summary>
public static class TipoAfectacionIgv
{
    public const string Catalogo = "07";
    public const string Gravado = "10";
    public const string GravadoIvap = "17";
    public const string Exonerado = "20";
    public const string ExoneradoGratuito = "21";
    public const string Inafecto = "30";
    public const string InafectoGratuito = "37";
    public const string Exportacion = "40";

    public static bool EsGravado(string codigo) => codigo.Length == 2 && codigo[0] == '1';
    public static bool EsExonerado(string codigo) => codigo.Length == 2 && codigo[0] == '2';
    public static bool EsInafecto(string codigo) => codigo.Length == 2 && codigo[0] == '3';
    public static bool EsExportacion(string codigo) => codigo == Exportacion;

    /// <summary>Operación onerosa (se cobra): 10, 17, 20, 30 y 40. El resto son gratuitas.</summary>
    public static bool EsOnerosa(string codigo) => codigo is Gravado or GravadoIvap or Exonerado or Inafecto or Exportacion;

    /// <summary>Retiros, bonificaciones y transferencias gratuitas: 11–16, 21 y 31–37.</summary>
    public static bool EsGratuita(string codigo) => codigo is
        "11" or "12" or "13" or "14" or "15" or "16" or "21" or "31" or "32" or "33" or "34" or "35" or "36" or "37";

    /// <summary>Tributo que corresponde a la afectación en una operación onerosa.</summary>
    public static string TributoOneroso(string codigo) => codigo switch
    {
        Gravado => Tributo.Igv,
        GravadoIvap => Tributo.Ivap,
        Exonerado => Tributo.Exonerado,
        Inafecto => Tributo.Inafecto,
        Exportacion => Tributo.Exportacion,
        _ => Tributo.Gratuito,
    };
}

/// <summary>Catálogo 09: tipo (motivo) de nota de crédito.</summary>
public static class MotivoNotaCredito
{
    public const string Catalogo = "09";
    public const string AnulacionOperacion = "01";
    public const string AnulacionErrorRuc = "02";
    public const string CorreccionDescripcion = "03";
    public const string DescuentoGlobal = "04";
    public const string DescuentoPorItem = "05";
    public const string DevolucionTotal = "06";
    public const string DevolucionPorItem = "07";
    public const string Bonificacion = "08";
    public const string DisminucionValor = "09";
    public const string OtrosConceptos = "10";
    public const string AjusteMontosFechasPago = "13";
}

/// <summary>Catálogo 10: tipo (motivo) de nota de débito.</summary>
public static class MotivoNotaDebito
{
    public const string Catalogo = "10";
    public const string InteresesMora = "01";
    public const string AumentoValor = "02";
    public const string PenalidadesOtrosConceptos = "03";
    /// <summary>Vigente desde el 01/01/2027; solo para operaciones inafectas.</summary>
    public const string Penalidades = "13";
}

/// <summary>Catálogo 16: tipo de precio de venta unitario.</summary>
public static class TipoPrecio
{
    public const string Catalogo = "16";
    public const string PrecioConIgv = "01";
    public const string ValorReferencialGratuito = "02";
}

/// <summary>Catálogo 19: estado del ítem en el resumen diario.</summary>
public static class EstadoItemResumen
{
    public const string Catalogo = "19";
    public const string Adicionar = "1";
    public const string Modificar = "2";
    public const string Anulado = "3";
}

/// <summary>Catálogo 51: tipo de operación.</summary>
public static class TipoOperacion
{
    public const string Catalogo = "51";
    public const string VentaInterna = "0101";
    public const string ExportacionBienes = "0200";
    public const string SujetaDetraccion = "1001";
    public const string SujetaPercepcion = "2001";
}

/// <summary>Catálogo 52: leyendas.</summary>
public static class Leyenda
{
    public const string Catalogo = "52";
    public const string MontoEnLetras = "1000";
    public const string TransferenciaGratuita = "1002";
    public const string OperacionSujetaDetraccion = "2006";
}

/// <summary>Catálogo 53: cargos, descuentos y otras deducciones.</summary>
public static class CargoDescuento
{
    public const string Catalogo = "53";
    public const string DescuentoItemAfectaBase = "00";
    public const string DescuentoItemNoAfectaBase = "01";
    public const string DescuentoGlobalAfectaBase = "02";
    public const string DescuentoGlobalNoAfectaBase = "03";
    public const string RecargoConsumoPropinas = "46";
}