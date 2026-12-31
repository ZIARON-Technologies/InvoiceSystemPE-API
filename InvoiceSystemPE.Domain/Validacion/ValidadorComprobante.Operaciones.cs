using InvoiceSystemPE.Common;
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

    private static void ValidarOperacion(Comprobante c, ValidationErrorHandler error)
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
                error("tipoOperacion", AppResponseMessages.DomainValidation.Message001, AppResponseCodes.Messages.DomainValidation.Message001);
            }

            if (tieneDetraccion || tienePercepcion || tieneRetencion || tieneAnticipos || c.EsAnticipo)
            {
                error("tipoOperacion", AppResponseMessages.DomainValidation.Message002, AppResponseCodes.Messages.DomainValidation.Message002);
            }

            return;
        }

        if (!OperacionesFactura.Contains(c.TipoOperacion))
        {
            error("tipoOperacion", AppResponseMessages.DomainValidation.Message003, AppResponseCodes.Messages.DomainValidation.Message003);
            return;
        }

        var exportacion = TipoOperacion.EsExportacion(c.TipoOperacion);
        foreach (var item in c.Items.OrderBy(i => i.Orden))
        {
            // ERR-2642: en una exportación todos los ítems son de exportación (40); y solo ahí.
            if (exportacion && item.TipoAfectacionIgv != TipoAfectacionIgv.Exportacion)
            {
                error($"items[{item.Orden}].tipoAfectacionIgv", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.Message001, (object)(item.Orden)), AppResponseCodes.Messages.DomainTemplates.Message001);
            }
            else if (!exportacion && item.TipoAfectacionIgv == TipoAfectacionIgv.Exportacion)
            {
                error($"items[{item.Orden}].tipoAfectacionIgv", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.Message002, (object)(item.Orden)), AppResponseCodes.Messages.DomainTemplates.Message002);
            }
        }

        ValidarDetraccion(c, tieneDetraccion, error);
        ValidarPercepcion(c, tienePercepcion, error);
        ValidarRetencion(c, tieneRetencion, exportacion, error);
        ValidarAnticipos(c, tieneAnticipos, error);
    }

    private static void ValidarDetraccion(Comprobante c, bool tieneDetraccion, ValidationErrorHandler error)
    {
        // ERR-3127 y ERR-3128: el tipo de operación 1001 y la detracción van juntos.
        if (c.TipoOperacion == TipoOperacion.SujetaDetraccion && !tieneDetraccion)
        {
            error("detraccion.codigo", AppResponseMessages.DomainValidation.Message004, AppResponseCodes.Messages.DomainValidation.Message004);
            return;
        }

        if (c.TipoOperacion != TipoOperacion.SujetaDetraccion)
        {
            if (tieneDetraccion)
            {
                error("detraccion", AppResponseMessages.DomainValidation.Message005, AppResponseCodes.Messages.DomainValidation.Message005);
            }

            return;
        }

        if (c.DetraccionPorcentaje is not (> 0 and <= 100))
        {
            error("detraccion.porcentaje", AppResponseMessages.DomainValidation.Message006, AppResponseCodes.Messages.DomainValidation.Message006);
        }

        // ERR-3034: la cuenta en el Banco de la Nación es obligatoria.
        if (string.IsNullOrWhiteSpace(c.DetraccionCuenta) || !CuentaBancaria().IsMatch(c.DetraccionCuenta))
        {
            error("detraccion.cuenta", AppResponseMessages.DomainValidation.Message007, AppResponseCodes.Messages.DomainValidation.Message007);
        }

        if (c.DetraccionMonto is null)
        {
            error("tipoCambio", AppResponseMessages.DomainValidation.Message008, AppResponseCodes.Messages.DomainValidation.Message008);
        }
        else if (c.DetraccionMonto <= 0)
        {
            error("detraccion.porcentaje", AppResponseMessages.DomainValidation.Message009, AppResponseCodes.Messages.DomainValidation.Message009);
        }
    }

    private static void ValidarPercepcion(Comprobante c, bool tienePercepcion, ValidationErrorHandler error)
    {
        // ERR-3093, ERR-3308 y ERR-3330: el tipo de operación 2001 y la percepción van juntos, y solo al contado.
        if (c.TipoOperacion == TipoOperacion.SujetaPercepcion && !tienePercepcion)
        {
            error("percepcion.codigo", AppResponseMessages.DomainValidation.Message010, AppResponseCodes.Messages.DomainValidation.Message010);
            return;
        }

        if (c.TipoOperacion != TipoOperacion.SujetaPercepcion)
        {
            if (tienePercepcion)
            {
                error("percepcion", AppResponseMessages.DomainValidation.Message011, AppResponseCodes.Messages.DomainValidation.Message011);
            }

            return;
        }

        if (OperacionesTributarias.TasaPercepcion(c.PercepcionCodigo) is null)
        {
            error("percepcion.codigo", AppResponseMessages.DomainValidation.Message012, AppResponseCodes.Messages.DomainValidation.Message012);
        }

        if (c.FormaPago != FormaPago.Contado)
        {
            error("formaPago", AppResponseMessages.DomainValidation.Message013, AppResponseCodes.Messages.DomainValidation.Message013);
        }

        if (c.PercepcionMonto is null)
        {
            error("tipoCambio", AppResponseMessages.DomainValidation.Message014, AppResponseCodes.Messages.DomainValidation.Message014);
        }
    }

    private static void ValidarRetencion(Comprobante c, bool tieneRetencion, bool exportacion, ValidationErrorHandler error)
    {
        if (!tieneRetencion)
        {
            return;
        }

        if (exportacion || c.TipoOperacion is TipoOperacion.SujetaDetraccion or TipoOperacion.SujetaPercepcion)
        {
            error("retencion", AppResponseMessages.DomainValidation.Message015, AppResponseCodes.Messages.DomainValidation.Message015);
            return;
        }

        // ERR-3262: el cliente debe tener RUC (y ser agente de retención).
        if (c.ClienteTipoDocumento != TipoDocumentoIdentidad.Ruc)
        {
            error("retencion", AppResponseMessages.DomainValidation.Message016, AppResponseCodes.Messages.DomainValidation.Message016);
        }

        var enSoles = OperacionesTributarias.EnSoles(c.Total, c.Moneda, c.TipoCambio);
        if (enSoles is null)
        {
            error("tipoCambio", AppResponseMessages.DomainValidation.Message017, AppResponseCodes.Messages.DomainValidation.Message017);
        }
        else if (enSoles <= OperacionesTributarias.MinimoRetencionSoles)
        {
            error("retencion", AppResponseMessages.DomainValidation.Message018, AppResponseCodes.Messages.DomainValidation.Message018);
        }
    }

    private static void ValidarAnticipos(Comprobante c, bool tieneAnticipos, ValidationErrorHandler error)
    {
        if (!tieneAnticipos)
        {
            return;
        }

        if (c.EsAnticipo)
        {
            error(CampoAnticipos, AppResponseMessages.DomainValidation.Message019, AppResponseCodes.Messages.DomainValidation.Message019);
        }

        if (c.AnticiposGravado > c.TotalGravado + ToleranciaSunat
            || c.AnticiposExonerado > c.TotalExonerado + ToleranciaSunat
            || c.AnticiposInafecto > c.TotalInafecto + ToleranciaSunat)
        {
            error(CampoAnticipos, AppResponseMessages.DomainValidation.Message020, AppResponseCodes.Messages.DomainValidation.Message020);
        }

        if (c.Total < 0)
        {
            error(CampoAnticipos, AppResponseMessages.DomainValidation.Message021, AppResponseCodes.Messages.DomainValidation.Message021);
        }

        if (c.TotalAnticipos > 0 && c.Anticipos.Any(a => a.Total <= 0))
        {
            error(CampoAnticipos, AppResponseMessages.DomainValidation.Message022, AppResponseCodes.Messages.DomainValidation.Message022);
        }
    }

    [GeneratedRegex("^[0-9][0-9-]{4,29}$")]
    private static partial Regex CuentaBancaria();
}