using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Calculo;
using InvoiceSystemPE.Domain.Entities;
using System.Text.RegularExpressions;

namespace InvoiceSystemPE.Domain.Validacion;

/// <summary>
/// Reglas de las operaciones tributarias de la factura: exportación, detracción, percepción, retención del IGV y
/// anticipos (hoja "Factura2_0" de SUNAT).
/// </summary>
public static partial class ValidadorComprobante
{
    /// <summary>Campo de validación correspondiente a los anticipos.</summary>
    private const string CampoAnticipos = "anticipos";

    /// <summary>
    /// Catálogo 54: bienes y servicios sujetos a detracción.
    /// </summary>
    public const string CatalogoDetraccion = "54";

    /// <summary>
    /// Catálogo 59: medios de pago.
    /// </summary>
    public const string CatalogoMedioPago = "59";

    /// <summary>
    /// Tipos de operación que admite el sistema en una factura.
    /// </summary>
    public static readonly IReadOnlySet<string> OperacionesFactura = new HashSet<string>
    {
        TipoOperacion.VentaInterna, TipoOperacion.ExportacionBienes, TipoOperacion.ExportacionServicios,
        TipoOperacion.SujetaDetraccion, TipoOperacion.SujetaPercepcion
    };

    private static void ValidarOperacion(Comprobante c, Action<string, string> error)
    {
        var tieneDetraccion = !string.IsNullOrWhiteSpace(c.DetraccionCodigo);
        var tienePercepcion = !string.IsNullOrWhiteSpace(c.PercepcionCodigo);
        var tieneRetencion = c.RetencionMonto is not null;
        var tieneAnticipos = c.Anticipos.Count > 0;

        if (c.TipoDocumento != TipoDocumento.Factura)
        {
            // La boleta y las notas no llevan estas operaciones (las notas solo heredan el tipo de operación).
            if (c.TipoDocumento == TipoDocumento.Boleta && c.TipoOperacion != TipoOperacion.VentaInterna)
            {
                error("tipoOperacion", "La boleta electrónica solo admite venta interna.");
            }

            if (tieneDetraccion || tienePercepcion || tieneRetencion || tieneAnticipos || c.EsAnticipo)
            {
                error("tipoOperacion", "La detracción, la percepción, la retención y los anticipos solo se usan en una factura electrónica.");
            }

            return;
        }

        if (!OperacionesFactura.Contains(c.TipoOperacion))
        {
            error("tipoOperacion", "Elige el tipo de operación: venta interna, exportación, detracción o percepción.");
            return;
        }

        var exportacion = TipoOperacion.EsExportacion(c.TipoOperacion);
        foreach (var item in c.Items.OrderBy(i => i.Orden))
        {
            // ERR-2642: en una exportación todos los ítems son de exportación (40); y solo ahí.
            if (exportacion && item.TipoAfectacionIgv != TipoAfectacionIgv.Exportacion)
            {
                error($"items[{item.Orden}].tipoAfectacionIgv", $"Ítem {item.Orden}: en una exportación todos los ítems van como \"Exportación\".");
            }
            else if (!exportacion && item.TipoAfectacionIgv == TipoAfectacionIgv.Exportacion)
            {
                error($"items[{item.Orden}].tipoAfectacionIgv", $"Ítem {item.Orden}: \"Exportación\" solo se usa cuando el tipo de operación es una exportación.");
            }
        }

        ValidarDetraccion(c, tieneDetraccion, error);
        ValidarPercepcion(c, tienePercepcion, error);
        ValidarRetencion(c, tieneRetencion, exportacion, error);
        ValidarAnticipos(c, tieneAnticipos, error);
    }

    private static void ValidarDetraccion(Comprobante c, bool tieneDetraccion, Action<string, string> error)
    {
        // ERR-3127 y ERR-3128: el tipo de operación 1001 y la detracción van juntos.
        if (c.TipoOperacion == TipoOperacion.SujetaDetraccion && !tieneDetraccion)
        {
            error("detraccion.codigo", "Una operación sujeta a detracción debe indicar el bien o servicio (catálogo 54).");
            return;
        }

        if (c.TipoOperacion != TipoOperacion.SujetaDetraccion)
        {
            if (tieneDetraccion)
            {
                error("detraccion", "La detracción solo se usa con el tipo de operación \"Sujeta a detracción\".");
            }

            return;
        }

        if (c.DetraccionPorcentaje is not (> 0 and <= 100))
        {
            error("detraccion.porcentaje", "Indica el porcentaje de la detracción (mayor a 0 y hasta 100).");
        }

        // ERR-3034: la cuenta en el Banco de la Nación es obligatoria.
        if (string.IsNullOrWhiteSpace(c.DetraccionCuenta) || !CuentaBancaria().IsMatch(c.DetraccionCuenta))
        {
            error("detraccion.cuenta", "Indica tu cuenta de detracciones en el Banco de la Nación (solo números y guiones).");
        }

        if (c.DetraccionMonto is null)
        {
            error("tipoCambio", "Indica el tipo de cambio: la detracción se deposita en soles.");
        }
        else if (c.DetraccionMonto <= 0)
        {
            error("detraccion.porcentaje", "El monto de la detracción debe ser mayor a cero.");
        }
    }

    private static void ValidarPercepcion(Comprobante c, bool tienePercepcion, Action<string, string> error)
    {
        // ERR-3093, ERR-3308 y ERR-3330: el tipo de operación 2001 y la percepción van juntos, y solo al contado.
        if (c.TipoOperacion == TipoOperacion.SujetaPercepcion && !tienePercepcion)
        {
            error("percepcion.codigo", "Una operación sujeta a percepción debe indicar el régimen de percepción.");
            return;
        }

        if (c.TipoOperacion != TipoOperacion.SujetaPercepcion)
        {
            if (tienePercepcion)
            {
                error("percepcion", "La percepción solo se usa con el tipo de operación \"Sujeta a percepción\".");
            }

            return;
        }

        if (OperacionesTributarias.TasaPercepcion(c.PercepcionCodigo) is null)
        {
            error("percepcion.codigo", "Elige el régimen de percepción: venta interna (2 %), combustible (1 %) o agente de percepción (0,5 %).");
        }

        if (c.FormaPago != FormaPago.Contado)
        {
            error("formaPago", "Una factura con percepción se emite al contado.");
        }

        if (c.PercepcionMonto is null)
        {
            error("tipoCambio", "Indica el tipo de cambio: la percepción se calcula en soles.");
        }
    }

    private static void ValidarRetencion(Comprobante c, bool tieneRetencion, bool exportacion, Action<string, string> error)
    {
        if (!tieneRetencion)
        {
            return;
        }

        if (exportacion || c.TipoOperacion is TipoOperacion.SujetaDetraccion or TipoOperacion.SujetaPercepcion)
        {
            error("retencion", "La retención del IGV no se aplica a exportaciones ni a operaciones con detracción o percepción.");
            return;
        }

        // ERR-3262: el cliente debe tener RUC (y ser agente de retención).
        if (c.ClienteTipoDocumento != TipoDocumentoIdentidad.Ruc)
        {
            error("retencion", "La retención solo aplica si el cliente es agente de retención (con RUC).");
        }

        var enSoles = OperacionesTributarias.EnSoles(c.Total, c.Moneda, c.TipoCambio);
        if (enSoles is null)
        {
            error("tipoCambio", "Indica el tipo de cambio para saber si la operación supera S/ 700.");
        }
        else if (enSoles <= OperacionesTributarias.MinimoRetencionSoles)
        {
            error("retencion", "La retención del IGV solo se aplica a operaciones de más de S/ 700.");
        }
    }

    private static void ValidarAnticipos(Comprobante c, bool tieneAnticipos, Action<string, string> error)
    {
        if (!tieneAnticipos)
        {
            return;
        }

        if (c.EsAnticipo)
        {
            error(CampoAnticipos, "Una factura de anticipo no puede descontar otros anticipos.");
        }

        if (c.AnticiposGravado > c.TotalGravado + ToleranciaSunat
            || c.AnticiposExonerado > c.TotalExonerado + ToleranciaSunat
            || c.AnticiposInafecto > c.TotalInafecto + ToleranciaSunat)
        {
            error(CampoAnticipos, "Los anticipos superan lo que se está facturando: descuenta solo lo que corresponde a esta venta.");
        }

        if (c.Total < 0)
        {
            error(CampoAnticipos, "Los anticipos superan el importe de la factura.");
        }

        if (c.TotalAnticipos > 0 && c.Anticipos.Any(a => a.Total <= 0))
        {
            error(CampoAnticipos, "Cada anticipo debe tener un importe mayor a cero.");
        }
    }

    [GeneratedRegex("^[0-9][0-9-]{4,29}$")]
    private static partial Regex CuentaBancaria();
}