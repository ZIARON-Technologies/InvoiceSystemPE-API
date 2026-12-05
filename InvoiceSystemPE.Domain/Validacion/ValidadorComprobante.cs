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
        void Error(string campo, string mensaje)
        {
            errores.Add(new ErrorValidacion(campo, mensaje));
        }
        if (comprobante.TipoDocumento is not (TipoDocumento.Factura or TipoDocumento.Boleta or TipoDocumento.NotaCredito or TipoDocumento.NotaDebito))
        {
            Error("tipoDocumento", $"No se admite el tipo de comprobante '{comprobante.TipoDocumento}'.");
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
            errores.Add(new ErrorValidacion("tipoOperacion", $"El tipo de operación '{comprobante.TipoOperacion}' no existe o no está vigente en el catálogo 51 de SUNAT."));
        }

        if (!string.IsNullOrWhiteSpace(comprobante.DetraccionCodigo)
            && !await catalogos.EsValidoAsync(CatalogoDetraccion, comprobante.DetraccionCodigo, fecha, cancellationToken))
        {
            errores.Add(new ErrorValidacion("detraccion.codigo", "Elige un bien o servicio sujeto a detracción del catálogo 54 de SUNAT."));
        }

        if (!string.IsNullOrWhiteSpace(comprobante.DetraccionMedioPago)
            && !await catalogos.EsValidoAsync(CatalogoMedioPago, comprobante.DetraccionMedioPago, fecha, cancellationToken))
        {
            errores.Add(new ErrorValidacion("detraccion.medioPago", "Elige un medio de pago del catálogo 59 de SUNAT."));
        }

        foreach (var item in comprobante.Items.OrderBy(i => i.Orden))
        {
            var campo = $"items[{item.Orden}]";

            if (!await catalogos.EsValidoAsync(TipoAfectacionIgv.Catalogo, item.TipoAfectacionIgv, fecha, cancellationToken))
            {
                errores.Add(new ErrorValidacion($"{campo}.tipoAfectacionIgv", $"Ítem {item.Orden}: el tipo de afectación del IGV '{item.TipoAfectacionIgv}' no existe o no está vigente en el catálogo 07 de SUNAT."));
            }

            if (!string.IsNullOrWhiteSpace(item.CodigoProductoSunat) && !await productos.EsValidoAsync(item.CodigoProductoSunat, cancellationToken))
            {
                errores.Add(new ErrorValidacion($"{campo}.codigoProductoSunat", $"Ítem {item.Orden}: el código de producto SUNAT '{item.CodigoProductoSunat}' no es válido. Debe tener 8 dígitos, existir en el catálogo 25 y no ser un código general; si no lo conoce, déjelo vacío."));
            }
        }

        return errores;
    }

    /// <summary>
    /// Valida la información recibida.
    /// </summary>
    /// <param name="empresa">Valor de entrada 'empresa'.</param>
    /// <param name="error">Valor de entrada 'error'.</param>
    private static void ValidarEmisor(Empresa empresa, Action<string, string> error)
    {
        if (!Ruc.EsValido(empresa.Ruc))
        {
            error("emisor.ruc", $"El RUC del emisor '{empresa.Ruc}' no es válido.");
        }

        if (string.IsNullOrWhiteSpace(empresa.RazonSocial))
        {
            error("emisor.razonSocial", "Falta la razón social del emisor.");
        }

        if (string.IsNullOrWhiteSpace(empresa.Direccion))
        {
            error("emisor.direccion", "Falta la dirección del domicilio fiscal del emisor.");
        }

        if (empresa.Ubigeo is not { Length: 6 } || !empresa.Ubigeo.All(char.IsAsciiDigit))
        {
            error("emisor.ubigeo", "El ubigeo del emisor debe tener 6 dígitos.");
        }

        if (empresa.CodigoEstablecimiento is not { Length: 4 } || !empresa.CodigoEstablecimiento.All(char.IsAsciiDigit))
        {
            error("emisor.codigoEstablecimiento", "El código de establecimiento del emisor debe tener 4 dígitos (0000 para el domicilio fiscal).");
        }
    }

    /// <summary>
    /// Valida la información recibida.
    /// </summary>
    /// <param name="c">Valor de entrada 'c'.</param>
    /// <param name="error">Valor de entrada 'error'.</param>
    private static void ValidarCabecera(Comprobante c, Action<string, string> error)
    {
        var esFactura = c.TipoDocumento == TipoDocumento.Factura;
        var esNota = TipoDocumento.EsNota(c.TipoDocumento);

        var (formatoSerie, reglaSerie) = (SerieBoleta(), "la de una boleta empieza con B y tiene 4 caracteres (por ejemplo B001)");
        if (esNota)
        {
            (formatoSerie, reglaSerie) = (SerieNota(), "la de una nota empieza con F o B y tiene 4 caracteres (por ejemplo F001)");
        }
        else if (esFactura)
        {
            (formatoSerie, reglaSerie) = (SerieFactura(), "la de una factura empieza con F y tiene 4 caracteres (por ejemplo F001)");
        }

        if (c.Serie is null || !formatoSerie.IsMatch(c.Serie))
        {
            error("serie", $"La serie '{c.Serie}' no es válida: {reglaSerie}.");
        }

        if (c.Numero is < 1 or > NumeroMaximo)
        {
            error("numero", "El número del comprobante debe estar entre 1 y 99999999.");
        }

        if (c.FechaEmision == default)
        {
            error("fechaEmision", "Falta la fecha de emisión.");
        }

        if (!Moneda.Soportadas.ContainsKey(c.Moneda))
        {
            error("moneda", $"La moneda '{c.Moneda}' no está soportada. Use {string.Join(", ", Moneda.Soportadas.Keys)}.");
        }

        if (string.IsNullOrWhiteSpace(c.MontoEnLetras) || c.MontoEnLetras.Length > 200)
        {
            error("montoEnLetras", "Falta el importe total en letras o supera los 200 caracteres.");
        }
    }

    /// <summary>
    /// Valida la información recibida.
    /// </summary>
    /// <param name="c">Valor de entrada 'c'.</param>
    /// <param name="reglas">Valor de entrada 'reglas'.</param>
    /// <param name="error">Valor de entrada 'error'.</param>
#pragma warning disable S3776
    private static void ValidarCliente(Comprobante c, ReglasValidacion reglas, Action<string, string> error)
#pragma warning restore S3776
    {
        var tipo = c.ClienteTipoDocumento;
        var numero = c.ClienteNumeroDocumento ?? string.Empty;
        var nombre = c.ClienteNombre?.Trim() ?? string.Empty;
        var sinIdentificar = tipo == TipoDocumentoIdentidad.SinDocumento;

        if (nombre.Length is < 3 or > 1500 || nombre.Any(char.IsControl))
        {
            error("cliente.nombre", "El nombre o razón social del cliente debe tener entre 3 y 1500 caracteres, sin saltos de línea.");
        }

        if (c.TipoDocumento == TipoDocumento.Factura)
        {
            // ERR-2800: en una venta interna, la factura solo se emite a un cliente con RUC; en una exportación, a un
            // cliente del exterior (sin RUC peruano).
            if (TipoOperacion.EsExportacion(c.TipoOperacion))
            {
                if (tipo is TipoDocumentoIdentidad.Ruc or TipoDocumentoIdentidad.Dni)
                {
                    error("cliente.tipoDocumento", "En una exportación el cliente es del exterior: identifícalo con su documento tributario del país de origen, carné de extranjería o pasaporte.");
                    return;
                }
            }
            else
            {
                if (tipo != TipoDocumentoIdentidad.Ruc)
                {
                    error("cliente.tipoDocumento", "Una factura solo se puede emitir a un cliente con RUC. Para otros documentos emita una boleta.");
                    return;
                }
            }
        }
        else
        {
            if (sinIdentificar && c.Total > reglas.MontoBoletaRequiereCliente)
            {
                error("cliente.tipoDocumento", $"Una boleta por más de {reglas.MontoBoletaRequiereCliente:0.00} debe identificar al cliente con su documento y su nombre.");
                return;
            }
        }
        switch (tipo)
        {
            case TipoDocumentoIdentidad.Ruc when !Ruc.EsValido(numero):
                error("cliente.numeroDocumento", $"El RUC del cliente '{numero}' no es válido.");
                break;
            case TipoDocumentoIdentidad.Dni when numero.Length != 8 || !numero.All(char.IsAsciiDigit):
                error("cliente.numeroDocumento", "El DNI del cliente debe tener 8 dígitos.");
                break;
            case TipoDocumentoIdentidad.SinDocumento:
                break;
            case TipoDocumentoIdentidad.Ruc or TipoDocumentoIdentidad.Dni:
                break;
            default:
                if (numero.Length is < 1 or > 15 || numero.Any(char.IsWhiteSpace))
                {
                    error("cliente.numeroDocumento", "El número de documento del cliente debe tener entre 1 y 15 caracteres, sin espacios.");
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
    private static void ValidarItems(Comprobante c, Action<string, string> error)
#pragma warning restore S3776
    {
        if (c.Items.Count == 0)
        {
            error("items", "El comprobante debe tener al menos un ítem.");
            return;
        }

        foreach (var item in c.Items.OrderBy(i => i.Orden))
        {
            var campo = $"items[{item.Orden}]";
            var etiqueta = $"Ítem {item.Orden}";
            var esGratuita = TipoAfectacionIgv.EsGratuita(item.TipoAfectacionIgv);
            var soportada = esGratuita
                || (TipoAfectacionIgv.EsOnerosa(item.TipoAfectacionIgv) && item.TipoAfectacionIgv != TipoAfectacionIgv.GravadoIvap);

            if (string.IsNullOrWhiteSpace(item.Descripcion) || item.Descripcion.Length > 500 || item.Descripcion.Any(char.IsControl))
            {
                error($"{campo}.descripcion", $"{etiqueta}: la descripción es obligatoria, de hasta 500 caracteres y sin saltos de línea.");
            }

            if (item.Cantidad <= 0)
            {
                error($"{campo}.cantidad", $"{etiqueta}: la cantidad debe ser mayor a cero.");
            }

            if (item.UnidadMedida is null || !UnidadDeMedida().IsMatch(item.UnidadMedida))
            {
                error($"{campo}.unidadMedida", $"{etiqueta}: la unidad de medida '{item.UnidadMedida}' no es válida (por ejemplo NIU para unidades o ZZ para servicios).");
            }

            if (!soportada)
            {
                error($"{campo}.tipoAfectacionIgv", $"{etiqueta}: el tipo de afectación del IGV '{item.TipoAfectacionIgv}' no está soportado.");
                continue;
            }

            // ERR-2640 y ERR-2369: en una operación gratuita el valor unitario es 0; en las demás, mayor a 0.
            if (esGratuita ? item.ValorUnitario != 0 : item.ValorUnitario <= 0)
            {
                error($"{campo}.valorUnitario", esGratuita
                    ? $"{etiqueta}: en una operación gratuita el valor unitario debe ser 0 (el valor referencial va en el precio)."
                    : $"{etiqueta}: el valor unitario debe ser mayor a cero.");
            }

            if (item.PrecioUnitario <= 0)
            {
                error($"{campo}.precioUnitario", $"{etiqueta}: el precio unitario debe ser mayor a cero.");
            }

            decimal[] importes = [item.ValorVenta, item.Igv, item.Icbper, item.Descuento, item.Total];
            if (importes.Any(importe => importe < 0 || decimal.Round(importe, 2) != importe))
            {
                error($"{campo}.importes", $"{etiqueta}: los importes no pueden ser negativos ni tener más de 2 decimales.");
            }

            // ERR-3110: exonerado, inafecto y exportación no llevan IGV.
            if (!TipoAfectacionIgv.EsGravado(item.TipoAfectacionIgv) && item.Igv != 0)
            {
                error($"{campo}.igv", $"{etiqueta}: una operación exonerada o inafecta no lleva IGV.");
            }

            // ERR-3103: el IGV del ítem debe corresponder a su base por la tasa.
            if (TipoAfectacionIgv.EsGravado(item.TipoAfectacionIgv)
                && Math.Abs(item.Igv - (item.ValorVenta * item.PorcentajeIgv / 100m)) > ToleranciaSunat)
            {
                error($"{campo}.igv", $"{etiqueta}: el IGV ({item.Igv:0.00}) no corresponde a su valor de venta ({item.ValorVenta:0.00}) con la tasa de {item.PorcentajeIgv:0.##}%.");
            }

            if (!string.IsNullOrWhiteSpace(item.CodigoProductoSunat) && !CodigosProductoSunat.TieneFormatoValido(item.CodigoProductoSunat))
            {
                error($"{campo}.codigoProductoSunat", $"{etiqueta}: el código de producto SUNAT debe tener 8 dígitos y no ser un código general (terminado en 0000).");
            }
        }
    }

    /// <summary>
    /// Valida la información recibida.
    /// </summary>
    /// <param name="c">Valor de entrada 'c'.</param>
    /// <param name="reglas">Valor de entrada 'reglas'.</param>
    /// <param name="error">Valor de entrada 'error'.</param>
    private static void ValidarTotales(Comprobante c, ReglasValidacion reglas, Action<string, string> error)
    {
        var valorVenta = c.TotalGravado + c.TotalExonerado + c.TotalInafecto + c.TotalExportacion;

        if (c.Total < 0)
        {
#pragma warning disable S1192
            error("total", "El importe total no puede ser negativo.");
#pragma warning restore S1192
        }

        if (c.TotalGravado > 0 && !reglas.TasasIgv.Contains(c.PorcentajeIgv))
        {
            error("porcentajeIgv", $"La tasa del IGV ({c.PorcentajeIgv:0.##}%) no es una de las que acepta SUNAT: {string.Join(" o ", reglas.TasasIgv.Select(t => $"{t:0.##}%"))}.");
        }

        // ERR-3291: IGV total = base gravada (menos los anticipos gravados) × tasa.
        var baseIgv = c.TotalGravado - c.AnticiposGravado;
        if (Math.Abs(c.TotalIgv - (baseIgv * c.PorcentajeIgv / 100m)) > ToleranciaSunat)
        {
            error("totalIgv", $"El IGV total ({c.TotalIgv:0.00}) no corresponde a la base gravada ({baseIgv:0.00}) con la tasa de {c.PorcentajeIgv:0.##}%.");
        }

        // ERR-3294: total de tributos = IGV + ICBPER.
        if (Math.Abs(c.TotalImpuestos - (c.TotalIgv + c.TotalIcbper)) > ToleranciaSunat)
        {
            error("totalImpuestos", "El total de impuestos no coincide con la suma del IGV y el impuesto a las bolsas plásticas.");
        }

        // ERR-3280: importe total = valor de venta + tributos (menos los anticipos, si los hay).
        if (c.TotalAnticipos > 0)
        {
            // ERR-3279: el precio de venta lleva el IGV de la base completa; los anticipos se restan después.
            var precioVenta = valorVenta + c.TotalIcbper + (c.TotalGravado * c.PorcentajeIgv / 100m);
            if (Math.Abs(c.TotalPrecioVenta - precioVenta) > ToleranciaSunat)
            {
                error("total", $"El precio de venta ({c.TotalPrecioVenta:0.00}) no coincide con el valor de venta más el IGV ({precioVenta:0.00}).");
            }

            if (Math.Abs(c.Total - (c.TotalPrecioVenta - c.TotalAnticipos)) > ToleranciaSunat)
            {
                error("total", $"El importe total ({c.Total:0.00}) no coincide con el precio de venta ({c.TotalPrecioVenta:0.00}) menos los anticipos ({c.TotalAnticipos:0.00}).");
            }
        }
        else
        {
            if (Math.Abs(c.Total - (valorVenta + c.TotalImpuestos)) > ToleranciaSunat)
            {
                error("total", $"El importe total ({c.Total:0.00}) no coincide con el valor de venta ({valorVenta:0.00}) más los impuestos ({c.TotalImpuestos:0.00}).");
            }
        }

        // ERR-3277 y similares: las bases del comprobante salen de la suma de los ítems, menos el descuento global.
        var sumaItems = c.Items.Where(i => TipoAfectacionIgv.EsOnerosa(i.TipoAfectacionIgv)).Sum(i => i.ValorVenta);
        if (Math.Abs(sumaItems - c.DescuentoGlobal - valorVenta) > ToleranciaSunat)
        {
            error("totales", $"La suma del valor de venta de los ítems ({sumaItems:0.00}) menos el descuento global ({c.DescuentoGlobal:0.00}) no coincide con el total del comprobante ({valorVenta:0.00}).");
        }
    }

    /// <summary>
    /// Valida la información recibida.
    /// </summary>
    /// <param name="c">Valor de entrada 'c'.</param>
    /// <param name="error">Valor de entrada 'error'.</param>
    private static void ValidarFormaDePago(Comprobante c, Action<string, string> error)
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
                error(Coutas, "Una factura al contado no lleva cuotas.");
            }

            return;
        }

        // ERR-3249: al crédito debe haber al menos una cuota.
        if (cuotas.Count == 0)
        {
            error(Coutas, "Una factura al crédito debe tener al menos una cuota.");
            return;
        }

        if (!cuotas.Select(q => q.Numero).SequenceEqual(Enumerable.Range(1, cuotas.Count)))
        {
            error(Coutas, "Las cuotas deben numerarse de forma consecutiva desde 1.");
        }

        if (cuotas.Any(q => q.Monto <= 0 || decimal.Round(q.Monto, 2) != q.Monto))
        {
            error(Coutas, "El monto de cada cuota debe ser mayor a cero y tener hasta 2 decimales.");
        }

        // ERR-3265 y ERR-3266: lo pendiente de pago no puede superar el importe total; además, el monto neto
        // pendiente descuenta la detracción y la retención (las paga el cliente al Estado, no al emisor).
        var neto = Calculo.OperacionesTributarias.NetoPendiente(c);
        if (cuotas.Sum(q => q.Monto) > neto)
        {
            error(Coutas, neto == c.Total
                ? $"La suma de las cuotas ({cuotas.Sum(q => q.Monto):0.00}) supera el importe total ({c.Total:0.00})."
                : $"La suma de las cuotas ({cuotas.Sum(q => q.Monto):0.00}) supera el monto neto pendiente de pago ({neto:0.00}), que descuenta la detracción y la retención.");
        }

        // ERR-3267: cada cuota vence después de la fecha de emisión.
        var emision = DateOnly.FromDateTime(c.FechaEmision);
        if (cuotas.Any(q => q.FechaVencimiento <= emision))
        {
            error(Coutas, "La fecha de vencimiento de cada cuota debe ser posterior a la fecha de emisión.");
        }
    }

    /// <summary>
    /// Valida la información recibida.
    /// </summary>
    /// <param name="c">Valor de entrada 'c'.</param>
    /// <param name="error">Valor de entrada 'error'.</param>
#pragma warning disable S3776
    private static void ValidarNota(Comprobante c, Action<string, string> error)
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
            error("documentoModificado", "Una nota debe indicar una factura electrónica o boleta electrónica válida que modifica.");
        }

        if (string.IsNullOrWhiteSpace(c.MotivoCodigo))
        {
#pragma warning disable S1192
            error("motivo.codigo", "Elige el motivo de la nota.");
#pragma warning restore S1192
        }

        if (string.IsNullOrWhiteSpace(c.MotivoDescripcion)
            || c.MotivoDescripcion.Length > 500
            || c.MotivoDescripcion.Any(char.IsControl))
        {
            error("motivo.sustento", "El sustento debe tener entre 1 y 500 caracteres, sin saltos de línea.");
        }

        if (c.TipoDocumento == TipoDocumento.NotaCredito
            && c.MotivoCodigo is not null
            && !MotivosNotaCredito.Contains(c.MotivoCodigo))
        {
            error("motivo.codigo", "El motivo de la nota de crédito no es válido.");
        }

        if (c.TipoDocumento == TipoDocumento.NotaDebito)
        {
            if (c.MotivoCodigo is not null && !MotivosNotaDebito.Contains(c.MotivoCodigo))
            {
                error("motivo.codigo", "El motivo de la nota de débito no es válido.");
            }

            if (c.MotivoCodigo == MotivoNotaDebito.Penalidades && c.TotalInafecto <= 0)
            {
                error("motivo.codigo", "El motivo 13 (penalidades) solo se admite para operaciones inafectas desde 2027.");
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