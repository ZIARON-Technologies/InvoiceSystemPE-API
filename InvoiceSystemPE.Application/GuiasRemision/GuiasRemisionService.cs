using InvoiceSystemPE.Common;
using InvoiceSystemPE.Application.Comprobantes;
using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Application.Suscripciones;
using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Sunat;
using System.Diagnostics.CodeAnalysis;

namespace InvoiceSystemPE.Application.GuiasRemision;

/// <summary>Registro y consulta de GRE de la empresa activa.</summary>
public interface IGuiasRemisionService
{
    /// <summary>Procesa la solicitud pública con clave de idempotencia obligatoria.</summary>
    Task<ApiResponse<GuiaRemisionDetalle>> CrearPublicoAsync(int empresaId, DatosGuiaRemision datos, CancellationToken cancellationToken = default);

    /// <summary>Crea una GRE en borrador. La emisión SUNAT se completa mediante el procesador especializado.</summary>
    Task<ApiResponse<GuiaRemisionDetalle>> CrearAsync(int empresaId, DatosGuiaRemision datos, CancellationToken cancellationToken = default);

    /// <summary>Lista GRE de la empresa activa.</summary>
    [SuppressMessage("SonarAnalyzer.CSharp", "S107", Justification = "Constructor receives cohesive authentication dependencies through dependency injection.")]
    Task<ApiResponse<Pagina<GuiaRemisionResumen>>> BuscarAsync(TipoGuiaRemision? tipo, EstadoGuiaRemision? estado, DateOnly? desde, DateOnly? hasta, string buscar, int pagina, int tamano, CancellationToken cancellationToken = default);

    /// <summary>Obtiene el detalle de una GRE.</summary>
    Task<ApiResponse<GuiaRemisionDetalle>> ObtenerAsync(Guid idPublico, CancellationToken cancellationToken = default);
    Task<ApiResponse<GuiaRemisionDetalle>> EnviarAsync(Guid idPublico, CancellationToken cancellationToken = default);
    Task<ApiResponse<ArchivoDescarga>> DescargarXmlAsync(Guid idPublico, CancellationToken cancellationToken = default);
    Task<ApiResponse<ArchivoDescarga>> DescargarCdrAsync(Guid idPublico, CancellationToken cancellationToken = default);
    Task<ApiResponse<ArchivoDescarga>> GenerarPdfAsync(Guid idPublico, FormatoPdfComprobante formato, CancellationToken cancellationToken = default);
}

/// <inheritdoc />
[SuppressMessage("SonarAnalyzer.CSharp", "S107", Justification = "Constructor receives cohesive authentication dependencies through dependency injection.")]
public sealed class GuiasRemisionService(IRepositorioGuiasRemision guias, IRepositorioSeries series, IRepositorioComprobantes comprobantes, ICredencialesSunat credenciales, IGeneradorGreXml generador, IServicioGreSunat sunat, IAlmacenamientoArchivos almacenamiento, IGeneradorPdfGuiaRemision generadorPdf, ICatalogosSunat catalogos, IUbigeos ubigeos, IRepositorioEmpresas empresas, ISuscripcionesService suscripciones, IRegistroAuditoria auditoria, TimeProvider reloj) : IGuiasRemisionService
{
    /// <inheritdoc />
    public async Task<ApiResponse<GuiaRemisionDetalle>> CrearPublicoAsync(int empresaId, DatosGuiaRemision datos, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(datos?.ClaveIdempotencia))
        {
            return ApiResponse<GuiaRemisionDetalle>.Invalid("claveIdempotencia", AppResponseMessages.PublicApi.GuideIdempotencyRequired, AppResponseCodes.Messages.PublicApi.GuideIdempotencyRequired);
        }

        return await CrearAsync(empresaId, datos, cancellationToken);
    }

#pragma warning disable S1192
    private const string Mensaje = AppResponseMessages.SharedErrors.GuideNotFound;
#pragma warning restore S1192

    /// <inheritdoc />
#pragma warning disable S3776
    public async Task<ApiResponse<GuiaRemisionDetalle>> CrearAsync(int empresaId, DatosGuiaRemision datos, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        ArgumentNullException.ThrowIfNull(datos);
        if (empresaId <= 0)
        {
            return ApiResponse<GuiaRemisionDetalle>.Invalid("empresa", AppResponseMessages.BusinessErrors.Validation050, AppResponseCodes.Messages.BusinessErrors.Validation050);
        }

        if (datos.Tipo is not (TipoGuiaRemision.Remitente or TipoGuiaRemision.Transportista))
        {
            return ApiResponse<GuiaRemisionDetalle>.Invalid("tipo", AppResponseMessages.BusinessErrors.Validation051, AppResponseCodes.Messages.BusinessErrors.Validation051);
        }

        var serie = datos.Serie?.Trim().ToUpperInvariant();
        var prefijo = datos.Tipo == TipoGuiaRemision.Remitente ? "T" : "V";
        if (string.IsNullOrWhiteSpace(serie) || serie.Length != 4 || !serie.StartsWith(prefijo, StringComparison.Ordinal))
        {
            return ApiResponse<GuiaRemisionDetalle>.Invalid("serie", AppResponseMessages.ValidationDetails.GuideSeriesPrefix(prefijo), AppResponseCodes.Messages.ValidationDetails.GuideSeriesPrefix);
        }

        // Idempotencia: si ya se registró una guía con la misma clave (doble clic, reintento por corte de red), se
        // devuelve esa misma guía en lugar de crear otra y consumir un número de la serie.
        var clave = datos.ClaveIdempotencia?.Trim();
        if (clave is { Length: > 80 })
        {
            return ApiResponse<GuiaRemisionDetalle>.Invalid("claveIdempotencia", AppResponseMessages.BusinessErrors.Validation009, AppResponseCodes.Messages.BusinessErrors.Validation009);
        }

        var huella = string.IsNullOrWhiteSpace(clave) ? null : RequestFingerprint.Calculate(datos);
        if (!string.IsNullOrWhiteSpace(clave))
        {
            var existente = await guias.ObtenerPorClaveAsync(clave, cancellationToken);
            if (existente is not null)
            {
                return existente.HuellaIdempotencia == huella ? ApiResponse<GuiaRemisionDetalle>.Ok(Mapear(existente), AppResponseMessages.DocumentOperations.GuideCreated, AppResponseCodes.Messages.DocumentOperations.GuideCreated) : ApiResponse<GuiaRemisionDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict019, AppResponseCodes.Messages.BusinessErrors.Conflict019);
            }
        }

        var empresa = await empresas.ObtenerAsync(empresaId, cancellationToken);
        if (empresa is null)
        {
            return ApiResponse<GuiaRemisionDetalle>.NotFound(AppResponseMessages.BusinessErrors.NotFound004, AppResponseCodes.Messages.BusinessErrors.NotFound004);
        }

        var permitido = await suscripciones.PuedeEmitirAsync(empresaId, cancellationToken);
        if (!permitido.Status)
        {
            return ApiResponse<GuiaRemisionDetalle>.Forbidden(permitido.Message, permitido.MessageCode);
        }

        var ahora = HoraPeru.Ahora(reloj);
        var hoy = DateOnly.FromDateTime(ahora);
        var errores = ReglasGuiaRemision.Validar(datos, hoy, empresa.Ruc);
        var esRemitente = datos.Tipo == TipoGuiaRemision.Remitente;
        if (esRemitente && !errores.ContainsKey("motivoTraslado")
            && !await catalogos.EsValidoAsync(ReglasGuiaRemision.CatalogoMotivo, datos.MotivoTraslado.Trim(), hoy, cancellationToken))
        {
            errores.AddError("motivoTraslado", AppResponseMessages.BusinessErrors.Validation052, AppResponseCodes.Messages.BusinessErrors.Validation052);
        }

        foreach (var (campo, punto, texto) in new[] { ("partida.ubigeo", datos.Partida, AppResponseMessages.ValidationFragments.Departure), ("llegada.ubigeo", datos.Llegada, AppResponseMessages.ValidationFragments.Arrival) })
        {
            if (!errores.ContainsKey(campo) && await ubigeos.ObtenerAsync(punto.Ubigeo.Trim(), cancellationToken) is null)
            {
                errores.AddError(campo, AppResponseMessages.Dynamic.DistrictNotFound(texto), AppResponseCodes.Messages.Dynamic.DistrictNotFound);
            }
        }

        if (errores.Count > 0)
        {
            return ApiResponse<GuiaRemisionDetalle>.Invalid(errores);
        }

        var requiereVehiculo = ReglasGuiaRemision.RequiereVehiculo(datos);
        var requiereTransportista = ReglasGuiaRemision.RequiereTransportista(datos);
        var requiereEstablecimientos = ReglasGuiaRemision.RequiereEstablecimientos(datos);

        var tipoDocumento = ((byte)datos.Tipo).ToString("00", System.Globalization.CultureInfo.InvariantCulture);
        var serieConfigurada = await series.ObtenerAsync(tipoDocumento, serie, cancellationToken);
        if (serieConfigurada is null || !serieConfigurada.Activo)
        {
            return ApiResponse<GuiaRemisionDetalle>.Invalid("serie", AppResponseMessages.BusinessErrors.Validation053, AppResponseCodes.Messages.BusinessErrors.Validation053);
        }

        // En los motivos 02, 04, 07 y 18 el destinatario es la propia empresa (SUNAT ERR-2554).
        var destinatario = ReglasGuiaRemision.DestinatarioEsLaEmpresa(datos)
            ? new ParteGuiaRemision(TipoDocumentoIdentidad.Ruc, empresa.Ruc, empresa.RazonSocial)
            : datos.Destinatario;
        var proveedor = ReglasGuiaRemision.RequiereProveedor(datos) ? datos.Proveedor : null;
        var comprador = ReglasGuiaRemision.RequiereComprador(datos) ? datos.Comprador : null;
        var remitente = esRemitente ? null : datos.Remitente;
        var pagaTercero = !esRemitente && datos.PagadorFlete?.Trim() == ReglasGuiaRemision.PagaTercero;
        var conductor = requiereVehiculo ? datos.Conductor : null;

        string pagadorFlete;
        if (pagaTercero)
        {
            pagadorFlete = esRemitente ? null : ReglasGuiaRemision.PagaTercero;
        }
        else
        {
            pagadorFlete = esRemitente ? null : ReglasGuiaRemision.PagaRemitente;
        }

        string transportistaRegistroMtc;
        if (esRemitente)
        {
            transportistaRegistroMtc = requiereTransportista
                ? Limpio(datos.Transportista.RegistroMtc)?.ToUpperInvariant()
                : null;
        }
        else
        {
            transportistaRegistroMtc = requiereTransportista
                ? Limpio(datos.Transportista.RegistroMtc)?.ToUpperInvariant()
                : (Limpio(datos.RegistroMtc)?.ToUpperInvariant());
        }

        var guia = new GuiaRemision
        {
            EmpresaId = empresaId,
            Tipo = datos.Tipo,
            Serie = serie,
            FechaEmision = ahora,
            FechaInicioTraslado = datos.FechaInicioTraslado,
            MotivoTraslado = esRemitente ? datos.MotivoTraslado.Trim() : string.Empty,
            DescripcionMotivo = esRemitente && datos.MotivoTraslado.Trim() == ReglasGuiaRemision.MotivoOtros ? datos.DescripcionMotivo.Trim() : null,
            ModalidadTransporte = esRemitente ? datos.ModalidadTransporte.Trim() : string.Empty,
            VehiculoM1L = esRemitente && datos.VehiculoM1L,
            Observaciones = Limpio(datos.Observaciones),
            DestinatarioTipoDocumento = destinatario.TipoDocumento.Trim(),
            DestinatarioNumeroDocumento = destinatario.NumeroDocumento.Trim(),
            DestinatarioNombre = destinatario.Nombre.Trim(),
            ProveedorTipoDocumento = proveedor?.TipoDocumento.Trim(),
            ProveedorNumeroDocumento = proveedor?.NumeroDocumento.Trim(),
            ProveedorNombre = proveedor?.Nombre.Trim(),
            CompradorTipoDocumento = comprador?.TipoDocumento.Trim(),
            CompradorNumeroDocumento = comprador?.NumeroDocumento.Trim(),
            CompradorNombre = comprador?.Nombre.Trim(),
            RemitenteTipoDocumento = remitente?.TipoDocumento.Trim(),
            RemitenteNumeroDocumento = remitente?.NumeroDocumento.Trim(),
            RemitenteNombre = remitente?.Nombre.Trim(),
            PagadorFlete = pagadorFlete,
            PagadorTipoDocumento = pagaTercero ? datos.Pagador.TipoDocumento.Trim() : null,
            PagadorNumeroDocumento = pagaTercero ? datos.Pagador.NumeroDocumento.Trim() : null,
            PagadorNombre = pagaTercero ? datos.Pagador.Nombre.Trim() : null,
            DireccionPartida = datos.Partida.Direccion.Trim(),
            UbigeoPartida = datos.Partida.Ubigeo.Trim(),
            CodigoEstablecimientoPartida = requiereEstablecimientos ? datos.Partida.CodigoEstablecimiento.Trim() : null,
            DireccionLlegada = datos.Llegada.Direccion.Trim(),
            UbigeoLlegada = datos.Llegada.Ubigeo.Trim(),
            CodigoEstablecimientoLlegada = requiereEstablecimientos ? datos.Llegada.CodigoEstablecimiento.Trim() : null,
            TransportistaRuc = requiereTransportista ? datos.Transportista.Ruc.Trim() : null,
            TransportistaRazonSocial = requiereTransportista ? datos.Transportista.RazonSocial.Trim() : null,
            TransportistaRegistroMtc = transportistaRegistroMtc,
            VehiculoPlaca = requiereVehiculo ? ReglasGuiaRemision.NormalizarPlaca(datos.VehiculoPlaca) : null,
            ConductorTipoDocumento = conductor?.TipoDocumento.Trim(),
            ConductorNumeroDocumento = conductor?.NumeroDocumento.Trim().ToUpperInvariant(),
            ConductorNombres = conductor?.Nombres.Trim(),
            ConductorApellidos = conductor?.Apellidos.Trim(),
            ConductorLicencia = conductor?.Licencia.Trim().ToUpperInvariant(),
            ClaveIdempotencia = string.IsNullOrWhiteSpace(clave) ? null : clave,
            HuellaIdempotencia = huella,
            PesoBruto = datos.PesoBruto,
            UnidadPeso = datos.UnidadPeso.Trim().ToUpperInvariant(),
            Items = [.. datos.Items.Select((x, i) => new GuiaRemisionItem { EmpresaId = empresaId, Orden = (short)(i + 1), Codigo = Limpio(x.Codigo), Descripcion = x.Descripcion.Trim(), UnidadMedida = Limpio(x.UnidadMedida)?.ToUpperInvariant() ?? "NIU", Cantidad = x.Cantidad })],
            Documentos = [.. (datos.Documentos ?? []).Select((x, i) => new GuiaRemisionDocumento { EmpresaId = empresaId, Orden = (short)(i + 1), TipoDocumento = x.TipoDocumento.Trim(), Numero = x.Numero.Trim().ToUpperInvariant(), RucEmisor = Limpio(x.RucEmisor) })]
        };
        await using var transaccion = await comprobantes.IniciarTransaccionAsync(cancellationToken);
        await comprobantes.BloquearCuentaAsync(empresa.CuentaId, cancellationToken);
        if (!string.IsNullOrWhiteSpace(clave) && await guias.ObtenerPorClaveAsync(clave, cancellationToken) is { } repetida)
        {
            return repetida.HuellaIdempotencia == huella ? ApiResponse<GuiaRemisionDetalle>.Ok(Mapear(repetida), AppResponseMessages.DocumentOperations.GuideCreated, AppResponseCodes.Messages.DocumentOperations.GuideCreated) : ApiResponse<GuiaRemisionDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict019, AppResponseCodes.Messages.BusinessErrors.Conflict019);
        }

        permitido = await suscripciones.PuedeEmitirAsync(empresaId, cancellationToken);
        if (!permitido.Status)
        {
            return ApiResponse<GuiaRemisionDetalle>.Forbidden(permitido.Message, permitido.MessageCode);
        }

        guia.Numero = await series.TomarSiguienteNumeroAsync(serieConfigurada.Id, cancellationToken);
        guias.Agregar(guia);
        if (!await guias.GuardarCambiosAsync(cancellationToken))
        {
            return ApiResponse<GuiaRemisionDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict020, AppResponseCodes.Messages.BusinessErrors.Conflict020);
        }

        await auditoria.RegistrarOperacionAsync(AccionesAuditoria.GuiaRemisionEmitida, empresaId, nameof(GuiaRemision), guia.IdPublico.ToString(), new { guia.Tipo, guia.Serie, guia.Numero }, cancellationToken);
        await transaccion.ConfirmarAsync(cancellationToken);
        return ApiResponse<GuiaRemisionDetalle>.Ok(Mapear(guia), AppResponseMessages.DocumentOperations.GuideCreated, AppResponseCodes.Messages.DocumentOperations.GuideCreated);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<Pagina<GuiaRemisionResumen>>> BuscarAsync(TipoGuiaRemision? tipo, EstadoGuiaRemision? estado, DateOnly? desde, DateOnly? hasta, string buscar, int pagina, int tamano, CancellationToken cancellationToken = default)
    {
        pagina = Math.Max(1, pagina);
        tamano = Math.Clamp(tamano, 1, 100);
        var (items, total) = await guias.BuscarAsync(tipo, estado, desde, hasta, buscar, pagina, tamano, cancellationToken);
        return ApiResponse<Pagina<GuiaRemisionResumen>>.Ok(new Pagina<GuiaRemisionResumen>([.. items.Select(x => new GuiaRemisionResumen(x.IdPublico, x.Tipo, x.Serie, x.Numero, x.FechaInicioTraslado, x.DestinatarioNombre, x.Estado, x.SunatMensaje))], total, pagina, tamano), AppResponseMessages.DocumentOperations.GuidesListed, AppResponseCodes.Messages.DocumentOperations.GuidesListed);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<GuiaRemisionDetalle>> ObtenerAsync(Guid idPublico, CancellationToken cancellationToken = default)
    {
        var guia = await guias.ObtenerAsync(idPublico, cancellationToken);
        return guia is null ? ApiResponse<GuiaRemisionDetalle>.NotFound(Mensaje, AppResponseCodes.Messages.SharedErrors.GuideNotFound) : ApiResponse<GuiaRemisionDetalle>.Ok(Mapear(guia), AppResponseMessages.DocumentOperations.GuideRetrieved, AppResponseCodes.Messages.DocumentOperations.GuideRetrieved);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<GuiaRemisionDetalle>> EnviarAsync(Guid idPublico, CancellationToken cancellationToken = default)
    {
        var guia = await guias.ObtenerParaEnviarAsync(idPublico, cancellationToken);
        if (guia is null)
        {
            return ApiResponse<GuiaRemisionDetalle>.NotFound(AppResponseMessages.BusinessErrors.NotFound011, AppResponseCodes.Messages.BusinessErrors.NotFound011);
        }

        if (guia.Estado is EstadoGuiaRemision.Aceptada or EstadoGuiaRemision.AceptadaConObservaciones)
        {
            return ApiResponse<GuiaRemisionDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict021, AppResponseCodes.Messages.BusinessErrors.Conflict021);
        }

        using var acceso = await credenciales.ObtenerAsync(guia.Empresa, cancellationToken);
        if (acceso is null)
        {
            return ApiResponse<GuiaRemisionDetalle>.Conflict(AppResponseMessages.BusinessErrors.Conflict022, AppResponseCodes.Messages.BusinessErrors.Conflict022);
        }

        RespuestaSunat respuesta;
        if (!string.IsNullOrWhiteSpace(guia.TicketSunat))
        {
            respuesta = await sunat.ConsultarAsync(guia.Empresa, guia.TicketSunat, acceso, cancellationToken);
        }
        else
        {
            var documento = generador.GenerarFirmado(guia, guia.Empresa, acceso.Certificado);
            guia.Estado = EstadoGuiaRemision.Enviada;
            guia.FechaEnvio = reloj.GetUtcNow().UtcDateTime;
            guia.IntentosEnvio++;
            guia.RutaXml = $"{guia.Empresa.Ruc}/gre/{documento.NombreArchivo}.xml";
            guia.CodigoHash = documento.Hash;
            await almacenamiento.GuardarAsync(guia.RutaXml, documento.Xml, cancellationToken);
            respuesta = await sunat.EnviarAsync(guia.Empresa, documento, acceso, cancellationToken);
        }
        guia.SunatCodigo = respuesta.Codigo;
        guia.EnlaceQr = respuesta.EnlaceQr ?? guia.EnlaceQr;
        guia.SunatMensaje = respuesta.Mensaje;
        guia.FechaRespuesta = reloj.GetUtcNow().UtcDateTime;
        if (respuesta.Resultado == ResultadoEnvio.EnProceso)
        {
            guia.TicketSunat = respuesta.Codigo;
            guia.ProximoIntento = reloj.GetUtcNow().UtcDateTime.AddMinutes(1);
        }

        if (respuesta.Cdr is not null)
        {
            guia.RutaCdr = $"{guia.Empresa.Ruc}/gre/R-{guia.Serie}-{guia.Numero}.zip";
            await almacenamiento.GuardarAsync(guia.RutaCdr, respuesta.Cdr, cancellationToken);
        }

        guia.Estado = respuesta.Resultado switch
        {
            ResultadoEnvio.EnProceso => EstadoGuiaRemision.Enviada,
            ResultadoEnvio.Aceptado => EstadoGuiaRemision.Aceptada,
            ResultadoEnvio.AceptadoConObservaciones => EstadoGuiaRemision.AceptadaConObservaciones,
            ResultadoEnvio.Rechazado => EstadoGuiaRemision.Rechazada,
            _ => EstadoGuiaRemision.ErrorEnvio
        };
        if (guia.Estado == EstadoGuiaRemision.ErrorEnvio)
        {
            guia.ProximoIntento = reloj.GetUtcNow().UtcDateTime.AddMinutes(Math.Min(30, Math.Max(1, guia.IntentosEnvio)));
        }
        await guias.GuardarCambiosAsync(cancellationToken);

        return ApiResponse<GuiaRemisionDetalle>.Ok(Mapear(guia), AppResponseMessages.DocumentOperations.GuideProcessed, AppResponseCodes.Messages.DocumentOperations.GuideProcessed);
    }

    /// <inheritdoc />
    public Task<ApiResponse<ArchivoDescarga>> DescargarXmlAsync(Guid idPublico, CancellationToken cancellationToken = default)
    {
        return DescargarAsync(idPublico, x => x.RutaXml, "application/xml", AppResponseMessages.Availability.GuideXmlUnavailable, AppResponseCodes.Messages.Availability.GuideXmlUnavailable, cancellationToken);
    }

    /// <inheritdoc />
    public Task<ApiResponse<ArchivoDescarga>> DescargarCdrAsync(Guid idPublico, CancellationToken cancellationToken = default)
    {
        return DescargarAsync(idPublico, x => x.RutaCdr, "application/zip", AppResponseMessages.Availability.GuideCdrUnavailable, AppResponseCodes.Messages.Availability.GuideCdrUnavailable, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<ArchivoDescarga>> GenerarPdfAsync(Guid idPublico, FormatoPdfComprobante formato, CancellationToken cancellationToken = default)
    {
        var guia = await guias.ObtenerParaEnviarAsync(idPublico, cancellationToken);
        if (guia is null)
        {
            return ApiResponse<ArchivoDescarga>.NotFound(AppResponseMessages.BusinessErrors.NotFound011, AppResponseCodes.Messages.BusinessErrors.NotFound011);
        }

        var contenido = generadorPdf.Generar(guia, guia.Empresa, formato);
        var extension = formato == FormatoPdfComprobante.Ticket ? "ticket.pdf" : "pdf";
        return ApiResponse<ArchivoDescarga>.Ok(new ArchivoDescarga($"{guia.Empresa.Ruc}-{(byte)guia.Tipo:00}-{guia.Serie}-{guia.Numero}.{extension}", "application/pdf", contenido));
    }

    /// <summary>Obtiene el archivo de la guía o devuelve el código de indisponibilidad correspondiente.</summary>
    private async Task<ApiResponse<ArchivoDescarga>> DescargarAsync(Guid idPublico, Func<GuiaRemision, string> ruta, string tipoContenido, string sinArchivo, string codigoSinArchivo, CancellationToken cancellationToken)
    {
        var guia = await guias.ObtenerAsync(idPublico, cancellationToken);
        if (guia is null)
        {
            return ApiResponse<ArchivoDescarga>.NotFound(AppResponseMessages.BusinessErrors.NotFound011, AppResponseCodes.Messages.BusinessErrors.NotFound011);
        }

        var ubicacion = ruta(guia);
        if (string.IsNullOrWhiteSpace(ubicacion))
        {
            return ApiResponse<ArchivoDescarga>.Conflict(sinArchivo, codigoSinArchivo);
        }

        var contenido = await almacenamiento.LeerAsync(ubicacion, cancellationToken);
        return contenido is null
            ? ApiResponse<ArchivoDescarga>.NotFound(AppResponseMessages.BusinessErrors.NotFound012, AppResponseCodes.Messages.BusinessErrors.NotFound012)
            : ApiResponse<ArchivoDescarga>.Ok(new ArchivoDescarga(Path.GetFileName(ubicacion), tipoContenido, contenido));
    }

    private static string Limpio(string valor)
    {
        return string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
    }

    private static ParteGuiaRemision Parte(string tipo, string numero, string nombre)
    {
        return string.IsNullOrWhiteSpace(numero) ? null : new ParteGuiaRemision(tipo, numero, nombre);
    }

    private static GuiaRemisionDetalle Mapear(GuiaRemision x) => new()
    {
        IdPublico = x.IdPublico,
        Tipo = x.Tipo,
        Serie = x.Serie,
        Numero = x.Numero,
        FechaEmision = x.FechaEmision,
        FechaInicioTraslado = x.FechaInicioTraslado,
        MotivoTraslado = x.MotivoTraslado,
        DescripcionMotivo = x.DescripcionMotivo,
        ModalidadTransporte = x.ModalidadTransporte,
        VehiculoM1L = x.VehiculoM1L,
        Observaciones = x.Observaciones,
        Destinatario = Parte(x.DestinatarioTipoDocumento, x.DestinatarioNumeroDocumento, x.DestinatarioNombre),
        Proveedor = Parte(x.ProveedorTipoDocumento, x.ProveedorNumeroDocumento, x.ProveedorNombre),
        Comprador = Parte(x.CompradorTipoDocumento, x.CompradorNumeroDocumento, x.CompradorNombre),
        Remitente = Parte(x.RemitenteTipoDocumento, x.RemitenteNumeroDocumento, x.RemitenteNombre),
        PagadorFlete = x.PagadorFlete,
        Pagador = Parte(x.PagadorTipoDocumento, x.PagadorNumeroDocumento, x.PagadorNombre),
        Partida = new PuntoGuiaRemision(x.UbigeoPartida, x.DireccionPartida, x.CodigoEstablecimientoPartida),
        Llegada = new PuntoGuiaRemision(x.UbigeoLlegada, x.DireccionLlegada, x.CodigoEstablecimientoLlegada),
        Transportista = x.TransportistaRuc is null && x.TransportistaRegistroMtc is null
            ? null
            : new TransportistaGuiaRemision(x.TransportistaRuc, x.TransportistaRazonSocial, x.TransportistaRegistroMtc),
        VehiculoPlaca = x.VehiculoPlaca,
        Conductor = x.ConductorNumeroDocumento is null
            ? null
            : new ConductorGuiaRemision(x.ConductorTipoDocumento, x.ConductorNumeroDocumento, x.ConductorNombres, x.ConductorApellidos, x.ConductorLicencia),
        Documentos = [.. x.Documentos.OrderBy(d => d.Orden).Select(d => new DocumentoRelacionadoGuia(d.TipoDocumento, d.Numero, d.RucEmisor))],
        Items = [.. x.Items.OrderBy(i => i.Orden).Select(i => new DatosItemGuiaRemision(i.Codigo, i.Descripcion, i.UnidadMedida, i.Cantidad))],
        PesoBruto = x.PesoBruto,
        UnidadPeso = x.UnidadPeso,
        Estado = x.Estado,
        SunatCodigo = x.SunatCodigo,
        SunatMensaje = x.SunatMensaje,
        FechaEnvio = x.FechaEnvio,
        TieneXml = !string.IsNullOrWhiteSpace(x.RutaXml),
        TieneCdr = !string.IsNullOrWhiteSpace(x.RutaCdr),
        EnlaceQr = x.EnlaceQr
    };
}