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
    /// <summary>Crea una GRE en borrador. La emisión SUNAT se completa mediante el procesador especializado.</summary>
    Task<Resultado<GuiaRemisionDetalle>> CrearAsync(int empresaId, DatosGuiaRemision datos, CancellationToken cancellationToken = default);

    /// <summary>Lista GRE de la empresa activa.</summary>
    [SuppressMessage("SonarAnalyzer.CSharp", "S107", Justification = "Constructor receives cohesive authentication dependencies through dependency injection.")]
    Task<Pagina<GuiaRemisionResumen>> BuscarAsync(TipoGuiaRemision? tipo, EstadoGuiaRemision? estado, DateOnly? desde, DateOnly? hasta, string buscar, int pagina, int tamano, CancellationToken cancellationToken = default);

    /// <summary>Obtiene el detalle de una GRE.</summary>
    Task<Resultado<GuiaRemisionDetalle>> ObtenerAsync(Guid idPublico, CancellationToken cancellationToken = default);
    Task<Resultado<GuiaRemisionDetalle>> EnviarAsync(Guid idPublico, CancellationToken cancellationToken = default);
    Task<Resultado<ArchivoDescarga>> DescargarXmlAsync(Guid idPublico, CancellationToken cancellationToken = default);
    Task<Resultado<ArchivoDescarga>> DescargarCdrAsync(Guid idPublico, CancellationToken cancellationToken = default);
    Task<Resultado<ArchivoDescarga>> GenerarPdfAsync(Guid idPublico, FormatoPdfComprobante formato, CancellationToken cancellationToken = default);
}

/// <inheritdoc />
[SuppressMessage("SonarAnalyzer.CSharp", "S107", Justification = "Constructor receives cohesive authentication dependencies through dependency injection.")]
public sealed class GuiasRemisionService(IRepositorioGuiasRemision guias, IRepositorioSeries series, IRepositorioComprobantes comprobantes, ICredencialesSunat credenciales, IGeneradorGreXml generador, IServicioGreSunat sunat, IAlmacenamientoArchivos almacenamiento, IGeneradorPdfGuiaRemision generadorPdf, ICatalogosSunat catalogos, IUbigeos ubigeos, IRepositorioEmpresas empresas, ISuscripcionesService suscripciones, IRegistroAuditoria auditoria, TimeProvider reloj) : IGuiasRemisionService
{
#pragma warning disable S1192
    private const string Mensaje = "No encontramos la guía de remisión.";
#pragma warning restore S1192

    /// <inheritdoc />
#pragma warning disable S3776
    public async Task<Resultado<GuiaRemisionDetalle>> CrearAsync(int empresaId, DatosGuiaRemision datos, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        ArgumentNullException.ThrowIfNull(datos);
        if (empresaId <= 0)
        {
            return Resultado<GuiaRemisionDetalle>.Invalido("empresa", "Selecciona una empresa activa.");
        }

        if (datos.Tipo is not (TipoGuiaRemision.Remitente or TipoGuiaRemision.Transportista))
        {
            return Resultado<GuiaRemisionDetalle>.Invalido("tipo", "El tipo de guía no es válido.");
        }

        var serie = datos.Serie?.Trim().ToUpperInvariant();
        var prefijo = datos.Tipo == TipoGuiaRemision.Remitente ? "T" : "V";
        if (string.IsNullOrWhiteSpace(serie) || serie.Length != 4 || !serie.StartsWith(prefijo, StringComparison.Ordinal))
        {
            return Resultado<GuiaRemisionDetalle>.Invalido("serie", $"La serie de la guía debe tener cuatro caracteres y empezar con {prefijo}.");
        }

        // Idempotencia: si ya se registró una guía con la misma clave (doble clic, reintento por corte de red), se
        // devuelve esa misma guía en lugar de crear otra y consumir un número de la serie.
        var clave = datos.ClaveIdempotencia?.Trim();
        if (clave is { Length: > 80 })
        {
            return Resultado<GuiaRemisionDetalle>.Invalido("claveIdempotencia", "Máximo 80 caracteres.");
        }

        var huella = string.IsNullOrWhiteSpace(clave) ? null : HuellaSolicitud.Calcular(datos);
        if (!string.IsNullOrWhiteSpace(clave))
        {
            var existente = await guias.ObtenerPorClaveAsync(clave, cancellationToken);
            if (existente is not null)
            {
                return existente.HuellaIdempotencia == huella ? Resultado<GuiaRemisionDetalle>.Ok(Mapear(existente)) : Resultado<GuiaRemisionDetalle>.Conflicto("La clave de idempotencia ya corresponde a una solicitud diferente.");
            }
        }

        var empresa = await empresas.ObtenerAsync(empresaId, cancellationToken);
        if (empresa is null)
        {
            return Resultado<GuiaRemisionDetalle>.NoEncontrado("No encontramos la empresa activa.");
        }

        var permitido = await suscripciones.PuedeEmitirAsync(empresaId, cancellationToken);
        if (!permitido.Exito)
        {
            return Resultado<GuiaRemisionDetalle>.Prohibido(permitido.Mensaje);
        }

        var ahora = HoraPeru.Ahora(reloj);
        var hoy = DateOnly.FromDateTime(ahora);
        var errores = ReglasGuiaRemision.Validar(datos, hoy, empresa.Ruc);
        var esRemitente = datos.Tipo == TipoGuiaRemision.Remitente;
        if (esRemitente && !errores.ContainsKey("motivoTraslado")
            && !await catalogos.EsValidoAsync(ReglasGuiaRemision.CatalogoMotivo, datos.MotivoTraslado.Trim(), hoy, cancellationToken))
        {
            errores["motivoTraslado"] = "El motivo de traslado no es válido.";
        }

        foreach (var (campo, punto, texto) in new[] { ("partida.ubigeo", datos.Partida, "de partida"), ("llegada.ubigeo", datos.Llegada, "de llegada") })
        {
            if (!errores.ContainsKey(campo) && await ubigeos.ObtenerAsync(punto.Ubigeo.Trim(), cancellationToken) is null)
            {
                errores[campo] = $"No encontramos el distrito del punto {texto}.";
            }
        }

        if (errores.Count > 0)
        {
            return Resultado<GuiaRemisionDetalle>.Invalido(errores);
        }

        var requiereVehiculo = ReglasGuiaRemision.RequiereVehiculo(datos);
        var requiereTransportista = ReglasGuiaRemision.RequiereTransportista(datos);
        var requiereEstablecimientos = ReglasGuiaRemision.RequiereEstablecimientos(datos);

        var tipoDocumento = ((byte)datos.Tipo).ToString("00", System.Globalization.CultureInfo.InvariantCulture);
        var serieConfigurada = await series.ObtenerAsync(tipoDocumento, serie, cancellationToken);
        if (serieConfigurada is null || !serieConfigurada.Activo)
        {
            return Resultado<GuiaRemisionDetalle>.Invalido("serie", "La serie indicada no está activa para este tipo de guía.");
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
            return repetida.HuellaIdempotencia == huella ? Resultado<GuiaRemisionDetalle>.Ok(Mapear(repetida)) : Resultado<GuiaRemisionDetalle>.Conflicto("La clave de idempotencia ya corresponde a una solicitud diferente.");
        }

        permitido = await suscripciones.PuedeEmitirAsync(empresaId, cancellationToken);
        if (!permitido.Exito)
        {
            return Resultado<GuiaRemisionDetalle>.Prohibido(permitido.Mensaje);
        }

        guia.Numero = await series.TomarSiguienteNumeroAsync(serieConfigurada.Id, cancellationToken);
        guias.Agregar(guia);
        if (!await guias.GuardarCambiosAsync(cancellationToken))
        {
            return Resultado<GuiaRemisionDetalle>.Conflicto("La guía cambió mientras se registraba.");
        }

        await auditoria.RegistrarOperacionAsync(AccionesAuditoria.GuiaRemisionEmitida, empresaId, nameof(GuiaRemision), guia.IdPublico.ToString(), new { guia.Tipo, guia.Serie, guia.Numero }, cancellationToken);
        await transaccion.ConfirmarAsync(cancellationToken);
        return Resultado<GuiaRemisionDetalle>.Ok(Mapear(guia));
    }

    /// <inheritdoc />
    public async Task<Pagina<GuiaRemisionResumen>> BuscarAsync(TipoGuiaRemision? tipo, EstadoGuiaRemision? estado, DateOnly? desde, DateOnly? hasta, string buscar, int pagina, int tamano, CancellationToken cancellationToken = default)
    {
        pagina = Math.Max(1, pagina);
        tamano = Math.Clamp(tamano, 1, 100);
        var (items, total) = await guias.BuscarAsync(tipo, estado, desde, hasta, buscar, pagina, tamano, cancellationToken);
        return new Pagina<GuiaRemisionResumen>([.. items.Select(x => new GuiaRemisionResumen(x.IdPublico, x.Tipo, x.Serie, x.Numero, x.FechaInicioTraslado, x.DestinatarioNombre, x.Estado, x.SunatMensaje))], total, pagina, tamano);
    }

    /// <inheritdoc />
    public async Task<Resultado<GuiaRemisionDetalle>> ObtenerAsync(Guid idPublico, CancellationToken cancellationToken = default)
    {
        var guia = await guias.ObtenerAsync(idPublico, cancellationToken);
        return guia is null ? Resultado<GuiaRemisionDetalle>.NoEncontrado(Mensaje) : Resultado<GuiaRemisionDetalle>.Ok(Mapear(guia));
    }

    /// <inheritdoc />
    public async Task<Resultado<GuiaRemisionDetalle>> EnviarAsync(Guid idPublico, CancellationToken cancellationToken = default)
    {
        var guia = await guias.ObtenerParaEnviarAsync(idPublico, cancellationToken);
        if (guia is null)
        {
            return Resultado<GuiaRemisionDetalle>.NoEncontrado("No encontramos la guía de remisión.");
        }

        if (guia.Estado is EstadoGuiaRemision.Aceptada or EstadoGuiaRemision.AceptadaConObservaciones)
        {
            return Resultado<GuiaRemisionDetalle>.Conflicto("La guía ya fue aceptada por SUNAT.");
        }

        using var acceso = await credenciales.ObtenerAsync(guia.Empresa, cancellationToken);
        if (acceso is null)
        {
            return Resultado<GuiaRemisionDetalle>.Conflicto("Configura el certificado digital y usuario SOL antes de enviar la guía.");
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

        return Resultado<GuiaRemisionDetalle>.Ok(Mapear(guia));
    }

    /// <inheritdoc />
    public Task<Resultado<ArchivoDescarga>> DescargarXmlAsync(Guid idPublico, CancellationToken cancellationToken = default)
    {
        return DescargarAsync(idPublico, x => x.RutaXml, "application/xml", "Esta guía todavía no tiene XML firmado.", cancellationToken);
    }

    /// <inheritdoc />
    public Task<Resultado<ArchivoDescarga>> DescargarCdrAsync(Guid idPublico, CancellationToken cancellationToken = default)
    {
        return DescargarAsync(idPublico, x => x.RutaCdr, "application/zip", "SUNAT todavía no entregó el CDR de esta guía.", cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Resultado<ArchivoDescarga>> GenerarPdfAsync(Guid idPublico, FormatoPdfComprobante formato, CancellationToken cancellationToken = default)
    {
        var guia = await guias.ObtenerParaEnviarAsync(idPublico, cancellationToken);
        if (guia is null)
        {
            return Resultado<ArchivoDescarga>.NoEncontrado("No encontramos la guía de remisión.");
        }

        var contenido = generadorPdf.Generar(guia, guia.Empresa, formato);
        var extension = formato == FormatoPdfComprobante.Ticket ? "ticket.pdf" : "pdf";
        return Resultado<ArchivoDescarga>.Ok(new ArchivoDescarga($"{guia.Empresa.Ruc}-{(byte)guia.Tipo:00}-{guia.Serie}-{guia.Numero}.{extension}", "application/pdf", contenido));
    }

    private async Task<Resultado<ArchivoDescarga>> DescargarAsync(Guid idPublico, Func<GuiaRemision, string> ruta, string tipoContenido, string sinArchivo, CancellationToken cancellationToken)
    {
        var guia = await guias.ObtenerAsync(idPublico, cancellationToken);
        if (guia is null)
        {
            return Resultado<ArchivoDescarga>.NoEncontrado("No encontramos la guía de remisión.");
        }

        var ubicacion = ruta(guia);
        if (string.IsNullOrWhiteSpace(ubicacion))
        {
            return Resultado<ArchivoDescarga>.Conflicto(sinArchivo);
        }

        var contenido = await almacenamiento.LeerAsync(ubicacion, cancellationToken);
        return contenido is null
            ? Resultado<ArchivoDescarga>.NoEncontrado("No encontramos el archivo de esta guía.")
            : Resultado<ArchivoDescarga>.Ok(new ArchivoDescarga(Path.GetFileName(ubicacion), tipoContenido, contenido));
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