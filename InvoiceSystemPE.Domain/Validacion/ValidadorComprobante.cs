using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using System.Text.RegularExpressions;
namespace InvoiceSystemPE.Domain.Validacion;

/// <summary>
/// Revisa una factura o boleta ya calculada antes de generar su XML, para detectar aquí lo que
/// SUNAT rechazaría después. Devuelve todos los problemas juntos, con mensajes para el usuario.
/// Reglas de SUNAT de referencia: <c>docs/sunat/REGLAS-FACTURA.md</c> y <c>REGLAS-BOLETA.md</c>.
/// </summary>
public static partial class ValidadorComprobante
{
    /// <summary>
    /// Tolerancia que aplica SUNAT al comparar importes calculados (± 1).
    /// </summary>
    private const decimal ToleranciaSunat = 1m;

    /// <summary>
    /// Define el valor constante NumeroMaximo.
    /// </summary>
    private const int NumeroMaximo = 99_999_999;

    /// <summary>
    /// Define el valor constante Coutas.
    /// </summary>
    private const string Coutas = "cuotas";

    /// <summary>
    /// Almacena el estado asociado a MotivosNotaCredito.
    /// </summary>
    private static readonly HashSet<string> MotivosNotaCredito =
    [
        MotivoNotaCredito.AnulacionOperacion, MotivoNotaCredito.AnulacionErrorRuc,
        MotivoNotaCredito.CorreccionDescripcion, MotivoNotaCredito.DescuentoGlobal,
        MotivoNotaCredito.DescuentoPorItem, MotivoNotaCredito.DevolucionTotal,
        MotivoNotaCredito.DevolucionPorItem, MotivoNotaCredito.Bonificacion,
        MotivoNotaCredito.DisminucionValor, MotivoNotaCredito.OtrosConceptos,
        MotivoNotaCredito.AjusteMontosFechasPago
    ];

    /// <summary>
    /// Almacena el estado asociado a MotivosNotaDebito.
    /// </summary>
    private static readonly HashSet<string> MotivosNotaDebito =
    [
        MotivoNotaDebito.InteresesMora, MotivoNotaDebito.AumentoValor,
        MotivoNotaDebito.PenalidadesOtrosConceptos, MotivoNotaDebito.Penalidades
    ];

    /// <summary>
    /// Validaciones que no necesitan la base de datos: formatos, coherencia de importes y reglas del comprobante.
    /// </summary>
    /// <param name="comprobante">Valor de entrada 'comprobante'.</param>
    /// <param name="empresa">Valor de entrada 'empresa'.</param>
    /// <param name="reglas">Valor de entrada 'reglas'.</param>
    /// <returns>El resultado de la operación.</returns>
    public static IReadOnlyList<ErrorValidacion> Validar(Comprobante comprobante, Empresa empresa, ReglasValidacion reglas = null)
    {
        ArgumentNullException.ThrowIfNull(comprobante);
        ArgumentNullException.ThrowIfNull(empresa);
        reglas ??= new ReglasValidacion();

        var errores = new List<ErrorValidacion>();
        /// <summary>
        /// Agrega un error de validación asociado a un campo del comprobante.
        /// </summary>
        /// <param name="campo">Nombre o ruta del campo con error.</param>
        /// <param name="mensaje">Descripción del error detectado.</param>
        void Error(string campo, string mensaje, string messageCode = null)
        {
            errores.Add(new ErrorValidacion(campo, mensaje, messageCode));
        }
        if (comprobante.TipoDocumento is not (TipoDocumento.Factura or TipoDocumento.Boleta or TipoDocumento.NotaCredito or TipoDocumento.NotaDebito))
        {
            Error("tipoDocumento", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.Message003, (object)(comprobante.TipoDocumento)), AppResponseCodes.Messages.DomainTemplates.Message003);
            return errores;
        }

        ValidarEmisor(empresa, Error);
        ValidarCabecera(comprobante, Error);
        ValidarCliente(comprobante, reglas, Error);
        ValidarItems(comprobante, Error);
        ValidarTotales(comprobante, reglas, Error);
        ValidarFormaDePago(comprobante, Error);
        ValidarOperacion(comprobante, Error);
        ValidarNota(comprobante, Error);

        return errores;
    }

    /// <summary>
    /// Validaciones contra las tablas maestras de catálogos: tipo de operación, afectación del IGV vigente
    /// en la fecha de emisión y código de producto SUNAT (rechazo ERR-3496 desde el 01/01/2027).
    /// </summary>
    /// <param name="comprobante">Valor de entrada 'comprobante'.</param>
    /// <param name="catalogos">Valor de entrada 'catalogos'.</param>
    /// <param name="productos">Valor de entrada 'productos'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public static async Task<IReadOnlyList<ErrorValidacion>> ValidarCatalogosAsync(Comprobante comprobante, ICatalogosSunat catalogos, IProductosSunat productos, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(comprobante);
        ArgumentNullException.ThrowIfNull(catalogos);
        ArgumentNullException.ThrowIfNull(productos);

        var errores = new List<ErrorValidacion>();
        var fecha = DateOnly.FromDateTime(comprobante.FechaEmision);

        if (!await catalogos.EsValidoAsync(TipoOperacion.Catalogo, comprobante.TipoOperacion, fecha, cancellationToken))
        {
            errores.Add(new ErrorValidacion("tipoOperacion", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.Message004, (object)(comprobante.TipoOperacion)), AppResponseCodes.Messages.DomainTemplates.Message004));
        }

        if (!string.IsNullOrWhiteSpace(comprobante.DetraccionCodigo)
            && !await catalogos.EsValidoAsync(CatalogoDetraccion, comprobante.DetraccionCodigo, fecha, cancellationToken))
        {
            errores.Add(new ErrorValidacion("detraccion.codigo", AppResponseMessages.DomainValidation.Message023, AppResponseCodes.Messages.DomainValidation.Message023));
        }

        if (!string.IsNullOrWhiteSpace(comprobante.DetraccionMedioPago)
            && !await catalogos.EsValidoAsync(CatalogoMedioPago, comprobante.DetraccionMedioPago, fecha, cancellationToken))
        {
            errores.Add(new ErrorValidacion("detraccion.medioPago", AppResponseMessages.DomainValidation.Message024, AppResponseCodes.Messages.DomainValidation.Message024));
        }

        foreach (var item in comprobante.Items.OrderBy(i => i.Orden))
        {
            var campo = $"items[{item.Orden - 1}]";

            if (!await catalogos.EsValidoAsync(TipoAfectacionIgv.Catalogo, item.TipoAfectacionIgv, fecha, cancellationToken))
            {
                errores.Add(new ErrorValidacion($"{campo}.tipoAfectacionIgv", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.Message005, (object)(item.Orden), (object)(item.TipoAfectacionIgv)), AppResponseCodes.Messages.DomainTemplates.Message005));
            }

            if (!string.IsNullOrWhiteSpace(item.CodigoProductoSunat) && !await productos.EsValidoAsync(item.CodigoProductoSunat, cancellationToken))
            {
                errores.Add(new ErrorValidacion($"{campo}.codigoProductoSunat", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.Message006, (object)(item.Orden), (object)(item.CodigoProductoSunat)), AppResponseCodes.Messages.DomainTemplates.Message006));
            }
        }

        return errores;
    }

    /// <summary>
    /// Valida la información recibida.
    /// </summary>
    /// <param name="empresa">Valor de entrada 'empresa'.</param>
    /// <param name="error">Valor de entrada 'error'.</param>
    private static void ValidarEmisor(Empresa empresa, ValidationErrorHandler error)
    {
        if (!Ruc.EsValido(empresa.Ruc))
        {
            error("emisor.ruc", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.Message007, (object)(empresa.Ruc)), AppResponseCodes.Messages.DomainTemplates.Message007);
        }

        if (string.IsNullOrWhiteSpace(empresa.RazonSocial))
        {
            error("emisor.razonSocial", AppResponseMessages.DomainValidation.Message025, AppResponseCodes.Messages.DomainValidation.Message025);
        }

        if (string.IsNullOrWhiteSpace(empresa.Direccion))
        {
            error("emisor.direccion", AppResponseMessages.DomainValidation.Message026, AppResponseCodes.Messages.DomainValidation.Message026);
        }

        if (empresa.Ubigeo is not { Length: 6 } || !empresa.Ubigeo.All(char.IsAsciiDigit))
        {
            error("emisor.ubigeo", AppResponseMessages.DomainValidation.Message027, AppResponseCodes.Messages.DomainValidation.Message027);
        }

        if (empresa.CodigoEstablecimiento is not { Length: 4 } || !empresa.CodigoEstablecimiento.All(char.IsAsciiDigit))
        {
            error("emisor.codigoEstablecimiento", AppResponseMessages.DomainValidation.Message028, AppResponseCodes.Messages.DomainValidation.Message028);
        }
    }

    /// <summary>
    /// Valida la información recibida.
    /// </summary>
    /// <param name="c">Valor de entrada 'c'.</param>
    /// <param name="error">Valor de entrada 'error'.</param>
    private static void ValidarCabecera(Comprobante c, ValidationErrorHandler error)
    {
        var esFactura = c.TipoDocumento == TipoDocumento.Factura;
        var esNota = TipoDocumento.EsNota(c.TipoDocumento);

        var (formatoSerie, reglaSerie) = (SerieBoleta(), AppResponseMessages.DomainFragments.ReceiptSeries);
        if (esNota)
        {
            (formatoSerie, reglaSerie) = (SerieNota(), AppResponseMessages.DomainFragments.NoteSeries);
        }
        else if (esFactura)
        {
            (formatoSerie, reglaSerie) = (SerieFactura(), AppResponseMessages.DomainFragments.InvoiceSeries);
        }

        if (c.Serie is null || !formatoSerie.IsMatch(c.Serie))
        {
            error("serie", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.Message008, (object)(c.Serie), (object)(reglaSerie)), AppResponseCodes.Messages.DomainTemplates.Message008);
        }

        if (c.Numero is < 1 or > NumeroMaximo)
        {
            error("numero", AppResponseMessages.DomainValidation.Message029, AppResponseCodes.Messages.DomainValidation.Message029);
        }

        if (c.FechaEmision == default)
        {
            error("fechaEmision", AppResponseMessages.DomainValidation.Message030, AppResponseCodes.Messages.DomainValidation.Message030);
        }

        if (!Moneda.Soportadas.ContainsKey(c.Moneda))
        {
            error("moneda", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.Message009, (object)(c.Moneda), (object)(string.Join(", ", Moneda.Soportadas.Keys))), AppResponseCodes.Messages.DomainTemplates.Message009);
        }

        if (string.IsNullOrWhiteSpace(c.MontoEnLetras) || c.MontoEnLetras.Length > 200)
        {
            error("montoEnLetras", AppResponseMessages.DomainValidation.Message031, AppResponseCodes.Messages.DomainValidation.Message031);
        }
    }

    /// <summary>
    /// Valida la información recibida.
    /// </summary>
    /// <param name="c">Valor de entrada 'c'.</param>
    /// <param name="reglas">Valor de entrada 'reglas'.</param>
    /// <param name="error">Valor de entrada 'error'.</param>
#pragma warning disable S3776
    private static void ValidarCliente(Comprobante c, ReglasValidacion reglas, ValidationErrorHandler error)
#pragma warning restore S3776
    {
        var tipo = c.ClienteTipoDocumento;
        var numero = c.ClienteNumeroDocumento ?? string.Empty;
        var nombre = c.ClienteNombre?.Trim() ?? string.Empty;
        var sinIdentificar = tipo == TipoDocumentoIdentidad.SinDocumento;

        if (nombre.Length is < 3 or > 1500 || nombre.Any(char.IsControl))
        {
            error("cliente.nombre", AppResponseMessages.DomainValidation.Message032, AppResponseCodes.Messages.DomainValidation.Message032);
        }

        if (c.TipoDocumento == TipoDocumento.Factura)
        {
            // ERR-2800: en una venta interna, la factura solo se emite a un cliente con RUC; en una exportación, a un
            // cliente del exterior (sin RUC peruano).
            if (TipoOperacion.EsExportacion(c.TipoOperacion))
            {
                if (tipo is TipoDocumentoIdentidad.Ruc or TipoDocumentoIdentidad.Dni)
                {
                    error("cliente.tipoDocumento", AppResponseMessages.DomainValidation.Message033, AppResponseCodes.Messages.DomainValidation.Message033);
                    return;
                }
            }
            else
            {
                if (tipo != TipoDocumentoIdentidad.Ruc)
                {
                    error("cliente.tipoDocumento", AppResponseMessages.DomainValidation.Message034, AppResponseCodes.Messages.DomainValidation.Message034);
                    return;
                }
            }
        }
        else
        {
            if (sinIdentificar && c.Total > reglas.MontoBoletaRequiereCliente)
            {
                error("cliente.tipoDocumento", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.Message010, (object)(reglas.MontoBoletaRequiereCliente)), AppResponseCodes.Messages.DomainTemplates.Message010);
                return;
            }
        }
        switch (tipo)
        {
            case TipoDocumentoIdentidad.Ruc when !Ruc.EsValido(numero):
                error("cliente.numeroDocumento", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.Message011, (object)(numero)), AppResponseCodes.Messages.DomainTemplates.Message011);
                break;
            case TipoDocumentoIdentidad.Dni when numero.Length != 8 || !numero.All(char.IsAsciiDigit):
                error("cliente.numeroDocumento", AppResponseMessages.DomainValidation.Message035, AppResponseCodes.Messages.DomainValidation.Message035);
                break;
            case TipoDocumentoIdentidad.SinDocumento:
                break;
            case TipoDocumentoIdentidad.Ruc or TipoDocumentoIdentidad.Dni:
                break;
            default:
                if (numero.Length is < 1 or > 15 || numero.Any(char.IsWhiteSpace))
                {
                    error("cliente.numeroDocumento", AppResponseMessages.DomainValidation.Message036, AppResponseCodes.Messages.DomainValidation.Message036);
                }

                break;
        }
    }

    /// <summary>
    /// Valida la información recibida.
    /// </summary>
    /// <param name="c">Valor de entrada 'c'.</param>
    /// <param name="error">Valor de entrada 'error'.</param>
#pragma warning disable S3776
    private static void ValidarItems(Comprobante c, ValidationErrorHandler error)
#pragma warning restore S3776
    {
        if (c.Items.Count == 0)
        {
            error("items", AppResponseMessages.DomainValidation.Message037, AppResponseCodes.Messages.DomainValidation.Message037);
            return;
        }

        foreach (var item in c.Items.OrderBy(i => i.Orden))
        {
            var campo = $"items[{item.Orden - 1}]";
            var etiqueta = string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.ItemLabel, item.Orden);
            var esGratuita = TipoAfectacionIgv.EsGratuita(item.TipoAfectacionIgv);
            var soportada = esGratuita
                || (TipoAfectacionIgv.EsOnerosa(item.TipoAfectacionIgv) && item.TipoAfectacionIgv != TipoAfectacionIgv.GravadoIvap);

            if (string.IsNullOrWhiteSpace(item.Descripcion) || item.Descripcion.Length > 500 || item.Descripcion.Any(char.IsControl))
            {
                error($"{campo}.descripcion", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.Message012, (object)(etiqueta)), AppResponseCodes.Messages.DomainTemplates.Message012);
            }

            if (item.Cantidad <= 0)
            {
                error($"{campo}.cantidad", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.Message013, (object)(etiqueta)), AppResponseCodes.Messages.DomainTemplates.Message013);
            }

            if (item.UnidadMedida is null || !UnidadDeMedida().IsMatch(item.UnidadMedida))
            {
                error($"{campo}.unidadMedida", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.Message014, (object)(etiqueta), (object)(item.UnidadMedida)), AppResponseCodes.Messages.DomainTemplates.Message014);
            }

            if (!soportada)
            {
                error($"{campo}.tipoAfectacionIgv", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.Message015, (object)(etiqueta), (object)(item.TipoAfectacionIgv)), AppResponseCodes.Messages.DomainTemplates.Message015);
                continue;
            }

            // ERR-2640 y ERR-2369: en una operación gratuita el valor unitario es 0; en las demás, mayor a 0.
            if (esGratuita ? item.ValorUnitario != 0 : item.ValorUnitario <= 0)
            {
                var (plantilla, codigo) = esGratuita
                    ? (AppResponseMessages.DomainTemplates.FreeItemValue, AppResponseCodes.Messages.DomainTemplates.FreeItemValue)
                    : (AppResponseMessages.DomainTemplates.PositiveItemValue, AppResponseCodes.Messages.DomainTemplates.PositiveItemValue);
                error($"{campo}.valorUnitario", string.Format(System.Globalization.CultureInfo.CurrentCulture, plantilla, etiqueta), codigo);
            }

            if (item.PrecioUnitario <= 0)
            {
                error($"{campo}.precioUnitario", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.Message016, (object)(etiqueta)), AppResponseCodes.Messages.DomainTemplates.Message016);
            }

            decimal[] importes = [item.ValorVenta, item.Igv, item.Icbper, item.Descuento, item.Total];
            if (importes.Any(importe => importe < 0 || decimal.Round(importe, 2) != importe))
            {
                error($"{campo}.importes", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.Message017, (object)(etiqueta)), AppResponseCodes.Messages.DomainTemplates.Message017);
            }

            // ERR-3110: exonerado, inafecto y exportación no llevan IGV.
            if (!TipoAfectacionIgv.EsGravado(item.TipoAfectacionIgv) && item.Igv != 0)
            {
                error($"{campo}.igv", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.Message018, (object)(etiqueta)), AppResponseCodes.Messages.DomainTemplates.Message018);
            }

            // ERR-3103: el IGV del ítem debe corresponder a su base por la tasa.
            if (TipoAfectacionIgv.EsGravado(item.TipoAfectacionIgv)
                && Math.Abs(item.Igv - (item.ValorVenta * item.PorcentajeIgv / 100m)) > ToleranciaSunat)
            {
                error($"{campo}.igv", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.Message019, (object)(etiqueta), (object)(item.Igv), (object)(item.ValorVenta), (object)(item.PorcentajeIgv)), AppResponseCodes.Messages.DomainTemplates.Message019);
            }

            if (!string.IsNullOrWhiteSpace(item.CodigoProductoSunat) && !CodigosProductoSunat.TieneFormatoValido(item.CodigoProductoSunat))
            {
                error($"{campo}.codigoProductoSunat", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.Message020, (object)(etiqueta)), AppResponseCodes.Messages.DomainTemplates.Message020);
            }
        }
    }

    /// <summary>
    /// Valida la información recibida.
    /// </summary>
    /// <param name="c">Valor de entrada 'c'.</param>
    /// <param name="reglas">Valor de entrada 'reglas'.</param>
    /// <param name="error">Valor de entrada 'error'.</param>
    private static void ValidarTotales(Comprobante c, ReglasValidacion reglas, ValidationErrorHandler error)
    {
        var valorVenta = c.TotalGravado + c.TotalExonerado + c.TotalInafecto + c.TotalExportacion;

        if (c.Total < 0)
        {
#pragma warning disable S1192
            error("total", AppResponseMessages.DomainValidation.Message038, AppResponseCodes.Messages.DomainValidation.Message038);
#pragma warning restore S1192
        }

        if (c.TotalGravado > 0 && !reglas.TasasIgv.Contains(c.PorcentajeIgv))
        {
            error("porcentajeIgv", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.Message021, (object)(c.PorcentajeIgv), (object)(string.Join(" o ", reglas.TasasIgv.Select(t => $"{t:0.##}%")))), AppResponseCodes.Messages.DomainTemplates.Message021);
        }

        // ERR-3291: IGV total = base gravada (menos los anticipos gravados) × tasa.
        var baseIgv = c.TotalGravado - c.AnticiposGravado;
        if (Math.Abs(c.TotalIgv - (baseIgv * c.PorcentajeIgv / 100m)) > ToleranciaSunat)
        {
            error("totalIgv", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.Message022, (object)(c.TotalIgv), (object)(baseIgv), (object)(c.PorcentajeIgv)), AppResponseCodes.Messages.DomainTemplates.Message022);
        }

        // ERR-3294: total de tributos = IGV + ICBPER.
        if (Math.Abs(c.TotalImpuestos - (c.TotalIgv + c.TotalIcbper)) > ToleranciaSunat)
        {
            error("totalImpuestos", AppResponseMessages.DomainValidation.Message039, AppResponseCodes.Messages.DomainValidation.Message039);
        }

        // ERR-3280: importe total = valor de venta + tributos (menos los anticipos, si los hay).
        if (c.TotalAnticipos > 0)
        {
            // ERR-3279: el precio de venta lleva el IGV de la base completa; los anticipos se restan después.
            var precioVenta = valorVenta + c.TotalIcbper + (c.TotalGravado * c.PorcentajeIgv / 100m);
            if (Math.Abs(c.TotalPrecioVenta - precioVenta) > ToleranciaSunat)
            {
                error("total", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.Message023, (object)(c.TotalPrecioVenta), (object)(precioVenta)), AppResponseCodes.Messages.DomainTemplates.Message023);
            }

            if (Math.Abs(c.Total - (c.TotalPrecioVenta - c.TotalAnticipos)) > ToleranciaSunat)
            {
                error("total", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.Message024, (object)(c.Total), (object)(c.TotalPrecioVenta), (object)(c.TotalAnticipos)), AppResponseCodes.Messages.DomainTemplates.Message024);
            }
        }
        else
        {
            if (Math.Abs(c.Total - (valorVenta + c.TotalImpuestos)) > ToleranciaSunat)
            {
                error("total", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.Message025, (object)(c.Total), (object)(valorVenta), (object)(c.TotalImpuestos)), AppResponseCodes.Messages.DomainTemplates.Message025);
            }
        }

        // ERR-3277 y similares: las bases del comprobante salen de la suma de los ítems, menos el descuento global.
        var sumaItems = c.Items.Where(i => TipoAfectacionIgv.EsOnerosa(i.TipoAfectacionIgv)).Sum(i => i.ValorVenta);
        if (Math.Abs(sumaItems - c.DescuentoGlobal - valorVenta) > ToleranciaSunat)
        {
            error("totales", string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.DomainTemplates.Message026, (object)(sumaItems), (object)(c.DescuentoGlobal), (object)(valorVenta)), AppResponseCodes.Messages.DomainTemplates.Message026);
        }
    }

    /// <summary>
    /// Valida la información recibida.
    /// </summary>
    /// <param name="c">Valor de entrada 'c'.</param>
    /// <param name="error">Valor de entrada 'error'.</param>
    private static void ValidarFormaDePago(Comprobante c, ValidationErrorHandler error)
    {
        // La forma de pago solo aplica a la factura (ERR-3244); la boleta no la lleva.
        if (c.TipoDocumento != TipoDocumento.Factura)
        {
            return;
        }

        var cuotas = c.Cuotas.OrderBy(q => q.Numero).ToList();

        if (c.FormaPago == FormaPago.Contado)
        {
            if (cuotas.Count > 0)
            {
                error(Coutas, AppResponseMessages.DomainValidation.Message040, AppResponseCodes.Messages.DomainValidation.Message040);
            }

            return;
        }

        // ERR-3249: al crédito debe haber al menos una cuota.
        if (cuotas.Count == 0)
        {
            error(Coutas, AppResponseMessages.DomainValidation.Message041, AppResponseCodes.Messages.DomainValidation.Message041);
            return;
        }

        if (!cuotas.Select(q => q.Numero).SequenceEqual(Enumerable.Range(1, cuotas.Count)))
        {
            error(Coutas, AppResponseMessages.DomainValidation.Message042, AppResponseCodes.Messages.DomainValidation.Message042);
        }

        if (cuotas.Any(q => q.Monto <= 0 || decimal.Round(q.Monto, 2) != q.Monto))
        {
            error(Coutas, AppResponseMessages.DomainValidation.Message043, AppResponseCodes.Messages.DomainValidation.Message043);
        }

        // ERR-3265 y ERR-3266: lo pendiente de pago no puede superar el importe total; además, el monto neto
        // pendiente descuenta la detracción y la retención (las paga el cliente al Estado, no al emisor).
        var neto = Calculo.OperacionesTributarias.NetoPendiente(c);
        if (cuotas.Sum(q => q.Monto) > neto)
        {
            var (plantilla, codigo) = neto == c.Total
                ? (AppResponseMessages.DomainTemplates.InstallmentsAboveTotal, AppResponseCodes.Messages.DomainTemplates.InstallmentsAboveTotal)
                : (AppResponseMessages.DomainTemplates.InstallmentsAboveNet, AppResponseCodes.Messages.DomainTemplates.InstallmentsAboveNet);
            error(Coutas, string.Format(System.Globalization.CultureInfo.CurrentCulture, plantilla, cuotas.Sum(q => q.Monto), neto), codigo);
        }

        // ERR-3267: cada cuota vence después de la fecha de emisión.
        var emision = DateOnly.FromDateTime(c.FechaEmision);
        if (cuotas.Any(q => q.FechaVencimiento <= emision))
        {
            error(Coutas, AppResponseMessages.DomainValidation.Message044, AppResponseCodes.Messages.DomainValidation.Message044);
        }
    }

    /// <summary>
    /// Valida la información recibida.
    /// </summary>
    /// <param name="c">Valor de entrada 'c'.</param>
    /// <param name="error">Valor de entrada 'error'.</param>
#pragma warning disable S3776
    private static void ValidarNota(Comprobante c, ValidationErrorHandler error)
#pragma warning restore S3776
    {
        if (!TipoDocumento.EsNota(c.TipoDocumento))
        {
            return;
        }

        if (c.DocumentoModificadoId is null
            || c.DocModificadoTipo is not (TipoDocumento.Factura or TipoDocumento.Boleta)
            || string.IsNullOrWhiteSpace(c.DocModificadoSerie)
            || c.DocModificadoNumero is not > 0)
        {
            error("documentoModificado", AppResponseMessages.DomainValidation.Message045, AppResponseCodes.Messages.DomainValidation.Message045);
        }

        if (string.IsNullOrWhiteSpace(c.MotivoCodigo))
        {
#pragma warning disable S1192
            error("motivo.codigo", AppResponseMessages.DomainValidation.Message046, AppResponseCodes.Messages.DomainValidation.Message046);
#pragma warning restore S1192
        }

        if (string.IsNullOrWhiteSpace(c.MotivoDescripcion)
            || c.MotivoDescripcion.Length > 500
            || c.MotivoDescripcion.Any(char.IsControl))
        {
            error("motivo.sustento", AppResponseMessages.DomainValidation.Message047, AppResponseCodes.Messages.DomainValidation.Message047);
        }

        if (c.TipoDocumento == TipoDocumento.NotaCredito
            && c.MotivoCodigo is not null
            && !MotivosNotaCredito.Contains(c.MotivoCodigo))
        {
            error("motivo.codigo", AppResponseMessages.DomainValidation.Message048, AppResponseCodes.Messages.DomainValidation.Message048);
        }

        if (c.TipoDocumento == TipoDocumento.NotaDebito)
        {
            if (c.MotivoCodigo is not null && !MotivosNotaDebito.Contains(c.MotivoCodigo))
            {
                error("motivo.codigo", AppResponseMessages.DomainValidation.Message049, AppResponseCodes.Messages.DomainValidation.Message049);
            }

            if (c.MotivoCodigo == MotivoNotaDebito.Penalidades && c.TotalInafecto <= 0)
            {
                error("motivo.codigo", AppResponseMessages.DomainValidation.Message050, AppResponseCodes.Messages.DomainValidation.Message050);
            }
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [GeneratedRegex("^F[A-Z0-9]{3}$")]
    private static partial Regex SerieFactura();

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [GeneratedRegex("^B[A-Z0-9]{3}$")]
    private static partial Regex SerieBoleta();

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [GeneratedRegex("^[FB][A-Z0-9]{3}$")]
    private static partial Regex SerieNota();

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [GeneratedRegex("^[A-Z0-9]{2,3}$")]
    private static partial Regex UnidadDeMedida();
}