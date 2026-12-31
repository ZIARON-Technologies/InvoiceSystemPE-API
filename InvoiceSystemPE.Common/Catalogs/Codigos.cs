namespace InvoiceSystemPE.Common.Catalogs;

// Constantes de los códigos SUNAT de los que depende la lógica (el cálculo necesita saber qué significa
// cada código). La lista completa, las descripciones y las vigencias están en las tablas maestras
// (ICatalogosSunat); las pruebas verifican que cada constante exista en el catálogo oficial.

/// <summary>
/// Catálogo 01: tipo de documento.
/// </summary>
public static class TipoDocumento
{

    /// <summary>
    /// Define el valor constante Catalogo.
    /// </summary>
    public const string Catalogo = "01";

    /// <summary>
    /// Define el valor constante Factura.
    /// </summary>
    public const string Factura = "01";

    /// <summary>
    /// Define el valor constante Boleta.
    /// </summary>
    public const string Boleta = "03";

    /// <summary>
    /// Define el valor constante NotaCredito.
    /// </summary>
    public const string NotaCredito = "07";

    /// <summary>
    /// Define el valor constante NotaDebito.
    /// </summary>
    public const string NotaDebito = "08";

    /// <summary>
    /// Guía de remisión remitente electrónica (serie T###).
    /// </summary>
    public const string GuiaRemisionRemitente = "09";

    /// <summary>
    /// Guía de remisión transportista electrónica (serie V###).
    /// </summary>
    public const string GuiaRemisionTransportista = "31";

    /// <summary>
    /// Tipos que emite el MVP.
    /// </summary>
    public static readonly IReadOnlyList<string> Emitibles = [Factura, Boleta, NotaCredito, NotaDebito];

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="codigo">Valor de entrada 'codigo'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static bool EsNota(string codigo)
    {
        return codigo is NotaCredito or NotaDebito;
    }
}

/// <summary>
/// Catálogo 02: moneda (ISO 4217). SUNAT remite a la norma ISO; aquí van las de uso habitual.
/// </summary>
public static class Moneda
{

    /// <summary>
    /// Define el valor constante Catalogo.
    /// </summary>
    public const string Catalogo = "02";

    /// <summary>
    /// Define el valor constante Soles.
    /// </summary>
    public const string Soles = "PEN";

    /// <summary>
    /// Define el valor constante Dolares.
    /// </summary>
    public const string Dolares = "USD";

    /// <summary>
    /// Define el valor constante Euros.
    /// </summary>
    public const string Euros = "EUR";

    /// <summary>
    /// Almacena el estado asociado a Soportadas.
    /// </summary>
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

    /// <summary>
    /// Define el valor constante Catalogo.
    /// </summary>
    public const string Catalogo = "03";

    /// <summary>
    /// Define el valor constante Unidad.
    /// </summary>
    public const string Unidad = "NIU";

    /// <summary>
    /// Define el valor constante Servicio.
    /// </summary>
    public const string Servicio = "ZZ";

    /// <summary>
    /// Define el valor constante Kilogramo.
    /// </summary>
    public const string Kilogramo = "KGM";

    /// <summary>
    /// Define el valor constante Gramo.
    /// </summary>
    public const string Gramo = "GRM";

    /// <summary>
    /// Define el valor constante Litro.
    /// </summary>
    public const string Litro = "LTR";

    /// <summary>
    /// Define el valor constante Mililitro.
    /// </summary>
    public const string Mililitro = "MLT";

    /// <summary>
    /// Define el valor constante Metro.
    /// </summary>
    public const string Metro = "MTR";

    /// <summary>
    /// Define el valor constante MetroCuadrado.
    /// </summary>
    public const string MetroCuadrado = "MTK";

    /// <summary>
    /// Define el valor constante MetroCubico.
    /// </summary>
    public const string MetroCubico = "MTQ";

    /// <summary>
    /// Define el valor constante Galon.
    /// </summary>
    public const string Galon = "GLL";

    /// <summary>
    /// Define el valor constante Caja.
    /// </summary>
    public const string Caja = "BX";

    /// <summary>
    /// Define el valor constante Paquete.
    /// </summary>
    public const string Paquete = "PK";

    /// <summary>
    /// Define el valor constante Docena.
    /// </summary>
    public const string Docena = "DZN";

    /// <summary>
    /// Define el valor constante Bolsa.
    /// </summary>
    public const string Bolsa = "BG";

    /// <summary>
    /// Define el valor constante Botella.
    /// </summary>
    public const string Botella = "BO";

    /// <summary>
    /// Define el valor constante Tonelada.
    /// </summary>
    public const string Tonelada = "TNE";

    /// <summary>
    /// Define el valor constante Hora.
    /// </summary>
    public const string Hora = "HUR";

    /// <summary>
    /// Almacena el estado asociado a Habituales.
    /// </summary>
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

/// <summary>
/// Catálogo 05: tributos.
/// </summary>
public static class Tributo
{

    /// <summary>
    /// Define el valor constante Catalogo.
    /// </summary>
    public const string Catalogo = "05";

    /// <summary>
    /// Define el valor constante Igv.
    /// </summary>
    public const string Igv = "1000";

    /// <summary>
    /// Define el valor constante Ivap.
    /// </summary>
    public const string Ivap = "1016";

    /// <summary>
    /// Define el valor constante Isc.
    /// </summary>
    public const string Isc = "2000";

    /// <summary>
    /// Define el valor constante ImpuestoRenta.
    /// </summary>
    public const string ImpuestoRenta = "3000";

    /// <summary>
    /// Define el valor constante Icbper.
    /// </summary>
    public const string Icbper = "7152";

    /// <summary>
    /// Define el valor constante Exportacion.
    /// </summary>
    public const string Exportacion = "9995";

    /// <summary>
    /// Define el valor constante Gratuito.
    /// </summary>
    public const string Gratuito = "9996";

    /// <summary>
    /// Define el valor constante Exonerado.
    /// </summary>
    public const string Exonerado = "9997";

    /// <summary>
    /// Define el valor constante Inafecto.
    /// </summary>
    public const string Inafecto = "9998";

    /// <summary>
    /// Define el valor constante Otros.
    /// </summary>
    public const string Otros = "9999";

    /// <summary>
    /// Nombre del tributo que exige SUNAT en el XML (columna "Nombre" del catálogo 05).
    /// </summary>
    /// <param name="codigo">Valor de entrada 'codigo'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static string Nombre(string codigo)
    {
        return codigo switch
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
    }

    /// <summary>
    /// Código internacional del tributo (columna "Código internacional" del catálogo 05).
    /// </summary>
    /// <param name="codigo">Valor de entrada 'codigo'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static string CodigoInternacional(string codigo)
    {
        return codigo switch
        {
            Igv or Ivap or Exonerado => "VAT",
            Isc => "EXC",
            ImpuestoRenta => "TOX",
            Exportacion or Gratuito or Inafecto => "FRE",
            Icbper or Otros => "OTH",
            _ => throw new ArgumentException($"Tributo no reconocido: '{codigo}'.", nameof(codigo))
        };
    }
}

/// <summary>
/// Catálogo 06: tipo de documento de identidad.
/// </summary>
public static class TipoDocumentoIdentidad
{

    /// <summary>
    /// Define el valor constante Catalogo.
    /// </summary>
    public const string Catalogo = "06";

    /// <summary>
    /// Define el valor constante SinDocumento.
    /// </summary>
    public const string SinDocumento = "0";

    /// <summary>
    /// Define el valor constante Dni.
    /// </summary>
    public const string Dni = "1";

    /// <summary>
    /// Define el valor constante CarnetExtranjeria.
    /// </summary>
    public const string CarnetExtranjeria = "4";

    /// <summary>
    /// Define el valor constante Ruc.
    /// </summary>
    public const string Ruc = "6";

    /// <summary>
    /// Define el valor constante Pasaporte.
    /// </summary>
    public const string Pasaporte = "7";
}

/// <summary>
/// Catálogo 07: tipo de afectación del IGV.
/// </summary>
public static class TipoAfectacionIgv
{

    /// <summary>
    /// Define el valor constante Catalogo.
    /// </summary>
    public const string Catalogo = "07";

    /// <summary>
    /// Define el valor constante Gravado.
    /// </summary>
    public const string Gravado = "10";

    /// <summary>
    /// Define el valor constante GravadoIvap.
    /// </summary>
    public const string GravadoIvap = "17";

    /// <summary>
    /// Define el valor constante Exonerado.
    /// </summary>
    public const string Exonerado = "20";

    /// <summary>
    /// Define el valor constante ExoneradoGratuito.
    /// </summary>
    public const string ExoneradoGratuito = "21";

    /// <summary>
    /// Define el valor constante Inafecto.
    /// </summary>
    public const string Inafecto = "30";

    /// <summary>
    /// Define el valor constante InafectoGratuito.
    /// </summary>
    public const string InafectoGratuito = "37";

    /// <summary>
    /// Define el valor constante Exportacion.
    /// </summary>
    public const string Exportacion = "40";

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="codigo">Valor de entrada 'codigo'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static bool EsGravado(string codigo)
    {
        return codigo.Length == 2 && codigo[0] == '1';
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="codigo">Valor de entrada 'codigo'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static bool EsExonerado(string codigo)
    {
        return codigo.Length == 2 && codigo[0] == '2';
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="codigo">Valor de entrada 'codigo'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static bool EsInafecto(string codigo)
    {
        return codigo.Length == 2 && codigo[0] == '3';
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="codigo">Valor de entrada 'codigo'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static bool EsExportacion(string codigo)
    {
        return codigo == Exportacion;
    }

    /// <summary>
    /// Operación onerosa (se cobra): 10, 17, 20, 30 y 40. El resto son gratuitas.
    /// </summary>
    /// <param name="codigo">Valor de entrada 'codigo'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static bool EsOnerosa(string codigo)
    {
        return codigo is Gravado or GravadoIvap or Exonerado or Inafecto or Exportacion;
    }

    /// <summary>
    /// Retiros, bonificaciones y transferencias gratuitas: 11–16, 21 y 31–37.
    /// </summary>
    /// <param name="codigo">Valor de entrada 'codigo'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static bool EsGratuita(string codigo)
    {
        return codigo is
        "11" or "12" or "13" or "14" or "15" or "16" or "21" or "31" or "32" or "33" or "34" or "35" or "36" or "37";
    }

    /// <summary>
    /// Tributo que corresponde a la afectación en una operación onerosa.
    /// </summary>
    /// <param name="codigo">Valor de entrada 'codigo'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static string TributoOneroso(string codigo)
    {
        return codigo switch
        {
            Gravado => Tributo.Igv,
            GravadoIvap => Tributo.Ivap,
            Exonerado => Tributo.Exonerado,
            Inafecto => Tributo.Inafecto,
            Exportacion => Tributo.Exportacion,
            _ => Tributo.Gratuito,
        };
    }
}

/// <summary>
/// Catálogo 09: tipo (motivo) de nota de crédito.
/// </summary>
public static class MotivoNotaCredito
{

    /// <summary>
    /// Define el valor constante Catalogo.
    /// </summary>
    public const string Catalogo = "09";

    /// <summary>
    /// Define el valor constante AnulacionOperacion.
    /// </summary>
    public const string AnulacionOperacion = "01";

    /// <summary>
    /// Define el valor constante AnulacionErrorRuc.
    /// </summary>
    public const string AnulacionErrorRuc = "02";

    /// <summary>
    /// Define el valor constante CorreccionDescripcion.
    /// </summary>
    public const string CorreccionDescripcion = "03";

    /// <summary>
    /// Define el valor constante DescuentoGlobal.
    /// </summary>
    public const string DescuentoGlobal = "04";

    /// <summary>
    /// Define el valor constante DescuentoPorItem.
    /// </summary>
    public const string DescuentoPorItem = "05";

    /// <summary>
    /// Define el valor constante DevolucionTotal.
    /// </summary>
    public const string DevolucionTotal = "06";

    /// <summary>
    /// Define el valor constante DevolucionPorItem.
    /// </summary>
    public const string DevolucionPorItem = "07";

    /// <summary>
    /// Define el valor constante Bonificacion.
    /// </summary>
    public const string Bonificacion = "08";

    /// <summary>
    /// Define el valor constante DisminucionValor.
    /// </summary>
    public const string DisminucionValor = "09";

    /// <summary>
    /// Define el valor constante OtrosConceptos.
    /// </summary>
    public const string OtrosConceptos = "10";

    /// <summary>
    /// Define el valor constante AjusteMontosFechasPago.
    /// </summary>
    public const string AjusteMontosFechasPago = "13";

    /// <summary>
    /// Indica si el motivo deja sin efecto el comprobante completo: anulación de la operación, anulación por error en el RUC o
    /// devolución total.
    /// </summary>
    /// <param name="motivo">Código del catálogo 09.</param>
    /// <returns><c>true</c> si la nota anula el comprobante por completo.</returns>
    public static bool AnulaTotalmente(string motivo)
    {
        return motivo is AnulacionOperacion or AnulacionErrorRuc or DevolucionTotal;
    }
}

/// <summary>
/// Catálogo 10: tipo (motivo) de nota de débito.
/// </summary>
public static class MotivoNotaDebito
{

    /// <summary>
    /// Define el valor constante Catalogo.
    /// </summary>
    public const string Catalogo = "10";

    /// <summary>
    /// Define el valor constante InteresesMora.
    /// </summary>
    public const string InteresesMora = "01";

    /// <summary>
    /// Define el valor constante AumentoValor.
    /// </summary>
    public const string AumentoValor = "02";

    /// <summary>
    /// Define el valor constante PenalidadesOtrosConceptos.
    /// </summary>
    public const string PenalidadesOtrosConceptos = "03";

    /// <summary>
    /// Vigente desde el 01/01/2027; solo para operaciones inafectas.
    /// </summary>
    public const string Penalidades = "13";
}

/// <summary>
/// Catálogo 16: tipo de precio de venta unitario.
/// </summary>
public static class TipoPrecio
{

    /// <summary>
    /// Define el valor constante Catalogo.
    /// </summary>
    public const string Catalogo = "16";

    /// <summary>
    /// Define el valor constante PrecioConIgv.
    /// </summary>
    public const string PrecioConIgv = "01";

    /// <summary>
    /// Define el valor constante ValorReferencialGratuito.
    /// </summary>
    public const string ValorReferencialGratuito = "02";
}

/// <summary>
/// Catálogo 19: estado del ítem en el resumen diario.
/// </summary>
public static class EstadoItemResumen
{

    /// <summary>
    /// Define el valor constante Catalogo.
    /// </summary>
    public const string Catalogo = "19";

    /// <summary>
    /// Define el valor constante Adicionar.
    /// </summary>
    public const string Adicionar = "1";

    /// <summary>
    /// Define el valor constante Modificar.
    /// </summary>
    public const string Modificar = "2";

    /// <summary>
    /// Define el valor constante Anulado.
    /// </summary>
    public const string Anulado = "3";
}

/// <summary>
/// Catálogo 51: tipo de operación.
/// </summary>
public static class TipoOperacion
{

    /// <summary>
    /// Define el valor constante Catalogo.
    /// </summary>
    public const string Catalogo = "51";

    /// <summary>
    /// Define el valor constante VentaInterna.
    /// </summary>
    public const string VentaInterna = "0101";

    /// <summary>
    /// Define el valor constante ExportacionBienes.
    /// </summary>
    public const string ExportacionBienes = "0200";

    /// <summary>
    /// Define el valor constante SujetaDetraccion.
    /// </summary>
    public const string SujetaDetraccion = "1001";

    /// <summary>
    /// Define el valor constante SujetaPercepcion.
    /// </summary>
    public const string SujetaPercepcion = "2001";

    /// <summary>
    /// Exportación de servicios prestados íntegramente en el país.
    /// </summary>
    public const string ExportacionServicios = "0201";

    /// <summary>
    /// Tipos de operación de exportación que admite el sistema.
    /// </summary>
    /// <param name="codigo">Tipo de operación.</param>
    /// <returns>Verdadero si es exportación.</returns>
    public static bool EsExportacion(string codigo)
    {
        return codigo is ExportacionBienes or ExportacionServicios;
    }
}

/// <summary>
/// Catálogo 52: leyendas.
/// </summary>
public static class Leyenda
{

    /// <summary>
    /// Define el valor constante Catalogo.
    /// </summary>
    public const string Catalogo = "52";

    /// <summary>
    /// Define el valor constante MontoEnLetras.
    /// </summary>
    public const string MontoEnLetras = "1000";

    /// <summary>
    /// Define el valor constante TransferenciaGratuita.
    /// </summary>
    public const string TransferenciaGratuita = "1002";

    /// <summary>
    /// Define el valor constante OperacionSujetaDetraccion.
    /// </summary>
    public const string OperacionSujetaDetraccion = "2006";

    /// <summary>
    /// Leyenda "COMPROBANTE DE PERCEPCIÓN".
    /// </summary>
    public const string ComprobantePercepcion = "2000";
}

/// <summary>
/// Catálogo 53: cargos, descuentos y otras deducciones.
/// </summary>
public static class CargoDescuento
{

    /// <summary>
    /// Define el valor constante Catalogo.
    /// </summary>
    public const string Catalogo = "53";

    /// <summary>
    /// Define el valor constante DescuentoItemAfectaBase.
    /// </summary>
    public const string DescuentoItemAfectaBase = "00";

    /// <summary>
    /// Define el valor constante DescuentoItemNoAfectaBase.
    /// </summary>
    public const string DescuentoItemNoAfectaBase = "01";

    /// <summary>
    /// Define el valor constante DescuentoGlobalAfectaBase.
    /// </summary>
    public const string DescuentoGlobalAfectaBase = "02";

    /// <summary>
    /// Define el valor constante DescuentoGlobalNoAfectaBase.
    /// </summary>
    public const string DescuentoGlobalNoAfectaBase = "03";

    /// <summary>
    /// Descuento global por anticipos gravados (afecta la base del IGV).
    /// </summary>
    public const string AnticipoGravado = "04";

    /// <summary>
    /// Descuento global por anticipos exonerados.
    /// </summary>
    public const string AnticipoExonerado = "05";

    /// <summary>
    /// Descuento global por anticipos inafectos.
    /// </summary>
    public const string AnticipoInafecto = "06";

    /// <summary>
    /// Percepción venta interna (2%).
    /// </summary>
    public const string PercepcionVentaInterna = "51";

    /// <summary>
    /// Percepción a la adquisición de combustible (1%).
    /// </summary>
    public const string PercepcionCombustible = "52";

    /// <summary>
    /// Percepción al agente de percepción con tasa especial (0.5%).
    /// </summary>
    public const string PercepcionTasaEspecial = "53";

    /// <summary>
    /// Retención del IGV (3%).
    /// </summary>
    public const string RetencionIgv = "62";

    /// <summary>
    /// Define el valor constante RecargoConsumoPropinas.
    /// </summary>
    public const string RecargoConsumoPropinas = "46";
}

/// <summary>
/// Catálogo 12: documentos relacionados tributarios.
/// </summary>
public static class TipoDocumentoRelacionado
{

    /// <summary>
    /// Define el valor constante Catalogo.
    /// </summary>
    public const string Catalogo = "12";

    /// <summary>
    /// Factura emitida por anticipos.
    /// </summary>
    public const string FacturaAnticipo = "02";
}