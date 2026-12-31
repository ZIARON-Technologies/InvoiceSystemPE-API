using InvoiceSystemPE.Application.Clientes;
using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Application.Suscripciones;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Calculo;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Sunat;
using InvoiceSystemPE.Domain.Validacion;
using Microsoft.Extensions.Logging;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;

namespace InvoiceSystemPE.Application.Comprobantes;

/// <summary>
/// Emisión y consulta de comprobantes electrónicos de la empresa activa.
/// </summary>
public interface IComprobantesService
{
    /// <summary>Procesa la solicitud pública con clave de idempotencia obligatoria.</summary>
    Task<ApiResponse<ComprobanteDetalle>> EmitirPublicoAsync(int empresaId, DatosEmision datos, CancellationToken cancellationToken = default);

    /// <summary>
    /// Emite una factura, boleta o nota: calcula los totales, valida contra las reglas de SUNAT, toma el siguiente número
    /// de la serie (sin saltos ni duplicados), genera y firma el XML y, si se pide, lo envía a SUNAT en el momento.
    /// Si SUNAT no responde, el comprobante queda emitido y el Worker lo reenvía.
    /// </summary>
    /// <param name="empresaId">Empresa activa.</param>
    /// <param name="datos">Datos de la venta.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>El comprobante con su estado en SUNAT, o los errores de validación por campo.</returns>
    Task<ApiResponse<ComprobanteDetalle>> EmitirAsync(int empresaId, DatosEmision datos, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lista paginada, del más reciente al más antiguo.
    /// </summary>
    /// <param name="filtro">Valor de entrada 'filtro'.</param>
    /// <param name="pagina">Valor de entrada 'pagina'.</param>
    /// <param name="tamano">Valor de entrada 'tamano'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<Pagina<ComprobanteResumen>>> BuscarAsync(FiltroLista filtro, int pagina, int tamano, CancellationToken cancellationToken = default);

    /// <summary>
    /// Detalle con ítems, cuotas y estado en SUNAT.
    /// </summary>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<ComprobanteDetalle>> ObtenerAsync(Guid idPublico, CancellationToken cancellationToken = default);

    /// <summary>
    /// Notas de crédito y débito emitidas para el comprobante indicado.
    /// </summary>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<IReadOnlyList<NotaResumen>>> ListarNotasAsync(Guid idPublico, CancellationToken cancellationToken = default);

    /// <summary>
    /// Vuelve a enviar a SUNAT un comprobante que quedó con error de envío (por ejemplo, tras corregir el usuario SOL).
    /// Un comprobante aceptado o rechazado no se reenvía: SUNAT ya lo registró.
    /// </summary>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<ComprobanteDetalle>> ReenviarAsync(Guid idPublico, CancellationToken cancellationToken = default);

    /// <summary>
    /// XML firmado tal como se envió a SUNAT.
    /// </summary>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<ArchivoDescarga>> DescargarXmlAsync(Guid idPublico, CancellationToken cancellationToken = default);

    /// <summary>
    /// Constancia de recepción (CDR) de SUNAT, en el ZIP que devolvió.
    /// </summary>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<ArchivoDescarga>> DescargarCdrAsync(Guid idPublico, CancellationToken cancellationToken = default);

    /// <summary>
    /// Representación impresa A4 o ticket de 80 mm.
    /// </summary>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="formato">Valor de entrada 'formato'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<ArchivoDescarga>> GenerarPdfAsync(Guid idPublico, FormatoPdfComprobante formato, CancellationToken cancellationToken = default);

    /// <summary>
    /// Facturas de anticipo del cliente que todavía se pueden descontar.
    /// </summary>
    /// <param name="clienteNumeroDocumento">Documento del cliente.</param>
    /// <param name="moneda">Moneda de la factura final.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Anticipos disponibles.</returns>
    Task<ApiResponse<IReadOnlyList<AnticipoDisponible>>> ListarAnticiposAsync(string clienteNumeroDocumento, string moneda, CancellationToken cancellationToken = default);
}

/// <inheritdoc />
[SuppressMessage("SonarAnalyzer.CSharp", "S107", Justification = "Constructor receives cohesive authentication dependencies through dependency injection.")]
public sealed class ComprobantesService(
    IRepositorioComprobantes comprobantes,
    IRepositorioSeries series,
    IRepositorioEmpresas empresas,
    IRepositorioClientes clientes,
    IRepositorioProductos productos,
    ICatalogosSunat catalogos,
    IProductosSunat productosSunat,
    ICredencialesSunat credenciales,
    IGeneradorXml generador,
    IGeneradorPdfComprobante generadorPdf,
    IAlmacenamientoArchivos almacenamiento,
    IEnvioComprobantes envio,
    ISuscripcionesService suscripciones,
    IRegistroAuditoria auditoria,
    OpcionesEmision opciones,
    TimeProvider reloj,
    ILogger<ComprobantesService> logger) : IComprobantesService
{
    /// <inheritdoc />
    public async Task<ApiResponse<ComprobanteDetalle>> EmitirPublicoAsync(int empresaId, DatosEmision datos, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(datos?.ClaveIdempotencia))
        {
            return ApiResponse<ComprobanteDetalle>.Invalid("claveIdempotencia", AppResponseMessages.PublicApi.DocumentIdempotencyRequired, AppResponseCodes.Messages.PublicApi.DocumentIdempotencyRequired);
        }

        return await EmitirAsync(empresaId, datos, cancellationToken);
    }

    /// <summary>
    /// Campo de los errores sobre las facturas de anticipo.
    /// </summary>
    private const string CampoAnticipos = "anticipos";

    /// <summary>
    /// Campo del comprobante que modifica una nota.
    /// </summary>
    private const string CampoDocumentoModificado = "nota.documentoModificadoIdPublico";

    /// <summary>
    /// Mensaje cuando se repite una clave de idempotencia con otros datos.
    /// </summary>
    private const string IdempotenciaDistinta = AppResponseMessages.DocumentMessages.Message001;

    /// <summary>
    /// Define el valor constante TamanoMaximo.
    /// </summary>
    private const int TamanoMaximo = 100;

    /// <summary>
    /// Define el valor constante NoEncontrado.
    /// </summary>
    private const string NoEncontrado = AppResponseMessages.SharedErrors.DocumentNotFound;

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
#pragma warning disable S3776
    public async Task<ApiResponse<ComprobanteDetalle>> EmitirAsync(int empresaId, DatosEmision datos, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        ArgumentNullException.ThrowIfNull(datos);
        // Idempotencia: el mismo pedido repetido devuelve el comprobante que ya se creó.
        var clave = TextHelper.Clean(datos.ClaveIdempotencia);
        var huella = clave is null ? null : RequestFingerprint.Calculate(datos);
        if (clave is { Length: > 80 })
        {
            return ApiResponse<ComprobanteDetalle>.Invalid("claveIdempotencia", AppResponseMessages.BusinessErrors.Validation009, AppResponseCodes.Messages.BusinessErrors.Validation009);
        }

        var repetido = await BuscarRepetidoAsync(clave, huella, cancellationToken);
        if (repetido is not null)
        {
            return repetido;
        }

        var permitido = await suscripciones.PuedeEmitirAsync(empresaId, cancellationToken);
        if (!permitido.Status)
        {
            return ApiResponse<ComprobanteDetalle>.Forbidden(permitido.Message, permitido.MessageCode);
        }

        var empresa = await empresas.ObtenerAsync(empresaId, cancellationToken);
        if (empresa is null)
        {
            return ApiResponse<ComprobanteDetalle>.NotFound(AppResponseMessages.BusinessErrors.NotFound004, AppResponseCodes.Messages.BusinessErrors.NotFound004);
        }

        // 1. Datos de entrada: tipo, serie, cliente e ítems.
        var errores = new ValidationErrors();
        var (serie, comprobante, lineas) = await PrepararAsync(empresa, datos, clave, errores, cancellationToken);
        if (errores.Count > 0 || serie is null || comprobante is null)
        {
            return ApiResponse<ComprobanteDetalle>.Invalid(errores);
        }

        comprobante.HuellaIdempotencia = huella;

        // 2. Cálculo de totales (como lo valida SUNAT).
        try
        {
            ComprobanteCalculado.Aplicar(comprobante, lineas, new ParametrosCalculo(
                opciones.PorcentajeIgv, opciones.IcbperPorBolsa, datos.DescuentoGlobalPorcentaje));
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or InvalidOperationException)
        {
            return ApiResponse<ComprobanteDetalle>.Invalid("items", ex.Message, AppResponseCodes.Messages.ValidationDetails.CalculationFailure);
        }

        // Operaciones tributarias de la factura: anticipos, detracción, percepción y retención del IGV.
        AplicarOperacionesTributarias(comprobante, datos, empresa);
        var errorNota = ValidarImportesNota(comprobante);
        if (errorNota is not null)
        {
            return ApiResponse<ComprobanteDetalle>.Invalid("items", errorNota, AppResponseCodes.Messages.AdditionalMessages.CreditNoteExceeds);
        }

        var errorSaldo = await ValidarSaldoNotaCreditoAsync(comprobante, cancellationToken);
        if (errorSaldo is not null)
        {
            return ApiResponse<ComprobanteDetalle>.Invalid("items", errorSaldo, AppResponseCodes.Messages.AdditionalMessages.CreditNoteExceedsBalance);
        }

        AgregarCuotas(comprobante, datos);

        // 3. Reglas de SUNAT (se valida con el número que tomaría; el definitivo se asigna al guardar).
        comprobante.Numero = serie.UltimoNumero + 1;
        var problemas = await ValidarReglasSunatAsync(comprobante, empresa, cancellationToken);
        if (problemas.Count > 0)
        {
            var erroresSunat = problemas.ToDictionary(problema => problema.Campo, problema => problema.Mensaje);
            var codigos = problemas.Where(problema => problema.MessageCode is not null)
                .ToDictionary(problema => problema.Campo, problema => new[] { problema.MessageCode });
            return ApiResponse<ComprobanteDetalle>.Invalid(erroresSunat, messageCodes: codigos.Count == 0 ? null : codigos);
        }

        // 4. Certificado: sin él no se puede firmar, y no se gasta un número.
        using var acceso = await credenciales.ObtenerAsync(empresa, cancellationToken);
        if (acceso is null)
        {
            return ApiResponse<ComprobanteDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict011, AppResponseCodes.Messages.BusinessErrors.Conflict011);
        }

        // 5. Número, XML firmado y guardado en una sola transacción: si algo falla, el número no se pierde.
        DocumentoFirmado documento;
        await using (var transaccion = await comprobantes.IniciarTransaccionAsync(cancellationToken))
        {
            await comprobantes.BloquearCuentaAsync(empresa.CuentaId, cancellationToken);
            var existente = await BuscarRepetidoAsync(clave, huella, cancellationToken);
            if (existente is not null)
            {
                return existente;
            }

            var errorOrigen = await RevalidarOrigenNotaAsync(comprobante, cancellationToken);
            if (errorOrigen is not null)
            {
                return errorOrigen;
            }

            permitido = await suscripciones.PuedeEmitirAsync(empresaId, cancellationToken);
            if (!permitido.Status)
            {
                return ApiResponse<ComprobanteDetalle>.Forbidden(permitido.Message, permitido.MessageCode);
            }

            comprobante.Numero = await series.TomarSiguienteNumeroAsync(serie.Id, cancellationToken);
            documento = generador.GenerarFirmado(comprobante, empresa, acceso.Certificado);
            comprobante.CodigoHash = documento.Hash;
            comprobante.RutaXml = ArchivosComprobante.RutaXml(comprobante, empresa.Ruc);
            comprobante.Estado = EstadoComprobante.PendienteEnvio;
            var productosNuevos = await VincularProductosAsync(comprobante, empresaId, cancellationToken);
            comprobantes.Agregar(comprobante);
            await comprobantes.GuardarCambiosAsync(cancellationToken);
            foreach (var nuevo in productosNuevos)
            {
                await auditoria.RegistrarOperacionAsync(AccionesAuditoria.ProductoCreado, empresaId, nameof(Producto), nuevo.IdPublico.ToString(),
                    new { nuevo.Codigo, nuevo.Descripcion, Origen = "Emisión", comprobante.Serie, comprobante.Numero }, cancellationToken);
            }

            // La auditoría va en la misma transacción: si la emisión se deshace, el registro también.
            await auditoria.RegistrarOperacionAsync(AccionesAuditoria.ComprobanteEmitido, empresaId, nameof(Comprobante), comprobante.IdPublico.ToString(),
                new { comprobante.TipoDocumento, comprobante.Serie, comprobante.Numero, comprobante.Moneda, comprobante.Total }, cancellationToken);
            await transaccion.ConfirmarAsync(cancellationToken);
        }

        // 6. El archivo se guarda después de confirmar (si falla, el envío lo vuelve a generar idéntico).
        await GuardarXmlAsync(comprobante, documento, cancellationToken);

        // 7. Envío inmediato (si SUNAT no responde, queda para el Worker).
        if (datos.EnviarAhora ?? true)
        {
            await envio.EnviarAsync(comprobante.IdPublico, cancellationToken: cancellationToken);
        }

        return ApiResponse<ComprobanteDetalle>.Ok(Detalle(comprobante), AppResponseMessages.DocumentOperations.DocumentProcessed, AppResponseCodes.Messages.DocumentOperations.DocumentProcessed);
    }

    /// <summary>
    /// Si la clave de idempotencia ya se usó, devuelve el comprobante creado con ella (o un conflicto si los datos
    /// no son los mismos). Null si es un pedido nuevo.
    /// </summary>
    /// <param name="clave">Clave de idempotencia (opcional).</param>
    /// <param name="huella">Huella de los datos de este pedido.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado del pedido anterior, o null.</returns>
    private async Task<ApiResponse<ComprobanteDetalle>> BuscarRepetidoAsync(string clave, string huella, CancellationToken cancellationToken)
    {
        if (clave is null)
        {
            return null;
        }

        var repetido = await comprobantes.ObtenerPorClaveIdempotenciaAsync(clave, cancellationToken);
        if (repetido is null)
        {
            return null;
        }

        if (repetido.HuellaIdempotencia != huella)
        {
            return ApiResponse<ComprobanteDetalle>.Conflict(IdempotenciaDistinta, AppResponseCodes.Messages.DocumentMessages.Message001);
        }

        return ApiResponse<ComprobanteDetalle>.Ok(Detalle(repetido), AppResponseMessages.DocumentOperations.DocumentProcessed, AppResponseCodes.Messages.DocumentOperations.DocumentProcessed);
    }

    /// <summary>
    /// Anticipos de cualquier comprobante y, solo en la factura, detracción, percepción y retención del IGV.
    /// </summary>
    /// <param name="comprobante">Comprobante ya calculado.</param>
    /// <param name="datos">Datos de emisión.</param>
    /// <param name="empresa">Empresa emisora (cuenta de detracciones por defecto).</param>
    private static void AplicarOperacionesTributarias(Comprobante comprobante, DatosEmision datos, Empresa empresa)
    {
        OperacionesTributarias.AplicarAnticipos(comprobante);
        if (comprobante.TipoDocumento != TipoDocumento.Factura)
        {
            return;
        }

        if (datos.Detraccion is { } detraccion)
        {
            OperacionesTributarias.AplicarDetraccion(comprobante, TextHelper.Clean(detraccion.Codigo), detraccion.Porcentaje,
                TextHelper.Clean(detraccion.Cuenta) ?? empresa.CuentaDetracciones, TextHelper.Clean(detraccion.MedioPago) ?? "001");
        }

        if (datos.Percepcion is { } percepcion)
        {
            OperacionesTributarias.AplicarPercepcion(comprobante, TextHelper.Clean(percepcion.Codigo));
        }

        if (datos.RetencionIgv)
        {
            OperacionesTributarias.AplicarRetencion(comprobante);
        }
    }

    /// <summary>
    /// Reglas de SUNAT y catálogos: un error por campo (el primero de cada uno). Vacío si no hay errores.
    /// </summary>
    /// <param name="comprobante">Comprobante listo para emitir.</param>
    /// <param name="empresa">Empresa emisora.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Errores por campo.</returns>
    private async Task<IReadOnlyList<ErrorValidacion>> ValidarReglasSunatAsync(Comprobante comprobante, Empresa empresa, CancellationToken cancellationToken)
    {
        var reglas = new ReglasValidacion(opciones.MontoBoletaRequiereCliente);
        var problemas = ValidadorComprobante.Validar(comprobante, empresa, reglas).ToList();
        problemas.AddRange(await ValidadorComprobante.ValidarCatalogosAsync(comprobante, catalogos, productosSunat, cancellationToken));

        return [.. problemas
            .GroupBy(p => p.Campo)
            .Select(grupo => grupo.First())];
    }

    /// <summary>
    /// Guarda el XML firmado. Si falla, solo se registra: el envío lo vuelve a generar idéntico.
    /// </summary>
    /// <param name="comprobante">Comprobante con su ruta de XML.</param>
    /// <param name="documento">Documento firmado.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Una tarea que representa la operación asíncrona.</returns>
    private async Task GuardarXmlAsync(Comprobante comprobante, DocumentoFirmado documento, CancellationToken cancellationToken)
    {
        try
        {
            await almacenamiento.GuardarAsync(comprobante.RutaXml, documento.Xml, cancellationToken);
        }
        catch (IOException ex)
        {
            logger.LogError(ex, AppResponseMessages.TechnicalLogs.Message010, documento.NombreArchivo);
        }
    }

    /// <inheritdoc />
    /// <param name="filtro">Valor de entrada 'filtro'.</param>
    /// <param name="pagina">Valor de entrada 'pagina'.</param>
    /// <param name="tamano">Valor de entrada 'tamano'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<Pagina<ComprobanteResumen>>> BuscarAsync(FiltroLista filtro, int pagina, int tamano, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(filtro);
        pagina = Math.Max(1, pagina);
        tamano = Math.Clamp(tamano, 1, TamanoMaximo);
        var (items, total) = await comprobantes.BuscarAsync(
            new FiltroComprobantes(TextHelper.Clean(filtro.TipoDocumento), filtro.Estado, filtro.Desde, filtro.Hasta, TextHelper.Clean(filtro.Buscar), filtro.Situacion),
            pagina, tamano, cancellationToken);

        var situaciones = await comprobantes.ObtenerSituacionAsync([.. items.Select(c => c.Id)], cancellationToken);
        var resumenes = items.Select(c => Resumen(c) with { Situacion = Situacion(c, situaciones.GetValueOrDefault(c.Id)) }).ToList();

        return ApiResponse<Pagina<ComprobanteResumen>>.Ok(new Pagina<ComprobanteResumen>(resumenes, total, pagina, tamano), AppResponseMessages.DocumentOperations.DocumentsListed, AppResponseCodes.Messages.DocumentOperations.DocumentsListed);
    }

    /// <inheritdoc />
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<ComprobanteDetalle>> ObtenerAsync(Guid idPublico, CancellationToken cancellationToken = default)
    {
        var comprobante = await comprobantes.ObtenerAsync(idPublico, cancellationToken);
        if (comprobante is null)
        {
            return ApiResponse<ComprobanteDetalle>.NotFound(NoEncontrado, AppResponseCodes.Messages.SharedErrors.DocumentNotFound);
        }

        var situaciones = await comprobantes.ObtenerSituacionAsync([comprobante.Id], cancellationToken);
        var datos = situaciones.GetValueOrDefault(comprobante.Id);
        var detalle = Detalle(comprobante) with
        {
            Situacion = Situacion(comprobante, datos),
            Acciones = ReglasOperacionesComprobante.Evaluar(comprobante, datos, HoraPeru.Hoy(reloj))
        };

        return ApiResponse<ComprobanteDetalle>.Ok(detalle, AppResponseMessages.DocumentOperations.DocumentRetrieved, AppResponseCodes.Messages.DocumentOperations.DocumentRetrieved);
    }

    /// <inheritdoc />
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<IReadOnlyList<NotaResumen>>> ListarNotasAsync(Guid idPublico, CancellationToken cancellationToken = default)
    {
        var comprobante = await comprobantes.ObtenerAsync(idPublico, cancellationToken);
        if (comprobante is null)
        {
            return ApiResponse<IReadOnlyList<NotaResumen>>.NotFound(NoEncontrado, AppResponseCodes.Messages.SharedErrors.DocumentNotFound);
        }

        var notas = await comprobantes.ListarNotasAsync(comprobante.Id, cancellationToken);

        return ApiResponse<IReadOnlyList<NotaResumen>>.Ok([.. notas.Select(n => new NotaResumen(
            n.IdPublico, n.TipoDocumento, ArchivosComprobante.SerieNumero(n.Serie, n.Numero), n.FechaEmision,
            n.MotivoCodigo ?? string.Empty, n.MotivoDescripcion ?? string.Empty, n.Total, n.Estado))], AppResponseMessages.DocumentOperations.NotesListed, AppResponseCodes.Messages.DocumentOperations.NotesListed);
    }

    /// <inheritdoc />
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<ComprobanteDetalle>> ReenviarAsync(Guid idPublico, CancellationToken cancellationToken = default)
    {
        var comprobante = await comprobantes.ObtenerAsync(idPublico, cancellationToken);
        if (comprobante is null)
        {
            return ApiResponse<ComprobanteDetalle>.NotFound(NoEncontrado, AppResponseCodes.Messages.SharedErrors.DocumentNotFound);
        }

        if (comprobante.Estado is not (EstadoComprobante.PendienteEnvio or EstadoComprobante.ErrorEnvio))
        {
            var (mensaje, codigo) = comprobante.Estado switch
            {
                EstadoComprobante.Enviado => (AppResponseMessages.DocumentMessages.Message002, AppResponseCodes.Messages.DocumentMessages.Message002),
                EstadoComprobante.Rechazado => (AppResponseMessages.DocumentMessages.Message003, AppResponseCodes.Messages.DocumentMessages.Message003),
                _ => (AppResponseMessages.DocumentMessages.Message004, AppResponseCodes.Messages.DocumentMessages.Message004)
            };

            return ApiResponse<ComprobanteDetalle>.Conflict(mensaje, codigo);
        }

        await envio.EnviarAsync(idPublico, manual: true, cancellationToken);
        await auditoria.RegistrarOperacionAsync(AccionesAuditoria.ComprobanteReenviado, comprobante.EmpresaId, nameof(Comprobante), comprobante.IdPublico.ToString(),
            new { comprobante.TipoDocumento, comprobante.Serie, comprobante.Numero }, cancellationToken);

        return ApiResponse<ComprobanteDetalle>.Ok(Detalle(comprobante), AppResponseMessages.DocumentOperations.ResendProcessed, AppResponseCodes.Messages.DocumentOperations.ResendProcessed);
    }

    /// <inheritdoc />
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<ApiResponse<ArchivoDescarga>> DescargarXmlAsync(Guid idPublico, CancellationToken cancellationToken = default)
    {
        return DescargarAsync(idPublico, c => c.RutaXml, "application/xml", AppResponseMessages.Availability.DocumentXmlUnavailable, AppResponseCodes.Messages.Availability.DocumentXmlUnavailable, cancellationToken);
    }

    /// <inheritdoc />
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public Task<ApiResponse<ArchivoDescarga>> DescargarCdrAsync(Guid idPublico, CancellationToken cancellationToken = default)
    {
        return DescargarAsync(idPublico, c => c.RutaCdr, "application/zip", AppResponseMessages.Availability.DocumentCdrUnavailable, AppResponseCodes.Messages.Availability.DocumentCdrUnavailable, cancellationToken);
    }

    /// <inheritdoc />
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="formato">Valor de entrada 'formato'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<ArchivoDescarga>> GenerarPdfAsync(Guid idPublico, FormatoPdfComprobante formato, CancellationToken cancellationToken = default)
    {
        var comprobante = await comprobantes.ObtenerAsync(idPublico, cancellationToken);
        if (comprobante is null)
        {
            return ApiResponse<ArchivoDescarga>.NotFound(NoEncontrado, AppResponseCodes.Messages.SharedErrors.DocumentNotFound);
        }

        var empresa = await empresas.ObtenerAsync(comprobante.EmpresaId, cancellationToken);
        if (empresa is null)
        {
            return ApiResponse<ArchivoDescarga>.NotFound(AppResponseMessages.BusinessErrors.NotFound005, AppResponseCodes.Messages.BusinessErrors.NotFound005);
        }

        var contenido = generadorPdf.Generar(comprobante, empresa, formato, await Empresas.LogoEmpresaService.LeerAsync(almacenamiento, empresa, cancellationToken));
        await auditoria.RegistrarOperacionAsync(AccionesAuditoria.ComprobanteDescargado, comprobante.EmpresaId, nameof(Comprobante), comprobante.IdPublico.ToString(),
            new { comprobante.TipoDocumento, comprobante.Serie, comprobante.Numero, Archivo = $"PDF {formato}" }, cancellationToken);
        var nombre = $"{empresa.Ruc}-{comprobante.TipoDocumento}-{comprobante.Serie}-{comprobante.Numero:00000000}-{formato.ToString().ToLowerInvariant()}.pdf";

        return ApiResponse<ArchivoDescarga>.Ok(new ArchivoDescarga(nombre, "application/pdf", contenido));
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
#pragma warning disable S3776
    private async Task<(Serie Serie, Comprobante Comprobante, List<LineaVenta> Lineas)> PrepararAsync(Empresa empresa, DatosEmision datos, string clave, ValidationErrors errores, CancellationToken cancellationToken)
#pragma warning restore S3776
    {
        var tipo = (datos.TipoDocumento ?? string.Empty).Trim();
        if (tipo is not (TipoDocumento.Factura or TipoDocumento.Boleta or TipoDocumento.NotaCredito or TipoDocumento.NotaDebito))
        {
            errores.SetError("tipoDocumento", AppResponseMessages.BusinessErrors.Validation010, AppResponseCodes.Messages.BusinessErrors.Validation010);
        }

        var documentoModificado = TipoDocumento.EsNota(tipo)
            ? await ResolverNotaAsync(datos.Nota, errores, cancellationToken)
            : null;
        var serie = await ResolverSerieAsync(tipo, datos.Serie, errores, cancellationToken);
        var moneda = LeerMoneda(datos.Moneda, documentoModificado, errores);
        var fechaEmision = FechaEmision(datos.FechaEmision, errores);

        var formaPago = datos.FormaPago ?? FormaPago.Contado;
        if (!Enum.IsDefined(formaPago))
        {
            errores.SetError("formaPago", AppResponseMessages.BusinessErrors.Validation011, AppResponseCodes.Messages.BusinessErrors.Validation011);
        }

        var observaciones = TextHelper.Clean(datos.Observaciones);
        if (observaciones is { Length: > 500 })
        {
            errores.SetError("observaciones", AppResponseMessages.BusinessErrors.Validation012, AppResponseCodes.Messages.BusinessErrors.Validation012);
        }

        if (datos.DescuentoGlobalPorcentaje is < 0 or > 100)
        {
            errores.SetError("descuentoGlobalPorcentaje", AppResponseMessages.BusinessErrors.Validation013, AppResponseCodes.Messages.BusinessErrors.Validation013);
        }

        var tipoOperacion = documentoModificado?.TipoOperacion ?? TextHelper.Clean(datos.TipoOperacion) ?? TipoOperacion.VentaInterna;
        var tipoCambio = LeerTipoCambio(datos.TipoCambio, moneda, errores);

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

        // El cliente de la factura final debe ser el mismo de los anticipos.
        if (anticipos.Any(a => a.Anticipo.ClienteNumeroDocumento != comprobante.ClienteNumeroDocumento))
        {
            errores.SetError(CampoAnticipos, AppResponseMessages.BusinessErrors.Validation014, AppResponseCodes.Messages.BusinessErrors.Validation014);
            return (serie, null, lineas);
        }

        foreach (var anticipo in anticipos)
        {
            anticipo.EmpresaId = empresa.Id;
            comprobante.Anticipos.Add(anticipo);
        }

        if (documentoModificado is not null)
        {
            EnlazarDocumentoModificado(comprobante, documentoModificado, datos.Nota);
        }

        return (serie, comprobante, lineas);
    }

    /// <summary>
    /// Datos de una nota: el comprobante que modifica (factura o boleta aceptada), el motivo y el sustento.
    /// </summary>
    /// <param name="nota">Datos de la nota.</param>
    /// <param name="errores">Errores por campo.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El comprobante que modifica, o null si no es válido.</returns>
    private async Task<Comprobante> ResolverNotaAsync(DatosNota nota, ValidationErrors errores, CancellationToken cancellationToken)
    {
        if (TextHelper.Clean(nota?.MotivoCodigo) is null)
        {
            errores.SetError("nota.motivoCodigo", AppResponseMessages.BusinessErrors.Validation015, AppResponseCodes.Messages.BusinessErrors.Validation015);
        }

        var sustento = TextHelper.Clean(nota?.Sustento);
        if (sustento is null || sustento.Length > 500 || sustento.Any(char.IsControl))
        {
            errores.SetError("nota.sustento", AppResponseMessages.BusinessErrors.Validation016, AppResponseCodes.Messages.BusinessErrors.Validation016);
        }

        if (nota?.DocumentoModificadoIdPublico is not { } idDocumentoModificado)
        {
            errores.SetError(CampoDocumentoModificado, AppResponseMessages.BusinessErrors.Validation017, AppResponseCodes.Messages.BusinessErrors.Validation017);
            return null;
        }

        var documentoModificado = await comprobantes.ObtenerAsync(idDocumentoModificado, cancellationToken);
        if (documentoModificado is null || documentoModificado.TipoDocumento is not (TipoDocumento.Factura or TipoDocumento.Boleta))
        {
            errores.SetError(CampoDocumentoModificado, AppResponseMessages.BusinessErrors.Validation018, AppResponseCodes.Messages.BusinessErrors.Validation018);
            return documentoModificado;
        }

        if (documentoModificado.Estado is not (EstadoComprobante.Aceptado or EstadoComprobante.AceptadoConObservaciones))
        {
            errores.SetError(CampoDocumentoModificado, AppResponseMessages.BusinessErrors.Validation019, AppResponseCodes.Messages.BusinessErrors.Validation019);
            return documentoModificado;
        }

        // Ya anulado con una nota de crédito total, o con su baja en proceso: no admite más notas.
        var situacion = (await comprobantes.ObtenerSituacionAsync([documentoModificado.Id], cancellationToken)).GetValueOrDefault(documentoModificado.Id);
        if (situacion?.AnuladoConNota is not null)
        {
            errores.SetError(CampoDocumentoModificado, AppResponseMessages.BusinessErrors.Conflict182, AppResponseCodes.Messages.BusinessErrors.Conflict182);
        }
        else if (situacion?.EstadoAnulacion is EstadoEnvioLote.Generado or EstadoEnvioLote.Enviado or EstadoEnvioLote.ErrorEnvio)
        {
            errores.SetError(CampoDocumentoModificado, AppResponseMessages.BusinessErrors.Conflict179, AppResponseCodes.Messages.BusinessErrors.Conflict179);
        }

        return documentoModificado;
    }

    /// <summary>
    /// La serie elegida, que debe existir para ese tipo de comprobante y estar activa.
    /// </summary>
    /// <param name="tipo">Tipo de comprobante.</param>
    /// <param name="codigo">Código de la serie escrito por el usuario.</param>
    /// <param name="errores">Errores por campo.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>La serie, o null si no es válida.</returns>
    private async Task<Serie> ResolverSerieAsync(string tipo, string codigo, ValidationErrors errores, CancellationToken cancellationToken)
    {
        var codigoSerie = (codigo ?? string.Empty).Trim().ToUpperInvariant();
        if (codigoSerie.Length == 0)
        {
            errores.SetError("serie", AppResponseMessages.BusinessErrors.Validation020, AppResponseCodes.Messages.BusinessErrors.Validation020);
            return null;
        }

        if (errores.ContainsKey("tipoDocumento"))
        {
            return null;
        }

        var serie = await series.ObtenerAsync(tipo, codigoSerie, cancellationToken);
        if (serie is null)
        {
            errores.SetError("serie", AppResponseMessages.Dynamic.SeriesNotConfigured(codigoSerie), AppResponseCodes.Messages.Dynamic.SeriesNotConfigured);
        }
        else if (!serie.Activo)
        {
            errores.SetError("serie", AppResponseMessages.Dynamic.SeriesInactive(codigoSerie), AppResponseCodes.Messages.Dynamic.SeriesInactive);
        }

        return serie;
    }

    /// <summary>
    /// Moneda del comprobante: la del documento que modifica una nota, la indicada o soles.
    /// </summary>
    /// <param name="pedida">Moneda indicada (opcional).</param>
    /// <param name="documentoModificado">Comprobante que modifica la nota (opcional).</param>
    /// <param name="errores">Errores por campo.</param>
    /// <returns>El código de la moneda.</returns>
    private static string LeerMoneda(string pedida, Comprobante documentoModificado, ValidationErrors errores)
    {
        var moneda = documentoModificado?.Moneda;
        moneda ??= string.IsNullOrWhiteSpace(pedida) ? Moneda.Soles : pedida.Trim().ToUpperInvariant();

        if (!Moneda.Soportadas.ContainsKey(moneda))
        {
            errores.SetError("moneda", AppResponseMessages.Dynamic.ChooseCurrency(string.Join(", ", Moneda.Soportadas.Keys)), AppResponseCodes.Messages.Dynamic.ChooseCurrency);
        }

        return moneda;
    }

    /// <summary>
    /// Tipo de cambio, solo para monedas distintas de soles: mayor a cero y con hasta 3 decimales.
    /// </summary>
    /// <param name="pedido">Tipo de cambio indicado (opcional).</param>
    /// <param name="moneda">Moneda del comprobante.</param>
    /// <param name="errores">Errores por campo.</param>
    /// <returns>El tipo de cambio, o null.</returns>
    private static decimal? LeerTipoCambio(decimal? pedido, string moneda, ValidationErrors errores)
    {
        if (pedido is not { } cambio || moneda == Moneda.Soles)
        {
            return null;
        }

        if (cambio is <= 0 or > 99.999m || decimal.Round(cambio, 3) != cambio)
        {
            errores.SetError("tipoCambio", AppResponseMessages.BusinessErrors.Validation021, AppResponseCodes.Messages.BusinessErrors.Validation021);
            return null;
        }

        return cambio;
    }

    /// <summary>
    /// Copia en la nota los datos del comprobante que modifica, el motivo y el sustento.
    /// </summary>
    /// <param name="comprobante">Nota que se emite.</param>
    /// <param name="documentoModificado">Comprobante que modifica.</param>
    /// <param name="nota">Datos de la nota.</param>
    private static void EnlazarDocumentoModificado(Comprobante comprobante, Comprobante documentoModificado, DatosNota nota)
    {
        comprobante.DocumentoModificadoId = documentoModificado.Id;
        comprobante.DocumentoModificado = documentoModificado;
        comprobante.DocModificadoTipo = documentoModificado.TipoDocumento;
        comprobante.DocModificadoSerie = documentoModificado.Serie;
        comprobante.DocModificadoNumero = documentoModificado.Numero;
        comprobante.MotivoCodigo = TextHelper.Clean(nota.MotivoCodigo);
        comprobante.MotivoDescripcion = TextHelper.Clean(nota.Sustento);
    }

    /// <summary>
    /// Convierte los ítems de entrada en líneas de venta, con los errores de forma de cada uno.
    /// </summary>
    /// <param name="items">Valor de entrada 'items'.</param>
    /// <param name="errores">Valor de entrada 'errores'.</param>
    /// <returns>El resultado de la operación.</returns>
    private List<LineaVenta> ValidarItems(IReadOnlyList<DatosItemComprobante> items, ValidationErrors errores)
    {
        var lineas = new List<LineaVenta>();
        if (items is null || items.Count == 0)
        {
            errores.SetError("items", AppResponseMessages.BusinessErrors.Validation022, AppResponseCodes.Messages.BusinessErrors.Validation022);
            return lineas;
        }

        if (items.Count > opciones.MaximoItems)
        {
            errores.SetError("items", AppResponseMessages.Dynamic.MaximumItems(opciones.MaximoItems), AppResponseCodes.Messages.Dynamic.MaximumItems);
            return lineas;
        }

        for (var i = 0; i < items.Count; i++)
        {
            lineas.Add(ValidarItem(items[i], $"items[{i}]", errores));
        }

        return lineas;
    }

    /// <summary>
    /// Un ítem: descripción, cantidad y precio mayores a cero y descuento entre 0 y 100%.
    /// </summary>
    /// <param name="item">Ítem de entrada.</param>
    /// <param name="campo">Prefijo del campo para los errores (por ejemplo, <c>items[0]</c>).</param>
    /// <param name="errores">Errores por campo.</param>
    /// <returns>La línea de venta.</returns>
    private static LineaVenta ValidarItem(DatosItemComprobante item, string campo, ValidationErrors errores)
    {
        var descripcion = TextHelper.Clean(item.Descripcion);
        if (descripcion is null)
        {
            errores.SetError($"{campo}.descripcion", AppResponseMessages.BusinessErrors.Validation023, AppResponseCodes.Messages.BusinessErrors.Validation023);
        }

        if (item.Cantidad <= 0)
        {
            errores.SetError($"{campo}.cantidad", AppResponseMessages.BusinessErrors.Validation024, AppResponseCodes.Messages.BusinessErrors.Validation024);
        }

        if (item.PrecioUnitario <= 0)
        {
            errores.SetError($"{campo}.precioUnitario", AppResponseMessages.BusinessErrors.Validation025, AppResponseCodes.Messages.BusinessErrors.Validation025);
        }

        if (item.DescuentoPorcentaje is < 0 or > 100)
        {
            errores.SetError($"{campo}.descuentoPorcentaje", AppResponseMessages.BusinessErrors.Validation013, AppResponseCodes.Messages.BusinessErrors.Validation013);
        }

        // El descuento por monto (con IGV) deja algo por cobrar y no se combina con el porcentaje.
        if (item.DescuentoMonto < 0 || (item.DescuentoMonto > 0 && (item.DescuentoPorcentaje != 0
            || item.DescuentoMonto >= Math.Round(item.Cantidad * item.PrecioUnitario, 2, MidpointRounding.AwayFromZero))))
        {
            errores.SetError($"{campo}.descuentoMonto", AppResponseMessages.BusinessErrors.Validation140, AppResponseCodes.Messages.BusinessErrors.Validation140);
        }

        var unidad = string.IsNullOrWhiteSpace(item.UnidadMedida) ? UnidadMedida.Unidad : item.UnidadMedida.Trim().ToUpperInvariant();
        var afectacion = string.IsNullOrWhiteSpace(item.TipoAfectacionIgv) ? TipoAfectacionIgv.Gravado : item.TipoAfectacionIgv.Trim();

        return new LineaVenta(
            new ItemVenta(item.Cantidad, item.PrecioUnitario, afectacion, item.DescuentoPorcentaje, item.AfectoIcbper, item.DescuentoMonto),
            descripcion ?? string.Empty,
            unidad,
            TextHelper.Clean(item.Codigo),
            TextHelper.Clean(item.CodigoProductoSunat));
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
    private async Task<ClienteResuelto> ResolverClienteAsync(int empresaId, string tipoComprobante, DatosClienteComprobante datos, ValidationErrors errores, CancellationToken cancellationToken)
    {
        if (datos?.IdPublico is { } idCliente)
        {
            var registrado = await clientes.ObtenerAsync(idCliente, cancellationToken);
            if (registrado is null || !registrado.Activo)
            {
                errores.SetError("cliente", AppResponseMessages.BusinessErrors.Validation026, AppResponseCodes.Messages.BusinessErrors.Validation026);
                return null;
            }

            return new ClienteResuelto(registrado.Id, null, registrado.TipoDocumentoIdentidad, registrado.NumeroDocumento, registrado.Nombre, registrado.Direccion, registrado.Correo);
        }

        var tipo = TextHelper.Clean(datos?.TipoDocumento);
        if (tipo is null || tipo == TipoDocumentoIdentidad.SinDocumento)
        {
            if (tipoComprobante == TipoDocumento.Factura)
            {
                errores.SetError("cliente.tipoDocumento", AppResponseMessages.BusinessErrors.Validation027, AppResponseCodes.Messages.BusinessErrors.Validation027);
                return null;
            }

            // Boleta sin cliente identificado; el validador exige identificarlo si supera el monto de la norma.
            return new ClienteResuelto(null, null, TipoDocumentoIdentidad.SinDocumento, "-", TextHelper.Clean(datos?.Nombre) ?? ClienteVarios, null, null);
        }

        if (!ReglasCliente.TiposDocumento.ContainsKey(tipo))
        {
            errores.SetError("cliente.tipoDocumento", AppResponseMessages.BusinessErrors.Validation028, AppResponseCodes.Messages.BusinessErrors.Validation028);
            return null;
        }

        var escrito = ValidarClienteEscrito(tipo, datos, errores);
        if (escrito is null)
        {
            return null;
        }

        var (numero, nombre, direccion) = escrito.Value;
        var correo = TextHelper.Clean(datos.Correo)?.ToLowerInvariant();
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

    /// <summary>Prefijo de los códigos que se ponen a los productos creados al emitir ("PRD-00001").</summary>
    private const string PrefijoCodigoProducto = "PRD-";

    /// <summary>
    /// Vincula cada ítem de una factura o boleta con su producto: por código si se escribió uno, si no por descripción.
    /// Si no existe, lo crea con lo que se vendió (unidad, precio, afectación), como pasa con los clientes, para que
    /// la próxima vez se elija de la lista. Las notas no crean productos: sus ítems son ajustes del original.
    /// </summary>
    /// <param name="comprobante">Comprobante ya calculado.</param>
    /// <param name="empresaId">Empresa que emite.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Los productos creados (para la actividad).</returns>
    private async Task<List<Producto>> VincularProductosAsync(Comprobante comprobante, int empresaId, CancellationToken cancellationToken)
    {
        var creados = new List<Producto>();
        if (comprobante.TipoDocumento is not (TipoDocumento.Factura or TipoDocumento.Boleta) || comprobante.Items.Count == 0)
        {
            return creados;
        }

        var codigos = comprobante.Items.Select(i => TextHelper.Clean(i.Codigo)).Where(c => c is not null).Distinct().ToList();
        var descripciones = comprobante.Items.Select(i => TextHelper.Clean(i.Descripcion)).Where(d => d is not null).Distinct().ToList();
        var existentes = await productos.BuscarParaItemsAsync(codigos, descripciones, cancellationToken);
        var siguiente = await productos.UltimoCodigoAutomaticoAsync(PrefijoCodigoProducto, cancellationToken);

        foreach (var item in comprobante.Items)
        {
            var codigo = TextHelper.Clean(item.Codigo);
            var descripcion = TextHelper.Clean(item.Descripcion);
            var producto = (codigo is null ? null : existentes.Find(p => string.Equals(p.Codigo, codigo, StringComparison.OrdinalIgnoreCase)))
                ?? existentes.Find(p => string.Equals(p.Descripcion, descripcion, StringComparison.OrdinalIgnoreCase))
                ?? creados.Find(p => string.Equals(p.Descripcion, descripcion, StringComparison.OrdinalIgnoreCase));
            if (producto is null && descripcion is not null)
            {
                // Un código escrito que choca con otro producto no se reutiliza: se le pone uno automático.
                var codigoLibre = codigo is not null && codigo.Length <= 30 && !existentes.Exists(p => string.Equals(p.Codigo, codigo, StringComparison.OrdinalIgnoreCase))
                    && !creados.Exists(p => string.Equals(p.Codigo, codigo, StringComparison.OrdinalIgnoreCase));
                producto = new Producto
                {
                    EmpresaId = empresaId,
                    Codigo = codigoLibre ? codigo : $"{PrefijoCodigoProducto}{++siguiente:00000}",
                    Descripcion = descripcion,
                    UnidadMedida = item.UnidadMedida,
                    PrecioUnitario = item.PrecioUnitario,
                    Moneda = comprobante.Moneda,
                    TipoAfectacionIgv = item.TipoAfectacionIgv,
                    AfectoIcbper = item.Icbper > 0,
                    CodigoProductoSunat = item.CodigoProductoSunat
                };
                productos.Agregar(producto);
                creados.Add(producto);
            }

            item.Producto = producto;
        }

        return creados;
    }

    /// <summary>
    /// Documento, nombre y dirección de un cliente escrito al emitir. Null si alguno no es válido.
    /// </summary>
    /// <param name="tipo">Tipo de documento de identidad (catálogo 06).</param>
    /// <param name="datos">Datos escritos del cliente.</param>
    /// <param name="errores">Errores por campo.</param>
    /// <returns>Los datos limpios, o null.</returns>
    private static (string Numero, string Nombre, string Direccion)? ValidarClienteEscrito(string tipo, DatosClienteComprobante datos, ValidationErrors errores)
    {
        var valido = true;
        var (numero, error) = ReglasCliente.ValidarDocumento(tipo, datos.NumeroDocumento);
        if (error is not null)
        {
            errores.SetError("cliente.numeroDocumento", error, ReglasCliente.CodigoError(error));
            valido = false;
        }

        var nombre = TextHelper.Clean(datos.Nombre);
        if (nombre is null)
        {
            errores.SetError("cliente.nombre", AppResponseMessages.BusinessErrors.Validation029, AppResponseCodes.Messages.BusinessErrors.Validation029);
            valido = false;
        }
        else if (nombre.Length > 200)
        {
            errores.SetError("cliente.nombre", AppResponseMessages.BusinessErrors.Validation030, AppResponseCodes.Messages.BusinessErrors.Validation030);
            valido = false;
        }

        var direccion = TextHelper.Clean(datos.Direccion);
        if (direccion is { Length: > 250 })
        {
            errores.SetError("cliente.direccion", AppResponseMessages.BusinessErrors.Validation031, AppResponseCodes.Messages.BusinessErrors.Validation031);
            valido = false;
        }

        if (!valido)
        {
            return null;
        }

        return (numero, nombre, direccion);
    }

    /// <summary>
    /// Fecha y hora de emisión: ahora (hora de Perú) o, si se indicó una fecha anterior, esa fecha con la hora actual.
    /// No puede ser futura ni más antigua que el plazo de envío de SUNAT (<see cref="OpcionesEmision.DiasAtrasoMaximo"/>).
    /// </summary>
    /// <param name="pedida">Valor de entrada 'pedida'.</param>
    /// <param name="errores">Valor de entrada 'errores'.</param>
    /// <returns>El resultado de la operación.</returns>
    private DateTime FechaEmision(DateOnly? pedida, ValidationErrors errores)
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
            errores.SetError("fechaEmision", AppResponseMessages.BusinessErrors.Validation032, AppResponseCodes.Messages.BusinessErrors.Validation032);
        }
        else
        {
            if (fecha < minima)
            {
                errores.SetError("fechaEmision", AppResponseMessages.ValidationDetails.EmissionDateLimit(opciones.DiasAtrasoMaximo, minima.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)), AppResponseCodes.Messages.ValidationDetails.EmissionDateLimit);
            }
        }

        return fecha.ToDateTime(TimeOnly.FromDateTime(ahora));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<AnticipoDisponible>>> ListarAnticiposAsync(string clienteNumeroDocumento, string moneda, CancellationToken cancellationToken = default)
    {
        var documento = TextHelper.Clean(clienteNumeroDocumento);
        var codigoMoneda = TextHelper.Clean(moneda)?.ToUpperInvariant() ?? Moneda.Soles;
        if (documento is null)
        {
            return ApiResponse<IReadOnlyList<AnticipoDisponible>>.Ok([], AppResponseMessages.DocumentOperations.AdvancesListed, AppResponseCodes.Messages.DocumentOperations.AdvancesListed);
        }

        var lista = await comprobantes.ListarAnticiposDisponiblesAsync(documento, codigoMoneda, cancellationToken);
        return ApiResponse<IReadOnlyList<AnticipoDisponible>>.Ok([.. lista.Select(c => new AnticipoDisponible(c.IdPublico, ArchivosComprobante.SerieNumero(c.Serie, c.Numero), c.FechaEmision,
            c.Moneda, c.Total, c.TotalGravado + c.TotalExonerado + c.TotalInafecto))], AppResponseMessages.DocumentOperations.AdvancesListed, AppResponseCodes.Messages.DocumentOperations.AdvancesListed);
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
    private async Task<List<ComprobanteAnticipo>> ResolverAnticiposAsync(string tipo, DatosEmision datos, string moneda, ValidationErrors errores, CancellationToken cancellationToken)
    {
        var resultado = new List<ComprobanteAnticipo>();
        var ids = datos.Anticipos ?? [];
        if (ids.Count == 0)
        {
            return resultado;
        }

        if (tipo != TipoDocumento.Factura)
        {
            errores.SetError(CampoAnticipos, AppResponseMessages.BusinessErrors.Validation033, AppResponseCodes.Messages.BusinessErrors.Validation033);
            return resultado;
        }

        if (datos.EsAnticipo)
        {
            errores.SetError(CampoAnticipos, AppResponseMessages.BusinessErrors.Validation034, AppResponseCodes.Messages.BusinessErrors.Validation034);
            return resultado;
        }

        if (ids.Distinct().Count() != ids.Count || ids.Count > 20)
        {
            errores.SetError(CampoAnticipos, AppResponseMessages.BusinessErrors.Validation035, AppResponseCodes.Messages.BusinessErrors.Validation035);
            return resultado;
        }

        foreach (var id in ids)
        {
            var anticipo = await comprobantes.ObtenerAsync(id, cancellationToken);
            var (error, codigoError) = await ValidarAnticipoAsync(anticipo, moneda, cancellationToken);
            if (error is not null)
            {
                errores.SetError(CampoAnticipos, error, codigoError);
                return [];
            }

            resultado.Add(new ComprobanteAnticipo
            {
                AnticipoId = anticipo.Id,
                Anticipo = anticipo,
                Orden = resultado.Count + 1,
                TipoDocumento = TipoDocumentoRelacionado.FacturaAnticipo,
                SerieNumero = ArchivosComprobante.SerieNumero(anticipo.Serie, anticipo.Numero),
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
    /// Un anticipo se puede descontar si es una factura de anticipo aceptada, en la misma moneda y no usada antes.
    /// </summary>
    /// <param name="anticipo">Factura de anticipo (null si no existe en la empresa).</param>
    /// <param name="moneda">Moneda de la factura final.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El mensaje de error, o null si se puede descontar.</returns>
    private async Task<(string Mensaje, string Codigo)> ValidarAnticipoAsync(Comprobante anticipo, string moneda, CancellationToken cancellationToken)
    {
        if (anticipo is null || anticipo.TipoDocumento != TipoDocumento.Factura || !anticipo.EsAnticipo)
        {
            return (AppResponseMessages.AdvanceInvoice.Invalid, AppResponseCodes.Messages.AdvanceInvoice.Invalid);
        }

        var serieNumero = ArchivosComprobante.SerieNumero(anticipo.Serie, anticipo.Numero);
        if (anticipo.Estado is not (EstadoComprobante.Aceptado or EstadoComprobante.AceptadoConObservaciones))
        {
            return (AppResponseMessages.AdvanceInvoice.NotAccepted(serieNumero), AppResponseCodes.Messages.AdvanceInvoice.NotAccepted);
        }

        if (anticipo.Moneda != moneda)
        {
            return (AppResponseMessages.AdvanceInvoice.DifferentCurrency(serieNumero), AppResponseCodes.Messages.AdvanceInvoice.DifferentCurrency);
        }

        if (await comprobantes.AnticipoAplicadoAsync(anticipo.Id, cancellationToken))
        {
            return (AppResponseMessages.AdvanceInvoice.AlreadyApplied(serieNumero), AppResponseCodes.Messages.AdvanceInvoice.AlreadyApplied);
        }

        return (null, null);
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
    /// Importes de una nota frente al comprobante que modifica. Null si no es una nota o si está bien.
    /// </summary>
    /// <param name="comprobante">Comprobante ya calculado.</param>
    /// <returns>El mensaje de error, o null.</returns>
    private static string ValidarImportesNota(Comprobante comprobante)
    {
        if (comprobante.DocumentoModificado is null)
        {
            return null;
        }

        return ValidarImportesNota(comprobante, comprobante.DocumentoModificado);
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
            (AppResponseMessages.ValidationFragments.Total, nota.Total, origen.Total),
            (AppResponseMessages.ValidationFragments.TaxedOperations, nota.TotalGravado, origen.TotalGravado),
            (AppResponseMessages.ValidationFragments.ExemptOperations, nota.TotalExonerado, origen.TotalExonerado),
            (AppResponseMessages.ValidationFragments.UnaffectedOperations, nota.TotalInafecto, origen.TotalInafecto),
            (AppResponseMessages.ValidationFragments.FreeOperations, nota.TotalGratuito, origen.TotalGratuito),
            (AppResponseMessages.ValidationFragments.ExportOperations, nota.TotalExportacion, origen.TotalExportacion),
            (AppResponseMessages.ValidationFragments.Igv, nota.TotalIgv, origen.TotalIgv),
            (AppResponseMessages.ValidationFragments.Icbper, nota.TotalIcbper, origen.TotalIcbper)
        };
        var excedido = importes.FirstOrDefault(x => x.Nota > x.Origen);

        return excedido == default
            ? null
            : string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.AdditionalMessages.CreditNoteExceeds, excedido.Nombre, excedido.Origen);
    }

    /// <summary>
    /// Vuelve a revisar el comprobante de origen de una nota con la cuenta bloqueada. Entre la primera validación y el
    /// guardado pudo emitirse otra nota o pedirse su baja (doble clic con otra clave, dos pestañas o dos usuarios a la
    /// vez); sin esta revisión, dos notas de crédito podrían superar juntas el total de la venta.
    /// </summary>
    /// <param name="nota">Nota por emitir; si no es nota no se revisa nada.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El rechazo que corresponde, o <c>null</c> si la nota todavía procede.</returns>
    private async Task<ApiResponse<ComprobanteDetalle>> RevalidarOrigenNotaAsync(Comprobante nota, CancellationToken cancellationToken)
    {
        if (nota.DocumentoModificado is null)
        {
            return null;
        }

        var origen = nota.DocumentoModificado;
        var situacion = (await comprobantes.ObtenerSituacionAsync([origen.Id], cancellationToken)).GetValueOrDefault(origen.Id);
        if (situacion?.AnuladoConNota is not null)
        {
            return ApiResponse<ComprobanteDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict182, AppResponseCodes.Messages.BusinessErrors.Conflict182);
        }

        if (situacion?.EstadoAnulacion is EstadoEnvioLote.Generado or EstadoEnvioLote.Enviado or EstadoEnvioLote.ErrorEnvio)
        {
            return ApiResponse<ComprobanteDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict179, AppResponseCodes.Messages.BusinessErrors.Conflict179);
        }

        var errorSaldo = await ValidarSaldoNotaCreditoAsync(nota, cancellationToken);
        if (errorSaldo is not null)
        {
            return ApiResponse<ComprobanteDetalle>.Invalid("items", errorSaldo, AppResponseCodes.Messages.AdditionalMessages.CreditNoteExceedsBalance);
        }

        return null;
    }

    /// <summary>
    /// Evita que las notas de crédito de un comprobante sumen más que su total (SUNAT no lo controla entre notas).
    /// </summary>
    /// <param name="nota">Nota ya calculada.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El mensaje de error, o <c>null</c>.</returns>
    private async Task<string> ValidarSaldoNotaCreditoAsync(Comprobante nota, CancellationToken cancellationToken)
    {
        if (nota.TipoDocumento != TipoDocumento.NotaCredito || nota.DocumentoModificado is null)
        {
            return null;
        }

        var origen = nota.DocumentoModificado;
        var situacion = (await comprobantes.ObtenerSituacionAsync([origen.Id], cancellationToken)).GetValueOrDefault(origen.Id);
        var emitidas = situacion?.TotalNotasCredito ?? 0;
        var saldo = origen.Total - emitidas;
        if (saldo <= 0)
        {
            return AppResponseMessages.BusinessErrors.Conflict183;
        }

        return nota.Total > saldo
            ? string.Format(System.Globalization.CultureInfo.CurrentCulture, AppResponseMessages.AdditionalMessages.CreditNoteExceedsBalance, nota.Total, saldo, emitidas)
            : null;
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="ruta">Valor de entrada 'ruta'.</param>
    /// <param name="tipoContenido">Valor de entrada 'tipoContenido'.</param>
    /// <param name="sinArchivo">Valor de entrada 'sinArchivo'.</param>
    /// <param name="codigoSinArchivo">Código trazable cuando el archivo no está disponible.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    private async Task<ApiResponse<ArchivoDescarga>> DescargarAsync(Guid idPublico, Func<Comprobante, string> ruta, string tipoContenido, string sinArchivo, string codigoSinArchivo, CancellationToken cancellationToken)
    {
        var comprobante = await comprobantes.ObtenerAsync(idPublico, cancellationToken);
        if (comprobante is null)
        {
            return ApiResponse<ArchivoDescarga>.NotFound(NoEncontrado, AppResponseCodes.Messages.SharedErrors.DocumentNotFound);
        }

        var archivo = ruta(comprobante);
        var contenido = archivo is null ? null : await almacenamiento.LeerAsync(archivo, cancellationToken);
        if (contenido is not null)
        {
            await auditoria.RegistrarOperacionAsync(AccionesAuditoria.ComprobanteDescargado, comprobante.EmpresaId, nameof(Comprobante), comprobante.IdPublico.ToString(),
                new { comprobante.TipoDocumento, comprobante.Serie, comprobante.Numero, Archivo = tipoContenido == "application/xml" ? "XML" : "CDR" }, cancellationToken);
        }

        return contenido is null
            ? ApiResponse<ArchivoDescarga>.NotFound(sinArchivo, codigoSinArchivo)
            : ApiResponse<ArchivoDescarga>.Ok(new ArchivoDescarga(Path.GetFileName(archivo), tipoContenido, contenido));
    }

    /// <summary>
    /// Anulación solicitada, notas que lo modifican y documento que modifica (si es nota), para el panel.
    /// </summary>
    /// <param name="c">Comprobante.</param>
    /// <param name="datos">Situación leída de la base; <c>null</c> si no tiene anulación ni notas.</param>
    /// <returns>La situación.</returns>
    private static SituacionComprobante Situacion(Comprobante c, SituacionComprobanteDatos datos)
    {
        var modificado = !string.IsNullOrWhiteSpace(c.DocModificadoSerie) && c.DocModificadoNumero is { } numero
            ? ArchivosComprobante.SerieNumero(c.DocModificadoSerie, numero)
            : null;

        return TextosComprobante.Situacion(c.Estado, modificado, datos);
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
        [.. c.Items.OrderBy(i => i.Orden).Select(i => new ItemDetalle(
            i.Orden, i.Codigo, i.Descripcion, i.UnidadMedida, i.Cantidad, i.ValorUnitario, i.PrecioUnitario, i.TipoAfectacionIgv,
            i.Descuento, i.ValorVenta, i.Igv, i.Icbper, i.Total, i.CodigoProductoSunat)
        {
            PrecioLista = ImportesItem.PrecioLista(i),
            DescuentoConIgv = ImportesItem.DescuentoConIgv(i)
        })],
        [.. c.Cuotas.OrderBy(q => q.Numero).Select(q => new CuotaDetalle(q.Numero, q.Monto, q.FechaVencimiento))])
        {
            TipoCambio = c.TipoCambio,
            TotalExportacion = c.TotalExportacion,
            EsAnticipo = c.EsAnticipo,
            TotalPrecioVenta = c.TotalPrecioVenta,
            TotalAnticipos = c.TotalAnticipos,
            Anticipos = [.. c.Anticipos.OrderBy(a => a.Orden).Select(a => new AnticipoDetalle(a.SerieNumero, a.FechaPago, a.Total))],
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
    private static List<ObservacionDetalle> LeerObservaciones(string json)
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