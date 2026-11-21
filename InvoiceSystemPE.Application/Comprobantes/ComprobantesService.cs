using System.Globalization;
using System.Text.Json;

using InvoiceSystemPE.Application.Clientes;
using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Application.Suscripciones;
using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Calculo;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Sunat;
using InvoiceSystemPE.Domain.Validacion;

using Microsoft.Extensions.Logging;

namespace InvoiceSystemPE.Application.Comprobantes;

/// <summary>
/// Emisión y consulta de comprobantes electrónicos de la empresa activa.
/// </summary>
public interface IComprobantesService
{
    /// <summary>
    /// Emite una factura, boleta o nota: calcula los totales, valida contra las reglas de SUNAT, toma el siguiente número
    /// de la serie (sin saltos ni duplicados), genera y firma el XML y, si se pide, lo envía a SUNAT en el momento.
    /// Si SUNAT no responde, el comprobante queda emitido y el Worker lo reenvía.
    /// </summary>
    /// <param name="empresaId">Empresa activa.</param>
    /// <param name="datos">Datos de la venta.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>El comprobante con su estado en SUNAT, o los errores de validación por campo.</returns>
    Task<Resultado<ComprobanteDetalle>> EmitirAsync(int empresaId, DatosEmision datos, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lista paginada, del más reciente al más antiguo.
    /// </summary>
    /// <param name="filtro">Valor de entrada 'filtro'.</param>
    /// <param name="pagina">Valor de entrada 'pagina'.</param>
    /// <param name="tamano">Valor de entrada 'tamano'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Pagina<ComprobanteResumen>> BuscarAsync(FiltroLista filtro, int pagina, int tamano, CancellationToken cancellationToken = default);

    /// <summary>
    /// Detalle con ítems, cuotas y estado en SUNAT.
    /// </summary>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Resultado<ComprobanteDetalle>> ObtenerAsync(Guid idPublico, CancellationToken cancellationToken = default);

    /// <summary>
    /// Notas de crédito y débito emitidas para el comprobante indicado.
    /// </summary>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Resultado<IReadOnlyList<NotaResumen>>> ListarNotasAsync(Guid idPublico, CancellationToken cancellationToken = default);

    /// <summary>
    /// Vuelve a enviar a SUNAT un comprobante que quedó con error de envío (por ejemplo, tras corregir el usuario SOL).
    /// Un comprobante aceptado o rechazado no se reenvía: SUNAT ya lo registró.
    /// </summary>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Resultado<ComprobanteDetalle>> ReenviarAsync(Guid idPublico, CancellationToken cancellationToken = default);

    /// <summary>
    /// XML firmado tal como se envió a SUNAT.
    /// </summary>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Resultado<ArchivoDescarga>> DescargarXmlAsync(Guid idPublico, CancellationToken cancellationToken = default);

    /// <summary>
    /// Constancia de recepción (CDR) de SUNAT, en el ZIP que devolvió.
    /// </summary>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Resultado<ArchivoDescarga>> DescargarCdrAsync(Guid idPublico, CancellationToken cancellationToken = default);

    /// <summary>
    /// Representación impresa A4 o ticket de 80 mm.
    /// </summary>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="formato">Valor de entrada 'formato'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Resultado<ArchivoDescarga>> GenerarPdfAsync(Guid idPublico, FormatoPdfComprobante formato, CancellationToken cancellationToken = default);

    /// <summary>
    /// Facturas de anticipo del cliente que todavía se pueden descontar.
    /// </summary>
    /// <param name="clienteNumeroDocumento">Documento del cliente.</param>
    /// <param name="moneda">Moneda de la factura final.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Anticipos disponibles.</returns>
    Task<IReadOnlyList<AnticipoDisponible>> ListarAnticiposAsync(string clienteNumeroDocumento, string moneda, CancellationToken cancellationToken = default);
}

/// <inheritdoc />
public sealed class ComprobantesService(
    IRepositorioComprobantes comprobantes,
    IRepositorioSeries series,
    IRepositorioEmpresas empresas,
    IRepositorioClientes clientes,
    ICatalogosSunat catalogos,
    IProductosSunat productosSunat,
    ICredencialesSunat credenciales,
    IGeneradorXml generador,
    IGeneradorPdfComprobante generadorPdf,
    IAlmacenamientoArchivos almacenamiento,
    IEnvioComprobantes envio,
    ISuscripcionesService suscripciones,
    OpcionesEmision opciones,
    TimeProvider reloj,
    ILogger<ComprobantesService> logger) : IComprobantesService
{

    /// <summary>
    /// Define el valor constante TamanoMaximo.
    /// </summary>
    private const int TamanoMaximo = 100;

    /// <summary>
    /// Define el valor constante NoEncontrado.
    /// </summary>
    private const string NoEncontrado = "No encontramos el comprobante.";

    /// <summary>
    /// Nombre que usa la boleta cuando el cliente no se identifica (montos bajos).
    /// </summary>
    public const string ClienteVarios = "CLIENTES VARIOS";

    /// <summary>
    /// Almacena el estado asociado a Json.
    /// </summary>
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <inheritdoc />
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<Resultado<ComprobanteDetalle>> EmitirAsync(int empresaId, DatosEmision datos, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(datos);
        var permitido = await suscripciones.PuedeEmitirAsync(empresaId, cancellationToken);
        if (!permitido.Exito)
        {
            return Resultado<ComprobanteDetalle>.Prohibido(permitido.Mensaje);
        }

        // Idempotencia: el mismo pedido repetido devuelve el comprobante que ya se creó.
        var clave = Texto.Limpiar(datos.ClaveIdempotencia);
        if (clave is { Length: > 80 })
        {
            return Resultado<ComprobanteDetalle>.Invalido("claveIdempotencia", "Máximo 80 caracteres.");
        }

        if (clave is not null && await comprobantes.ObtenerPorClaveIdempotenciaAsync(clave, cancellationToken) is { } repetido)
        {
            return Resultado<ComprobanteDetalle>.Ok(Detalle(repetido));
        }

        var empresa = await empresas.ObtenerAsync(empresaId, cancellationToken);
        if (empresa is null)
        {
            return Resultado<ComprobanteDetalle>.NoEncontrado("No encontramos la empresa activa.");
        }

        // 1. Datos de entrada: tipo, serie, cliente e ítems.
        var errores = new Dictionary<string, string>();
        var (serie, comprobante, lineas) = await PrepararAsync(empresa, datos, clave, errores, cancellationToken);
        if (errores.Count > 0 || serie is null || comprobante is null)
        {
            return Resultado<ComprobanteDetalle>.Invalido(errores);
        }

        // 2. Cálculo de totales (como lo valida SUNAT).
        try
        {
            ComprobanteCalculado.Aplicar(comprobante, lineas, new ParametrosCalculo(
                opciones.PorcentajeIgv, opciones.IcbperPorBolsa, datos.DescuentoGlobalPorcentaje));
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or InvalidOperationException)
        {
            return Resultado<ComprobanteDetalle>.Invalido("items", ex.Message);
        }

        // Operaciones tributarias de la factura: anticipos, detracción, percepción y retención del IGV.
        OperacionesTributarias.AplicarAnticipos(comprobante);
        if (comprobante.TipoDocumento == TipoDocumento.Factura)
        {
            if (datos.Detraccion is { } detraccion)
            {
                OperacionesTributarias.AplicarDetraccion(comprobante, Texto.Limpiar(detraccion.Codigo), detraccion.Porcentaje,
                    Texto.Limpiar(detraccion.Cuenta) ?? empresa.CuentaDetracciones, Texto.Limpiar(detraccion.MedioPago) ?? "001");
            }

            if (datos.Percepcion is { } percepcion)
            {
                OperacionesTributarias.AplicarPercepcion(comprobante, Texto.Limpiar(percepcion.Codigo));
            }

            if (datos.RetencionIgv)
            {
                OperacionesTributarias.AplicarRetencion(comprobante);
            }
        }

        if (comprobante.DocumentoModificado is { } documentoModificado)
        {
            var errorNota = ValidarImportesNota(comprobante, documentoModificado);
            if (errorNota is not null)
            {
                return Resultado<ComprobanteDetalle>.Invalido("items", errorNota);
            }
        }

        AgregarCuotas(comprobante, datos);

        // 3. Reglas de SUNAT (se valida con el número que tomaría; el definitivo se asigna al guardar).
        comprobante.Numero = serie.UltimoNumero + 1;
        var reglas = new ReglasValidacion(opciones.MontoBoletaRequiereCliente);
        var problemas = ValidadorComprobante.Validar(comprobante, empresa, reglas).ToList();
        problemas.AddRange(await ValidadorComprobante.ValidarCatalogosAsync(comprobante, catalogos, productosSunat, cancellationToken));
        if (problemas.Count > 0)
        {
            return Resultado<ComprobanteDetalle>.Invalido(problemas
                .GroupBy(p => p.Campo)
                .ToDictionary(g => g.Key, g => g.First().Mensaje));
        }

        // 4. Certificado: sin él no se puede firmar, y no se gasta un número.
        var acceso = await credenciales.ObtenerAsync(empresa, cancellationToken);
        if (acceso is null)
        {
            return Resultado<ComprobanteDetalle>.Conflicto("Falta configurar el certificado digital y el usuario SOL de la empresa para emitir.");
        }

        // 5. Número, XML firmado y guardado, todo en una transacción: si algo falla, el número no se pierde.
        DocumentoFirmado documento;
        await using (var transaccion = await comprobantes.IniciarTransaccionAsync(cancellationToken))
        {
            comprobante.Numero = await series.TomarSiguienteNumeroAsync(serie.Id, cancellationToken);
            documento = generador.GenerarFirmado(comprobante, empresa, acceso.Certificado);
            comprobante.CodigoHash = documento.Hash;
            comprobante.RutaXml = ArchivosComprobante.RutaXml(comprobante, empresa.Ruc);
            comprobante.Estado = EstadoComprobante.PendienteEnvio;
            comprobantes.Agregar(comprobante);
            await comprobantes.GuardarCambiosAsync(cancellationToken);
            await transaccion.ConfirmarAsync(cancellationToken);
        }

        // 6. El archivo se guarda después de confirmar (si falla, el envío lo vuelve a generar idéntico).
        try
        {
            await almacenamiento.GuardarAsync(comprobante.RutaXml, documento.Xml, cancellationToken);
        }
        catch (IOException ex)
        {
            logger.LogError(ex, "No se pudo guardar el XML de {Archivo}; se generará de nuevo al enviarlo.", documento.NombreArchivo);
        }

        // 7. Envío inmediato (si SUNAT no responde, queda para el Worker).
        if (datos.EnviarAhora ?? true)
        {
            await envio.EnviarAsync(comprobante.IdPublico, cancellationToken: cancellationToken);
        }

        return Resultado<ComprobanteDetalle>.Ok(Detalle(comprobante));
    }

    /// <inheritdoc />
    /// <param name="filtro">Valor de entrada 'filtro'.</param>
    /// <param name="pagina">Valor de entrada 'pagina'.</param>
    /// <param name="tamano">Valor de entrada 'tamano'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<Pagina<ComprobanteResumen>> BuscarAsync(FiltroLista filtro, int pagina, int tamano, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(filtro);
        pagina = Math.Max(1, pagina);
        tamano = Math.Clamp(tamano, 1, TamanoMaximo);
        var (items, total) = await comprobantes.BuscarAsync(
            new FiltroComprobantes(Texto.Limpiar(filtro.TipoDocumento), filtro.Estado, filtro.Desde, filtro.Hasta, Texto.Limpiar(filtro.Buscar)),
            pagina, tamano, cancellationToken);

        return new Pagina<ComprobanteResumen>(items.Select(Resumen).ToList(), total, pagina, tamano);
    }

    /// <inheritdoc />
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<Resultado<ComprobanteDetalle>> ObtenerAsync(Guid idPublico, CancellationToken cancellationToken = default)
    {
        var comprobante = await comprobantes.ObtenerAsync(idPublico, cancellationToken);

        return comprobante is null
            ? Resultado<ComprobanteDetalle>.NoEncontrado(NoEncontrado)
            : Resultado<ComprobanteDetalle>.Ok(Detalle(comprobante));
    }

    /// <inheritdoc />
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<Resultado<IReadOnlyList<NotaResumen>>> ListarNotasAsync(Guid idPublico, CancellationToken cancellationToken = default)
    {
        var comprobante = await comprobantes.ObtenerAsync(idPublico, cancellationToken);
        if (comprobante is null)
        {
            return Resultado<IReadOnlyList<NotaResumen>>.NoEncontrado(NoEncontrado);
        }

        var notas = await comprobantes.ListarNotasAsync(comprobante.Id, cancellationToken);

        return Resultado<IReadOnlyList<NotaResumen>>.Ok(notas.Select(n => new NotaResumen(
            n.IdPublico, n.TipoDocumento, ArchivosComprobante.SerieNumero(n.Serie, n.Numero), n.FechaEmision,
            n.MotivoCodigo ?? string.Empty, n.MotivoDescripcion ?? string.Empty, n.Total, n.Estado)).ToList());
    }

    /// <inheritdoc />
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<Resultado<ComprobanteDetalle>> ReenviarAsync(Guid idPublico, CancellationToken cancellationToken = default)
    {
        var comprobante = await comprobantes.ObtenerAsync(idPublico, cancellationToken);
        if (comprobante is null)
        {
            return Resultado<ComprobanteDetalle>.NoEncontrado(NoEncontrado);
        }

        if (comprobante.Estado is not (EstadoComprobante.PendienteEnvio or EstadoComprobante.ErrorEnvio))
        {
            return Resultado<ComprobanteDetalle>.Conflicto(comprobante.Estado switch
            {
                EstadoComprobante.Enviado => "El comprobante se está enviando en este momento. Espera unos segundos.",
                EstadoComprobante.Rechazado => "SUNAT rechazó este comprobante: no se puede reenviar. Emite uno nuevo con los datos corregidos.",
                _ => "SUNAT ya recibió este comprobante: no hace falta reenviarlo."
            });
        }

        await envio.EnviarAsync(idPublico, manual: true, cancellationToken);

        return Resultado<ComprobanteDetalle>.Ok(Detalle(comprobante));
    }

    /// <inheritdoc />
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<Resultado<ArchivoDescarga>> DescargarXmlAsync(Guid idPublico, CancellationToken cancellationToken = default)
    {
        return DescargarAsync(idPublico, c => c.RutaXml, "application/xml", "Este comprobante todavía no tiene XML.", cancellationToken);
    }

    /// <inheritdoc />
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<Resultado<ArchivoDescarga>> DescargarCdrAsync(Guid idPublico, CancellationToken cancellationToken = default)
    {
        return DescargarAsync(idPublico, c => c.RutaCdr, "application/zip", "SUNAT todavía no ha entregado la constancia de este comprobante.", cancellationToken);
    }

    /// <inheritdoc />
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="formato">Valor de entrada 'formato'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<Resultado<ArchivoDescarga>> GenerarPdfAsync(Guid idPublico, FormatoPdfComprobante formato, CancellationToken cancellationToken = default)
    {
        var comprobante = await comprobantes.ObtenerAsync(idPublico, cancellationToken);
        if (comprobante is null)
        {
            return Resultado<ArchivoDescarga>.NoEncontrado(NoEncontrado);
        }

        var empresa = await empresas.ObtenerAsync(comprobante.EmpresaId, cancellationToken);
        if (empresa is null)
        {
            return Resultado<ArchivoDescarga>.NoEncontrado("No encontramos la empresa emisora del comprobante.");
        }

        var contenido = generadorPdf.Generar(comprobante, empresa, formato);
        var nombre = $"{empresa.Ruc}-{comprobante.TipoDocumento}-{comprobante.Serie}-{comprobante.Numero:00000000}-{formato.ToString().ToLowerInvariant()}.pdf";

        return Resultado<ArchivoDescarga>.Ok(new ArchivoDescarga(nombre, "application/pdf", contenido));
    }

    /// <summary>
    /// Valida los datos de entrada y arma el comprobante sin calcular. Deja los errores por campo en <paramref name="errores"/>.
    /// </summary>
    /// <param name="empresa">Valor de entrada 'empresa'.</param>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="clave">Valor de entrada 'clave'.</param>
    /// <param name="errores">Valor de entrada 'errores'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    private async Task<(Serie Serie, Comprobante Comprobante, List<LineaVenta> Lineas)> PrepararAsync(Empresa empresa, DatosEmision datos, string clave, Dictionary<string, string> errores, CancellationToken cancellationToken)
    {
        var tipo = (datos.TipoDocumento ?? string.Empty).Trim();
        if (tipo is not (TipoDocumento.Factura or TipoDocumento.Boleta or TipoDocumento.NotaCredito or TipoDocumento.NotaDebito))
        {
            errores["tipoDocumento"] = "Elige factura, boleta, nota de crédito o nota de débito.";
        }

        var esNota = TipoDocumento.EsNota(tipo);
        Comprobante documentoModificado = null;
        if (esNota)
        {
            if (datos.Nota?.DocumentoModificadoIdPublico is not { } idDocumentoModificado)
            {
                errores["nota.documentoModificadoIdPublico"] = "Elige el comprobante que modifica la nota.";
            }
            else
            {
                documentoModificado = await comprobantes.ObtenerAsync(idDocumentoModificado, cancellationToken);
                if (documentoModificado is null || documentoModificado.TipoDocumento is not (TipoDocumento.Factura or TipoDocumento.Boleta))
                {
                    errores["nota.documentoModificadoIdPublico"] = "El comprobante que modifica debe ser una factura electrónica o boleta electrónica de esta empresa.";
                }
                else
                {
                    if (documentoModificado.Estado is not (EstadoComprobante.Aceptado or EstadoComprobante.AceptadoConObservaciones))
                    {
                        errores["nota.documentoModificadoIdPublico"] = "Solo puedes modificar un comprobante aceptado por SUNAT.";
                    }
                }
            }

            var motivo = Texto.Limpiar(datos.Nota?.MotivoCodigo);
            if (motivo is null)
            {
                errores["nota.motivoCodigo"] = "Elige el motivo de la nota.";
            }

            var sustento = Texto.Limpiar(datos.Nota?.Sustento);
            if (sustento is null || sustento.Length > 500 || sustento.Any(char.IsControl))
            {
                errores["nota.sustento"] = "Escribe un sustento de hasta 500 caracteres, sin saltos de línea.";
            }
        }

        Serie serie = null;
        var codigoSerie = (datos.Serie ?? string.Empty).Trim().ToUpperInvariant();
        if (codigoSerie.Length == 0)
        {
            errores["serie"] = "Elige la serie.";
        }
        else
        {
            if (!errores.ContainsKey("tipoDocumento"))
            {
                serie = await series.ObtenerAsync(tipo, codigoSerie, cancellationToken);
                if (serie is null || !serie.Activo)
                {
                    errores["serie"] = serie is null
                        ? $"No tienes la serie {codigoSerie} para este tipo de comprobante. Créala en Configuración > Series."
                        : $"La serie {codigoSerie} está desactivada.";
                }
            }
        }
        var moneda = documentoModificado?.Moneda ?? (string.IsNullOrWhiteSpace(datos.Moneda) ? Moneda.Soles : datos.Moneda.Trim().ToUpperInvariant());
        if (!Moneda.Soportadas.ContainsKey(moneda))
        {
            errores["moneda"] = $"Elige una moneda: {string.Join(", ", Moneda.Soportadas.Keys)}.";
        }

        var fechaEmision = FechaEmision(datos.FechaEmision, errores);

        var formaPago = datos.FormaPago ?? FormaPago.Contado;
        if (!Enum.IsDefined(formaPago))
        {
            errores["formaPago"] = "Elige contado o crédito.";
        }

        var observaciones = Texto.Limpiar(datos.Observaciones);
        if (observaciones is { Length: > 500 })
        {
            errores["observaciones"] = "Máximo 500 caracteres.";
        }

        if (datos.DescuentoGlobalPorcentaje is < 0 or > 100)
        {
            errores["descuentoGlobalPorcentaje"] = "El descuento debe estar entre 0 y 100%.";
        }

        var tipoOperacion = documentoModificado?.TipoOperacion ?? Texto.Limpiar(datos.TipoOperacion) ?? TipoOperacion.VentaInterna;
        decimal? tipoCambio = null;
        if (datos.TipoCambio is { } cambio && moneda != Moneda.Soles)
        {
            if (cambio is <= 0 or > 99.999m || decimal.Round(cambio, 3) != cambio)
            {
                errores["tipoCambio"] = "Indica un tipo de cambio mayor a cero, con hasta 3 decimales.";
            }
            else
            {
                tipoCambio = cambio;
            }
        }

        var anticipos = await ResolverAnticiposAsync(tipo, datos, moneda, errores, cancellationToken);
        var lineas = ValidarItems(datos.Items, errores);
        var cliente = documentoModificado is null
            ? await ResolverClienteAsync(empresa.Id, tipo, datos.Cliente, errores, cancellationToken)
            : new ClienteResuelto(documentoModificado.ClienteId, null, documentoModificado.ClienteTipoDocumento,
                documentoModificado.ClienteNumeroDocumento, documentoModificado.ClienteNombre,
                documentoModificado.ClienteDireccion, documentoModificado.ClienteCorreo);

        if (errores.Count > 0 || serie is null || cliente is null)
        {
            return (serie, null, lineas);
        }

        var comprobante = new Comprobante
        {
            EmpresaId = empresa.Id,
            TipoDocumento = tipo,
            Serie = serie.Codigo,
            FechaEmision = fechaEmision,
            FechaVencimiento = tipo == TipoDocumento.Factura ? datos.FechaVencimiento : null,
            Moneda = moneda,
            TipoOperacion = tipoOperacion,
            TipoCambio = tipoCambio,
            EsAnticipo = tipo == TipoDocumento.Factura && datos.EsAnticipo,
            ClienteId = cliente.ClienteId,
            Cliente = cliente.Nuevo,
            ClienteTipoDocumento = cliente.TipoDocumento,
            ClienteNumeroDocumento = cliente.NumeroDocumento,
            ClienteNombre = cliente.Nombre,
            ClienteDireccion = cliente.Direccion,
            ClienteCorreo = cliente.Correo,
            FormaPago = tipo == TipoDocumento.Factura ? formaPago : FormaPago.Contado,
            Observaciones = observaciones,
            Origen = OrigenComprobante.Panel,
            ClaveIdempotencia = clave,
            Estado = EstadoComprobante.Borrador
        };

        foreach (var anticipo in anticipos)
        {
            anticipo.EmpresaId = empresa.Id;
            comprobante.Anticipos.Add(anticipo);
        }

        // El cliente de la factura final debe ser el mismo de los anticipos.
        if (anticipos.Count > 0 && anticipos.Any(a => a.Anticipo.ClienteNumeroDocumento != comprobante.ClienteNumeroDocumento))
        {
            errores["anticipos"] = "Los anticipos deben ser del mismo cliente de esta factura.";
            return (serie, null, lineas);
        }

        if (documentoModificado is not null)
        {
            comprobante.DocumentoModificadoId = documentoModificado.Id;
            comprobante.DocumentoModificado = documentoModificado;
            comprobante.DocModificadoTipo = documentoModificado.TipoDocumento;
            comprobante.DocModificadoSerie = documentoModificado.Serie;
            comprobante.DocModificadoNumero = documentoModificado.Numero;
            comprobante.MotivoCodigo = Texto.Limpiar(datos.Nota!.MotivoCodigo);
            comprobante.MotivoDescripcion = Texto.Limpiar(datos.Nota.Sustento);
        }

        return (serie, comprobante, lineas);
    }

    /// <summary>
    /// Convierte los ítems de entrada en líneas de venta, con los errores de forma de cada uno.
    /// </summary>
    /// <param name="items">Valor de entrada 'items'.</param>
    /// <param name="errores">Valor de entrada 'errores'.</param>
    /// <returns>El resultado de la operación.</returns>
    private List<LineaVenta> ValidarItems(IReadOnlyList<DatosItemComprobante> items, Dictionary<string, string> errores)
    {
        var lineas = new List<LineaVenta>();
        if (items is null || items.Count == 0)
        {
            errores["items"] = "Agrega al menos un producto o servicio.";
            return lineas;
        }

        if (items.Count > opciones.MaximoItems)
        {
            errores["items"] = $"Un comprobante puede tener hasta {opciones.MaximoItems} ítems.";
            return lineas;
        }

        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            var campo = $"items[{i + 1}]";
            var descripcion = Texto.Limpiar(item.Descripcion);
            if (descripcion is null)
            {
                errores[$"{campo}.descripcion"] = "Escribe la descripción.";
            }

            if (item.Cantidad <= 0)
            {
                errores[$"{campo}.cantidad"] = "La cantidad debe ser mayor a cero.";
            }

            if (item.PrecioUnitario <= 0)
            {
                errores[$"{campo}.precioUnitario"] = "El precio debe ser mayor a cero.";
            }

            if (item.DescuentoPorcentaje is < 0 or > 100)
            {
                errores[$"{campo}.descuentoPorcentaje"] = "El descuento debe estar entre 0 y 100%.";
            }

            var unidad = string.IsNullOrWhiteSpace(item.UnidadMedida) ? UnidadMedida.Unidad : item.UnidadMedida.Trim().ToUpperInvariant();
            var afectacion = string.IsNullOrWhiteSpace(item.TipoAfectacionIgv) ? TipoAfectacionIgv.Gravado : item.TipoAfectacionIgv.Trim();
            lineas.Add(new LineaVenta(
                new ItemVenta(item.Cantidad, item.PrecioUnitario, afectacion, item.DescuentoPorcentaje, item.AfectoIcbper),
                descripcion ?? string.Empty,
                unidad,
                Texto.Limpiar(item.Codigo),
                Texto.Limpiar(item.CodigoProductoSunat)));
        }

        return lineas;
    }

    /// <summary>
    /// Datos del cliente que se copian al comprobante.
    /// </summary>
    /// <param name="ClienteId">Cliente registrado que ya existía.</param>
    /// <param name="Nuevo">Cliente nuevo que se guarda junto con el comprobante (escrito por primera vez).</param>
    /// <param name="TipoDocumento">Catálogo 06.</param>
    /// <param name="NumeroDocumento">Número limpio ("-" sin documento).</param>
    /// <param name="Nombre">Nombre o razón social que va en el comprobante.</param>
    /// <param name="Direccion">Dirección (opcional).</param>
    /// <param name="Correo">Correo (opcional).</param>
    private sealed record ClienteResuelto(int? ClienteId, Cliente Nuevo, string TipoDocumento, string NumeroDocumento, string Nombre, string Direccion, string Correo);

    /// <summary>
    /// El cliente registrado, el escrito al emitir o, en una boleta sin cliente, "Clientes varios" (tipo 0, número "-").
    /// Un cliente escrito a mano queda registrado en la empresa (o se enlaza al que ya tenía ese documento), para que la
    /// próxima vez se complete solo al escribir su número.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="tipoComprobante">Valor de entrada 'tipoComprobante'.</param>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="errores">Valor de entrada 'errores'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    private async Task<ClienteResuelto> ResolverClienteAsync(int empresaId, string tipoComprobante, DatosClienteComprobante datos, Dictionary<string, string> errores, CancellationToken cancellationToken)
    {
        if (datos?.IdPublico is { } idCliente)
        {
            var registrado = await clientes.ObtenerAsync(idCliente, cancellationToken);
            if (registrado is null || !registrado.Activo)
            {
                errores["cliente"] = "No encontramos el cliente elegido o está desactivado.";
                return null;
            }

            return new ClienteResuelto(registrado.Id, null, registrado.TipoDocumentoIdentidad, registrado.NumeroDocumento, registrado.Nombre, registrado.Direccion, registrado.Correo);
        }

        var tipo = Texto.Limpiar(datos?.TipoDocumento);
        if (tipo is null || tipo == TipoDocumentoIdentidad.SinDocumento)
        {
            if (tipoComprobante == TipoDocumento.Factura)
            {
                errores["cliente.tipoDocumento"] = "Una factura necesita un cliente con RUC.";
                return null;
            }

            // Boleta sin cliente identificado; el validador exige identificarlo si supera el monto de la norma.
            return new ClienteResuelto(null, null, TipoDocumentoIdentidad.SinDocumento, "-", Texto.Limpiar(datos?.Nombre) ?? ClienteVarios, null, null);
        }

        if (!ReglasCliente.TiposDocumento.ContainsKey(tipo))
        {
            errores["cliente.tipoDocumento"] = "Elige el tipo de documento del cliente.";
            return null;
        }

        var (numero, error) = ReglasCliente.ValidarDocumento(tipo, datos!.NumeroDocumento);
        if (error is not null)
        {
            errores["cliente.numeroDocumento"] = error;
        }

        var nombre = Texto.Limpiar(datos.Nombre);
        if (nombre is null || nombre.Length > 200)
        {
            errores["cliente.nombre"] = nombre is null ? "Escribe el nombre o la razón social del cliente." : "Máximo 200 caracteres.";
        }

        var direccion = Texto.Limpiar(datos.Direccion);
        if (direccion is { Length: > 250 })
        {
            errores["cliente.direccion"] = "Máximo 250 caracteres.";
        }

        if (error is not null || nombre is not { Length: <= 200 } || direccion is { Length: > 250 })
        {
            return null;
        }

        var correo = Texto.Limpiar(datos.Correo)?.ToLowerInvariant();
        var existente = await clientes.ObtenerPorDocumentoAsync(tipo, numero, cancellationToken);
        if (existente is not null)
        {
            // Ya lo teníamos: se completa la dirección si antes no la tenía. El comprobante lleva lo escrito ahora.
            if (existente.Direccion is null && direccion is not null)
            {
                existente.Direccion = direccion;
            }

            return new ClienteResuelto(existente.Id, null, tipo, numero, nombre, direccion, correo);
        }

        var nuevo = new Cliente
        {
            EmpresaId = empresaId,
            TipoDocumentoIdentidad = tipo,
            NumeroDocumento = numero,
            Nombre = nombre,
            Direccion = direccion,
            Correo = correo
        };
        clientes.Agregar(nuevo);

        return new ClienteResuelto(null, nuevo, tipo, numero, nombre, direccion, correo);
    }

    /// <summary>
    /// Fecha y hora de emisión: ahora (hora de Perú) o, si se indicó una fecha anterior, esa fecha con la hora actual.
    /// No puede ser futura ni más antigua que el plazo de envío de SUNAT (<see cref="OpcionesEmision.DiasAtrasoMaximo"/>).
    /// </summary>
    /// <param name="pedida">Valor de entrada 'pedida'.</param>
    /// <param name="errores">Valor de entrada 'errores'.</param>
    /// <returns>El resultado de la operación.</returns>
    private DateTime FechaEmision(DateOnly? pedida, Dictionary<string, string> errores)
    {
        var ahora = HoraPeru.Ahora(reloj);
        var hoy = DateOnly.FromDateTime(ahora);
        if (pedida is not { } fecha || fecha == hoy)
        {
            return ahora;
        }

        var minima = hoy.AddDays(-opciones.DiasAtrasoMaximo);
        if (fecha > hoy)
        {
            errores["fechaEmision"] = "La fecha de emisión no puede ser posterior a hoy.";
        }
        else
        {
            if (fecha < minima)
            {
                errores["fechaEmision"] = $"SUNAT solo acepta comprobantes con hasta {opciones.DiasAtrasoMaximo} días de atraso: elige una fecha desde el {minima.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)}.";
            }
        }

        return fecha.ToDateTime(TimeOnly.FromDateTime(ahora));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AnticipoDisponible>> ListarAnticiposAsync(string clienteNumeroDocumento, string moneda, CancellationToken cancellationToken = default)
    {
        var documento = Texto.Limpiar(clienteNumeroDocumento);
        var codigoMoneda = Texto.Limpiar(moneda)?.ToUpperInvariant() ?? Moneda.Soles;
        if (documento is null)
        {
            return [];
        }

        var lista = await comprobantes.ListarAnticiposDisponiblesAsync(documento, codigoMoneda, cancellationToken);
        return lista.Select(c => new AnticipoDisponible(c.IdPublico, ArchivosComprobante.SerieNumero(c.Serie, c.Numero), c.FechaEmision,
            c.Moneda, c.Total, c.TotalGravado + c.TotalExonerado + c.TotalInafecto)).ToList();
    }

    /// <summary>
    /// Facturas de anticipo que se descuentan: propias, aceptadas, del mismo cliente y moneda, y no usadas antes.
    /// </summary>
    /// <param name="tipo">Tipo de comprobante que se emite.</param>
    /// <param name="datos">Datos de emisión.</param>
    /// <param name="moneda">Moneda de la factura final.</param>
    /// <param name="errores">Errores por campo.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Anticipos listos para agregar a la factura.</returns>
    private async Task<List<ComprobanteAnticipo>> ResolverAnticiposAsync(string tipo, DatosEmision datos, string moneda, Dictionary<string, string> errores, CancellationToken cancellationToken)
    {
        var resultado = new List<ComprobanteAnticipo>();
        var ids = datos.Anticipos ?? [];
        if (ids.Count == 0)
        {
            return resultado;
        }

        if (tipo != TipoDocumento.Factura)
        {
            errores["anticipos"] = "Los anticipos solo se descuentan en una factura electrónica.";
            return resultado;
        }

        if (datos.EsAnticipo)
        {
            errores["anticipos"] = "Una factura de anticipo no puede descontar otros anticipos.";
            return resultado;
        }

        if (ids.Distinct().Count() != ids.Count || ids.Count > 20)
        {
            errores["anticipos"] = "Elige cada anticipo una sola vez (hasta 20).";
            return resultado;
        }

        foreach (var id in ids)
        {
            var anticipo = await comprobantes.ObtenerAsync(id, cancellationToken);
            if (anticipo is null || anticipo.TipoDocumento != TipoDocumento.Factura || !anticipo.EsAnticipo)
            {
                errores["anticipos"] = "Uno de los anticipos no es una factura de anticipo de esta empresa.";
                return [];
            }

            var serieNumero = ArchivosComprobante.SerieNumero(anticipo.Serie, anticipo.Numero);
            if (anticipo.Estado is not (EstadoComprobante.Aceptado or EstadoComprobante.AceptadoConObservaciones))
            {
                errores["anticipos"] = $"El anticipo {serieNumero} todavía no fue aceptado por SUNAT.";
                return [];
            }

            if (anticipo.Moneda != moneda)
            {
                errores["anticipos"] = $"El anticipo {serieNumero} está en otra moneda.";
                return [];
            }

            if (await comprobantes.AnticipoAplicadoAsync(anticipo.Id, cancellationToken))
            {
                errores["anticipos"] = $"El anticipo {serieNumero} ya se descontó en otra factura.";
                return [];
            }

            resultado.Add(new ComprobanteAnticipo
            {
                AnticipoId = anticipo.Id,
                Anticipo = anticipo,
                Orden = resultado.Count + 1,
                TipoDocumento = TipoDocumentoRelacionado.FacturaAnticipo,
                SerieNumero = serieNumero,
                FechaPago = DateOnly.FromDateTime(anticipo.FechaEmision),
                Total = anticipo.Total,
                Gravado = anticipo.TotalGravado,
                Exonerado = anticipo.TotalExonerado,
                Inafecto = anticipo.TotalInafecto
            });
        }

        return resultado;
    }

    /// <summary>
    /// Cuotas de la factura al crédito, numeradas desde 1. El validador revisa montos y fechas.
    /// </summary>
    /// <param name="comprobante">Valor de entrada 'comprobante'.</param>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    private static void AgregarCuotas(Comprobante comprobante, DatosEmision datos)
    {
        if (comprobante.TipoDocumento != TipoDocumento.Factura || comprobante.FormaPago != FormaPago.Credito || datos.Cuotas is null)
        {
            return;
        }

        var numero = 1;
        foreach (var cuota in datos.Cuotas)
        {
            comprobante.Cuotas.Add(new ComprobanteCuota
            {
                EmpresaId = comprobante.EmpresaId,
                Numero = numero++,
                Monto = cuota.Monto,
                FechaVencimiento = cuota.FechaVencimiento
            });
        }
    }

    /// <summary>
    /// Evita que una nota de crédito exceda el documento que modifica, sin depender de tolerancias de SUNAT.
    /// </summary>
    /// <param name="nota">Valor de entrada 'nota'.</param>
    /// <param name="origen">Valor de entrada 'origen'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static string ValidarImportesNota(Comprobante nota, Comprobante origen)
    {
        if (nota.TipoDocumento != TipoDocumento.NotaCredito)
        {
            return null;
        }

        var importes = new (string Nombre, decimal Nota, decimal Origen)[]
        {
            ("total", nota.Total, origen.Total),
            ("operaciones gravadas", nota.TotalGravado, origen.TotalGravado),
            ("operaciones exoneradas", nota.TotalExonerado, origen.TotalExonerado),
            ("operaciones inafectas", nota.TotalInafecto, origen.TotalInafecto),
            ("operaciones gratuitas", nota.TotalGratuito, origen.TotalGratuito),
            ("operaciones de exportación", nota.TotalExportacion, origen.TotalExportacion),
            ("IGV", nota.TotalIgv, origen.TotalIgv),
            ("ICBPER", nota.TotalIcbper, origen.TotalIcbper)
        };
        var excedido = importes.FirstOrDefault(x => x.Nota > x.Origen);

        return excedido == default
            ? null
            : $"La nota de crédito no puede superar el {excedido.Nombre} ({excedido.Origen:0.00}) del comprobante que modifica.";
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="ruta">Valor de entrada 'ruta'.</param>
    /// <param name="tipoContenido">Valor de entrada 'tipoContenido'.</param>
    /// <param name="sinArchivo">Valor de entrada 'sinArchivo'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    private async Task<Resultado<ArchivoDescarga>> DescargarAsync(Guid idPublico, Func<Comprobante, string> ruta, string tipoContenido, string sinArchivo, CancellationToken cancellationToken)
    {
        var comprobante = await comprobantes.ObtenerAsync(idPublico, cancellationToken);
        if (comprobante is null)
        {
            return Resultado<ArchivoDescarga>.NoEncontrado(NoEncontrado);
        }

        var archivo = ruta(comprobante);
        var contenido = archivo is null ? null : await almacenamiento.LeerAsync(archivo, cancellationToken);

        return contenido is null
            ? Resultado<ArchivoDescarga>.NoEncontrado(sinArchivo)
            : Resultado<ArchivoDescarga>.Ok(new ArchivoDescarga(Path.GetFileName(archivo!), tipoContenido, contenido));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="c">Valor de entrada 'c'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static ComprobanteResumen Resumen(Comprobante c)
    {
        return new(
        c.IdPublico, c.TipoDocumento, c.Serie, c.Numero, ArchivosComprobante.SerieNumero(c.Serie, c.Numero), c.FechaEmision,
        c.ClienteTipoDocumento, c.ClienteNumeroDocumento, c.ClienteNombre, c.Moneda, c.Total, c.Estado, c.SunatMensaje, c.ProximoIntento);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="c">Valor de entrada 'c'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static ComprobanteDetalle Detalle(Comprobante c)
    {
        return new(
        c.IdPublico, c.TipoDocumento, c.Serie, c.Numero, ArchivosComprobante.SerieNumero(c.Serie, c.Numero), c.FechaEmision, c.FechaVencimiento,
        c.Moneda, c.TipoOperacion, c.ClienteTipoDocumento, c.ClienteNumeroDocumento, c.ClienteNombre, c.ClienteDireccion,
        c.ClienteCorreo, c.FormaPago, c.TotalGravado, c.TotalExonerado, c.TotalInafecto, c.TotalGratuito, c.DescuentoGlobal,
        c.TotalDescuentos, c.PorcentajeIgv, c.TotalIgv, c.TotalIcbper, c.TotalImpuestos, c.Total, c.MontoEnLetras,
        c.Observaciones, c.Estado, c.CodigoHash, c.SunatCodigo, c.SunatMensaje, LeerObservaciones(c.SunatObservaciones),
        c.IntentosEnvio, c.FechaEnvio, c.FechaRespuesta, c.ProximoIntento, c.RutaXml is not null, c.RutaCdr is not null,
        c.Items.OrderBy(i => i.Orden).Select(i => new ItemDetalle(
            i.Orden, i.Codigo, i.Descripcion, i.UnidadMedida, i.Cantidad, i.ValorUnitario, i.PrecioUnitario, i.TipoAfectacionIgv,
            i.Descuento, i.ValorVenta, i.Igv, i.Icbper, i.Total, i.CodigoProductoSunat)).ToList(),
        c.Cuotas.OrderBy(q => q.Numero).Select(q => new CuotaDetalle(q.Numero, q.Monto, q.FechaVencimiento)).ToList())
        {
            TipoCambio = c.TipoCambio,
            TotalExportacion = c.TotalExportacion,
            EsAnticipo = c.EsAnticipo,
            TotalPrecioVenta = c.TotalPrecioVenta,
            TotalAnticipos = c.TotalAnticipos,
            Anticipos = c.Anticipos.OrderBy(a => a.Orden).Select(a => new AnticipoDetalle(a.SerieNumero, a.FechaPago, a.Total)).ToList(),
            Detraccion = string.IsNullOrWhiteSpace(c.DetraccionCodigo)
                ? null
                : new DetraccionDetalle(c.DetraccionCodigo, c.DetraccionPorcentaje ?? 0m, c.DetraccionMonto ?? 0m, c.DetraccionCuenta, c.DetraccionMedioPago),
            Percepcion = string.IsNullOrWhiteSpace(c.PercepcionCodigo)
                ? null
                : new PercepcionDetalle(c.PercepcionCodigo, c.PercepcionPorcentaje ?? 0m, c.PercepcionBase ?? 0m, c.PercepcionMonto ?? 0m, c.PercepcionTotal ?? 0m),
            Retencion = c.RetencionMonto is null
                ? null
                : new RetencionDetalle(c.RetencionPorcentaje ?? 0m, c.RetencionBase ?? 0m, c.RetencionMonto.Value),
            NetoPendiente = OperacionesTributarias.NetoPendiente(c)
        };
    }

    /// <summary>Las observaciones del CDR se guardan en JSON en <see cref="Comprobante.SunatObservaciones"/>.</summary>
    /// <param name="json">Valor de entrada 'json'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static IReadOnlyList<ObservacionDetalle> LeerObservaciones(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<List<ObservacionDetalle>>(json, Json) ?? [];
        }
        catch (JsonException)
        {
            return [new ObservacionDetalle("0000", json)];
        }
    }
}