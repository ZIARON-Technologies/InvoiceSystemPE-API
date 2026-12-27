using InvoiceSystemPE.Common;
using InvoiceSystemPE.Application.Comprobantes;
using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Sunat;
using System.Globalization;
using System.Text;

namespace InvoiceSystemPE.Application.Panel;

/// <summary>Indicadores y reportes de ventas de la empresa activa.</summary>
public interface IPanelService
{
    /// <summary>Obtiene los indicadores operativos de la empresa activa.</summary>
    Task<ApiResponse<PanelEmpresa>> ObtenerEmpresaAsync(int empresaId, CancellationToken cancellationToken = default);

    /// <summary>Obtiene la vista central de todas las empresas permitidas para el usuario.</summary>
    Task<ApiResponse<IReadOnlyList<ResumenEmpresaPanel>>> ObtenerMultiempresaAsync(Guid usuarioIdPublico, CancellationToken cancellationToken = default);

    /// <summary>Obtiene ventas de un período para visualizar o exportar.</summary>
    Task<ApiResponse<ReporteVentas>> ObtenerReporteVentasAsync(int empresaId, DateOnly desde, DateOnly hasta, FiltroReporteVentas filtro = null, CancellationToken cancellationToken = default);

    /// <summary>Genera un CSV UTF-8 que Excel puede abrir, sin introducir una dependencia de licencia comercial.</summary>
    Task<ApiResponse<ArchivoReporte>> ExportarVentasAsync(int empresaId, DateOnly desde, DateOnly hasta, FiltroReporteVentas filtro = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Genera el archivo de reemplazo de la propuesta del Registro de Ventas e Ingresos Electrónico (SIRE) de un mes.
    /// </summary>
    Task<ApiResponse<ArchivoReporte>> ExportarSireAsync(int empresaId, DateOnly desde, DateOnly hasta, CancellationToken cancellationToken = default);
}

/// <summary>Datos que alimentan el panel de una empresa.</summary>
public sealed record PanelEmpresa(decimal VentasHoy, decimal VentasMes, int EmitidosHoy, int Pendientes, int Rechazados, IReadOnlyList<VentaDiariaPanel> VentasSemana, IReadOnlyList<ComprobantePanel> UltimosComprobantes, IReadOnlyList<AlertaPanel> Alertas)
{
    /// <summary>Ventas netas en soles de ayer, para comparar con hoy.</summary>
    public decimal VentasAyer { get; init; }

    /// <summary>Ventas netas del mes en dólares (no se mezclan con los soles).</summary>
    public decimal VentasMesDolares { get; init; }

    /// <summary>Comprobantes del mes por tipo (emitidos, sin contar rechazados ni anulados).</summary>
    public IReadOnlyList<ConteoTipoPanel> PorTipo { get; init; } = [];

    /// <summary>Comprobantes anulados en el mes.</summary>
    public int Anulados { get; init; }
}

/// <summary>Cantidad e importe del mes de un tipo de comprobante.</summary>
/// <param name="TipoDocumento">Catálogo 01.</param>
/// <param name="Nombre">Nombre del tipo.</param>
/// <param name="Cantidad">Comprobantes aceptados del tipo.</param>
/// <param name="Total">Importe en soles (sin signo).</param>
public sealed record ConteoTipoPanel(string TipoDocumento, string Nombre, int Cantidad, decimal Total);

/// <summary>Venta aceptada por día, en la moneda original cuando es PEN.</summary>
public sealed record VentaDiariaPanel(DateOnly Fecha, decimal Total);

/// <summary>Comprobante reciente del panel.</summary>
public sealed record ComprobantePanel(Guid IdPublico, string TipoDocumento, string SerieNumero, DateTime FechaEmision, string ClienteNombre, string ClienteNumeroDocumento, string Moneda, decimal Total, EstadoComprobante Estado)
{
    /// <summary>Nombre del tipo ("Factura electrónica").</summary>
    public string TipoNombre { get; init; }

    /// <summary>Anulación pedida, notas que lo modifican y, en una nota, el comprobante que modifica.</summary>
    public SituacionComprobante Situacion { get; init; }
}

/// <summary>Alerta operativa no intrusiva para el panel.</summary>
public sealed record AlertaPanel(string Tipo, string Titulo, string Mensaje, string Ruta, string TitleCode = null, string MessageCode = null);

/// <summary>Empresa en la vista centralizada de un usuario.</summary>
public sealed record ResumenEmpresaPanel(Guid IdPublico, string Ruc, string RazonSocial, decimal VentasMes, int Emitidos, int Pendientes, int Rechazados, DateTime? CertificadoVence, IReadOnlyList<AlertaPanel> Alertas);

/// <summary>Reporte de comprobantes de una empresa por período.</summary>
public sealed record ReporteVentas(DateOnly Desde, DateOnly Hasta, decimal TotalAceptado, int Emitidos, int Pendientes, int Rechazados, IReadOnlyList<FilaReporteVentas> Comprobantes)
{
    /// <summary>Ventas netas en dólares del período (la nota de crédito resta).</summary>
    public decimal TotalDolares { get; init; }

    /// <summary>Comprobantes anulados del período.</summary>
    public int Anulados { get; init; }
}

/// <summary>Filtros opcionales del reporte de ventas.</summary>
/// <param name="TipoDocumento">Catálogo 01; vacío: todos.</param>
/// <param name="Estado">Estado; <c>null</c>: todos.</param>
public sealed record FiltroReporteVentas(string TipoDocumento = null, EstadoComprobante? Estado = null);

/// <summary>Fila visible/exportable de una venta.</summary>
public sealed record FilaReporteVentas(string Fecha, string TipoDocumento, string SerieNumero, string Cliente, string DocumentoCliente, string Moneda, decimal Total, EstadoComprobante Estado, string MensajeSunat)
{
    /// <summary>Identificador público, para abrir el comprobante.</summary>
    public Guid IdPublico { get; init; }

    /// <summary>Nombre del tipo ("Nota de crédito electrónica").</summary>
    public string TipoNombre { get; init; }

    /// <summary>Estado en palabras del usuario.</summary>
    public string EstadoNombre { get; init; }

    /// <summary>Importe que suma a las ventas: negativo en la nota de crédito; cero si no fue aceptado.</summary>
    public decimal ImporteNeto { get; init; }

    /// <summary>En una nota: el comprobante que modifica.</summary>
    public string DocumentoModificado { get; init; }
}

/// <summary>Archivo generado para descargar desde la API.</summary>
public sealed record ArchivoReporte(string Nombre, string TipoContenido, byte[] Contenido);

/// <inheritdoc />
public sealed class PanelService(IRepositorioPanel panel, IRepositorioEmpresas empresas, IRepositorioComprobantes comprobantesRepositorio, IRegistroAuditoria auditoria, TimeProvider reloj) : IPanelService
{
    private const int DiasSemana = 7;
    private const int MaximoRecientes = 8;
    private const int DiasAlertaCertificado = 30;

    /// <inheritdoc />
    public async Task<ApiResponse<PanelEmpresa>> ObtenerEmpresaAsync(int empresaId, CancellationToken cancellationToken = default)
    {
        var ahora = HoraPeru.Ahora(reloj);
        var hoy = DateOnly.FromDateTime(ahora);
        var inicioMes = new DateOnly(hoy.Year, hoy.Month, 1);
        var inicioSemana = hoy.AddDays(-(DiasSemana - 1));
        // Se lee desde lo más antiguo que se necesite: el mes, la semana o ayer (el día 1, ayer es del mes anterior).
        var desde = new[] { inicioMes, inicioSemana, hoy.AddDays(-1) }.Min();
        var leidos = await panel.ListarComprobantesAsync(empresaId, desde.ToDateTime(TimeOnly.MinValue), hoy.AddDays(1).ToDateTime(TimeOnly.MinValue), cancellationToken);
        var comprobantes = leidos.Where(c => DateOnly.FromDateTime(c.FechaEmision) >= inicioMes).ToList();
        var ventas = leidos.Where(c => EsAceptado(c) && c.Moneda == Moneda.Soles).ToList();
        decimal VentasDel(DateOnly fecha) => ventas.Where(c => DateOnly.FromDateTime(c.FechaEmision) == fecha).Sum(Neto);
        var deHoy = comprobantes.Where(c => DateOnly.FromDateTime(c.FechaEmision) == hoy).ToList();

        var recientes = comprobantes.Take(MaximoRecientes).ToList();
        var situaciones = comprobantesRepositorio is null
            ? []
            : await comprobantesRepositorio.ObtenerSituacionAsync(recientes.Select(c => c.Id).ToList(), cancellationToken);
        var ventasSemana = Enumerable.Range(0, DiasSemana).Select(d => inicioSemana.AddDays(d))
            .Select(fecha => new VentaDiariaPanel(fecha, VentasDel(fecha)))
            .ToList();
        var porTipo = comprobantes.Where(EsAceptado)
            .GroupBy(c => c.TipoDocumento)
            .OrderBy(g => g.Key)
            .Select(g => new ConteoTipoPanel(g.Key, TextosComprobante.Tipo(g.Key), g.Count(), g.Where(c => c.Moneda == Moneda.Soles).Sum(c => c.Total)))
            .ToList();

        var resultado = new PanelEmpresa(
            VentasDel(hoy),
            ventas.Where(c => DateOnly.FromDateTime(c.FechaEmision) >= inicioMes).Sum(Neto),
            deHoy.Count,
            comprobantes.Count(EsPendiente), comprobantes.Count(c => c.Estado == EstadoComprobante.Rechazado),
            ventasSemana,
            recientes.Select(c => MapearComprobante(c) with { Situacion = TextosComprobante.Situacion(c.Estado, c.DocumentoModificado, situaciones.GetValueOrDefault(c.Id)) }).ToList(),
            CrearAlertas(comprobantes, null, hoy))
        {
            VentasAyer = VentasDel(hoy.AddDays(-1)),
            VentasMesDolares = comprobantes.Where(c => EsAceptado(c) && c.Moneda != Moneda.Soles).Sum(Neto),
            PorTipo = porTipo,
            Anulados = comprobantes.Count(c => c.Estado == EstadoComprobante.Anulado)
        };

        return ApiResponse<PanelEmpresa>.Ok(resultado, AppResponseMessages.EndpointOperations.PanelObtenerEmpresa, AppResponseCodes.Messages.EndpointOperations.PanelObtenerEmpresa);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<ResumenEmpresaPanel>>> ObtenerMultiempresaAsync(Guid usuarioIdPublico, CancellationToken cancellationToken = default)
    {
        var hoy = DateOnly.FromDateTime(HoraPeru.Ahora(reloj));
        var desde = new DateOnly(hoy.Year, hoy.Month, 1).ToDateTime(TimeOnly.MinValue);
        var hasta = hoy.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var resumenes = await panel.ListarResumenMultiempresaAsync(usuarioIdPublico, desde, hasta, cancellationToken);
        var resultado = resumenes.Select(e => new ResumenEmpresaPanel(e.EmpresaIdPublico, e.Ruc, e.RazonSocial,
            e.TotalVentas, e.Emitidos, e.Pendientes, e.Rechazados, e.CertificadoVence,
            CrearAlertas([], e.CertificadoVence, hoy))).ToList();

        return ApiResponse<IReadOnlyList<ResumenEmpresaPanel>>.Ok(resultado, AppResponseMessages.EndpointOperations.PanelObtenerMultiempresa, AppResponseCodes.Messages.EndpointOperations.PanelObtenerMultiempresa);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<ReporteVentas>> ObtenerReporteVentasAsync(int empresaId, DateOnly desde, DateOnly hasta, FiltroReporteVentas filtro = null, CancellationToken cancellationToken = default)
    {
        if (hasta < desde)
        {
            return ApiResponse<ReporteVentas>.Invalid("hasta", AppResponseMessages.BusinessErrors.Validation063, AppResponseCodes.Messages.BusinessErrors.Validation063);
        }

        if (desde.AddMonths(13) <= hasta)
        {
            return ApiResponse<ReporteVentas>.Invalid("desde", AppResponseMessages.BusinessErrors.Validation064, AppResponseCodes.Messages.BusinessErrors.Validation064);
        }

        var leidos = await panel.ListarComprobantesAsync(empresaId, desde.ToDateTime(TimeOnly.MinValue), hasta.AddDays(1).ToDateTime(TimeOnly.MinValue), cancellationToken);
        var tipo = TextHelper.Clean(filtro?.TipoDocumento);
        var comprobantes = leidos
            .Where(c => tipo is null || c.TipoDocumento == tipo)
            .Where(c => filtro?.Estado is null || c.Estado == filtro.Estado
                || (filtro.Estado == EstadoComprobante.Aceptado && c.Estado == EstadoComprobante.AceptadoConObservaciones)
                || (filtro.Estado == EstadoComprobante.PendienteEnvio && EsPendiente(c)))
            .ToList();
        var filas = comprobantes.Select(MapearFilaReporte).ToList();
        var reporte = new ReporteVentas(desde, hasta,
            comprobantes.Where(c => EsAceptado(c) && c.Moneda == Moneda.Soles).Sum(Neto), comprobantes.Count,
            comprobantes.Count(EsPendiente), comprobantes.Count(c => c.Estado == EstadoComprobante.Rechazado), filas)
        {
            TotalDolares = comprobantes.Where(c => EsAceptado(c) && c.Moneda != Moneda.Soles).Sum(Neto),
            Anulados = comprobantes.Count(c => c.Estado == EstadoComprobante.Anulado)
        };

        return ApiResponse<ReporteVentas>.Ok(reporte, AppResponseMessages.EndpointOperations.PanelObtenerVentas, AppResponseCodes.Messages.EndpointOperations.PanelObtenerVentas);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<ArchivoReporte>> ExportarVentasAsync(int empresaId, DateOnly desde, DateOnly hasta, FiltroReporteVentas filtro = null, CancellationToken cancellationToken = default)
    {
        var reporte = await ObtenerReporteVentasAsync(empresaId, desde, hasta, filtro, cancellationToken);
        if (!reporte.Status)
        {
            return ApiResponse<ArchivoReporte>.Invalid(reporte.FieldErrors, reporte.MessageCode, reporte.MessageCodes);
        }

        // Excel en español: separador ";" y tipos y estados en palabras; "Importe neto" resta las notas de crédito.
        var contenido = new StringBuilder("\uFEFFFecha;Tipo;Comprobante;Modifica a;Cliente;Documento;Moneda;Total;Importe neto;Estado;Mensaje SUNAT\r\n");
        foreach (var fila in reporte.Value.Comprobantes)
        {
            contenido.AppendLine(string.Join(';', Escapar(fila.Fecha), Escapar(fila.TipoNombre), Escapar(fila.SerieNumero), Escapar(fila.DocumentoModificado),
                Escapar(fila.Cliente), Escapar(fila.DocumentoCliente), Escapar(fila.Moneda), fila.Total.ToString("0.00", CultureInfo.InvariantCulture),
                fila.ImporteNeto.ToString("0.00", CultureInfo.InvariantCulture), Escapar(fila.EstadoNombre), Escapar(fila.MensajeSunat)));
        }

        var nombre = $"ventas_{desde:yyyy-MM-dd}_{hasta:yyyy-MM-dd}.csv";
        await RegistrarExportacionAsync(empresaId, "Excel de ventas", desde, hasta, cancellationToken);
        return ApiResponse<ArchivoReporte>.Ok(new ArchivoReporte(nombre, "text/csv; charset=utf-8", Encoding.UTF8.GetBytes(contenido.ToString())));
    }

    /// <inheritdoc />
    public async Task<ApiResponse<ArchivoReporte>> ExportarSireAsync(int empresaId, DateOnly desde, DateOnly hasta, CancellationToken cancellationToken = default)
    {
        if (hasta < desde || hasta.Year != desde.Year || hasta.Month != desde.Month)
        {
            return ApiResponse<ArchivoReporte>.Invalid("desde", AppResponseMessages.BusinessErrors.Validation065, AppResponseCodes.Messages.BusinessErrors.Validation065);
        }

        var empresa = await empresas.ObtenerAsync(empresaId, cancellationToken);
        if (empresa is null)
        {
            return ApiResponse<ArchivoReporte>.NotFound(AppResponseMessages.BusinessErrors.NotFound009, AppResponseCodes.Messages.BusinessErrors.NotFound009);
        }

        var inicio = new DateOnly(desde.Year, desde.Month, 1);
        var filas = await panel.ListarRegistroVentasAsync(empresaId, inicio.ToDateTime(TimeOnly.MinValue), inicio.AddMonths(1).ToDateTime(TimeOnly.MinValue), cancellationToken);
        var contenido = RegistroVentasSire.Generar(empresa.Ruc, empresa.RazonSocial, inicio, filas);
        var nombre = RegistroVentasSire.NombreArchivo(empresa.Ruc, inicio, contenido.Length > 0);
        await RegistrarExportacionAsync(empresaId, "SIRE (RVIE)", inicio, inicio.AddMonths(1).AddDays(-1), cancellationToken);

        return ApiResponse<ArchivoReporte>.Ok(new ArchivoReporte(nombre, "text/plain; charset=utf-8", new UTF8Encoding(false).GetBytes(contenido)));
    }

    /// <summary>Deja en la actividad qué reporte se exportó y de qué período.</summary>
    /// <param name="empresaId">Empresa.</param>
    /// <param name="reporte">Nombre del reporte.</param>
    /// <param name="desde">Inicio del período.</param>
    /// <param name="hasta">Fin del período.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>La tarea de la operación.</returns>
    private Task RegistrarExportacionAsync(int empresaId, string reporte, DateOnly desde, DateOnly hasta, CancellationToken cancellationToken)
    {
        return auditoria is null
            ? Task.CompletedTask
            : auditoria.RegistrarOperacionAsync(AccionesAuditoria.ReporteExportado, empresaId, null, null,
                new { Reporte = reporte, Desde = desde.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), Hasta = hasta.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) }, cancellationToken);
    }

    private static bool EsAceptado(FilaReporteComprobante comprobante) => comprobante.Estado is EstadoComprobante.Aceptado or EstadoComprobante.AceptadoConObservaciones;

    private static bool EsPendiente(FilaReporteComprobante comprobante) => comprobante.Estado is EstadoComprobante.PendienteEnvio or EstadoComprobante.Enviado or EstadoComprobante.ErrorEnvio;

    private static ComprobantePanel MapearComprobante(FilaReporteComprobante c) => new(c.IdPublico, c.TipoDocumento, $"{c.Serie}-{c.Numero:00000000}", c.FechaEmision, c.ClienteNombre, c.ClienteNumeroDocumento, c.Moneda, c.Total, c.Estado)
    {
        TipoNombre = TextosComprobante.Tipo(c.TipoDocumento)
    };

    private static FilaReporteVentas MapearFilaReporte(FilaReporteComprobante c) => new(c.FechaEmision.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), c.TipoDocumento, $"{c.Serie}-{c.Numero:00000000}", c.ClienteNombre, c.ClienteNumeroDocumento, c.Moneda, c.Total, c.Estado, c.SunatMensaje)
    {
        IdPublico = c.IdPublico,
        TipoNombre = TextosComprobante.Tipo(c.TipoDocumento),
        EstadoNombre = TextosComprobante.Estado(c.Estado),
        ImporteNeto = EsAceptado(c) ? Neto(c) : 0m,
        DocumentoModificado = c.DocumentoModificado
    };

    /// <summary>Importe con signo: la nota de crédito resta.</summary>
    /// <param name="c">Comprobante.</param>
    /// <returns>El importe.</returns>
    private static decimal Neto(FilaReporteComprobante c) => TextosComprobante.ImporteNeto(c.TipoDocumento, c.Total);

    private static List<AlertaPanel> CrearAlertas(IReadOnlyList<FilaReporteComprobante> comprobantes, DateTime? certificadoVence, DateOnly hoy)
    {
        var alertas = new List<AlertaPanel>();
        var rechazados = comprobantes.Count(c => c.Estado == EstadoComprobante.Rechazado);
        var pendientes = comprobantes.Count(EsPendiente);
        if (rechazados > 0)
        {
            alertas.Add(new AlertaPanel("error", AppResponseMessages.DashboardAlerts.RejectedTitle, AppResponseMessages.DashboardAlerts.Rejected(rechazados), Ruta(comprobantes.Where(c => c.Estado == EstadoComprobante.Rechazado), "Rechazado"), AppResponseCodes.Messages.DashboardAlerts.RejectedTitle, AppResponseCodes.Messages.DashboardAlerts.Rejected));
        }
        if (pendientes > 0)
        {
            alertas.Add(new AlertaPanel("advertencia", AppResponseMessages.DashboardAlerts.PendingTitle, AppResponseMessages.DashboardAlerts.Pending(pendientes), Ruta(comprobantes.Where(EsPendiente), "PendienteEnvio"), AppResponseCodes.Messages.DashboardAlerts.PendingTitle, AppResponseCodes.Messages.DashboardAlerts.Pending));
        }
        if (certificadoVence is { } vence)
        {
            var dias = DateOnly.FromDateTime(vence).DayNumber - hoy.DayNumber;
            if (dias is >= 0 and <= DiasAlertaCertificado)
            {
                alertas.Add(new AlertaPanel("advertencia", AppResponseMessages.DashboardAlerts.CertificateTitle, AppResponseMessages.DashboardAlerts.CertificateExpires(dias), "/configuracion/certificado", AppResponseCodes.Messages.DashboardAlerts.CertificateTitle, AppResponseCodes.Messages.DashboardAlerts.CertificateExpires));
            }
        }
        return alertas;
    }

    /// <summary>
    /// Listado al que lleva una alerta: el del tipo con más comprobantes en esa situación, ya filtrado por estado
    /// (antes iba siempre a facturas o a boletas aunque fueran notas).
    /// </summary>
    /// <param name="afectados">Comprobantes de la alerta.</param>
    /// <param name="estado">Estado para el filtro del listado.</param>
    /// <returns>La ruta.</returns>
    private static string Ruta(IEnumerable<FilaReporteComprobante> afectados, string estado)
    {
        var tipo = afectados.GroupBy(c => c.TipoDocumento).OrderByDescending(g => g.Count()).Select(g => g.Key).FirstOrDefault();
        var lista = tipo switch
        {
            TipoDocumento.Boleta => "boletas",
            TipoDocumento.NotaCredito => "notas-credito",
            TipoDocumento.NotaDebito => "notas-debito",
            _ => "facturas"
        };
        return $"/ventas/comprobantes/{lista}?estado={estado}";
    }

    private static string Escapar(string valor) => $"\"{(valor ?? string.Empty).Replace("\"", "\"\"")}\"";
}