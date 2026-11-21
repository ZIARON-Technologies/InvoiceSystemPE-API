using System.Globalization;
using System.Text;

using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Domain.Sunat;

namespace InvoiceSystemPE.Application.Panel;

/// <summary>Indicadores y reportes de ventas de la empresa activa.</summary>
public interface IPanelService
{
    /// <summary>Obtiene los indicadores operativos de la empresa activa.</summary>
    Task<Resultado<PanelEmpresa>> ObtenerEmpresaAsync(int empresaId, CancellationToken cancellationToken = default);

    /// <summary>Obtiene la vista central de todas las empresas permitidas para el usuario.</summary>
    Task<Resultado<IReadOnlyList<ResumenEmpresaPanel>>> ObtenerMultiempresaAsync(Guid usuarioIdPublico, CancellationToken cancellationToken = default);

    /// <summary>Obtiene ventas de un período para visualizar o exportar.</summary>
    Task<Resultado<ReporteVentas>> ObtenerReporteVentasAsync(int empresaId, DateOnly desde, DateOnly hasta, CancellationToken cancellationToken = default);

    /// <summary>Genera un CSV UTF-8 que Excel puede abrir, sin introducir una dependencia de licencia comercial.</summary>
    Task<Resultado<ArchivoReporte>> ExportarVentasAsync(int empresaId, DateOnly desde, DateOnly hasta, CancellationToken cancellationToken = default);

    /// <summary>
    /// Genera el archivo de reemplazo de la propuesta del Registro de Ventas e Ingresos Electrónico (SIRE) de un mes.
    /// </summary>
    Task<Resultado<ArchivoReporte>> ExportarSireAsync(int empresaId, DateOnly desde, DateOnly hasta, CancellationToken cancellationToken = default);
}

/// <summary>Datos que alimentan el panel de una empresa.</summary>
public sealed record PanelEmpresa(decimal VentasHoy, decimal VentasMes, int EmitidosHoy, int Pendientes, int Rechazados, IReadOnlyList<VentaDiariaPanel> VentasSemana, IReadOnlyList<ComprobantePanel> UltimosComprobantes, IReadOnlyList<AlertaPanel> Alertas);

/// <summary>Venta aceptada por día, en la moneda original cuando es PEN.</summary>
public sealed record VentaDiariaPanel(DateOnly Fecha, decimal Total);

/// <summary>Comprobante reciente del panel.</summary>
public sealed record ComprobantePanel(Guid IdPublico, string TipoDocumento, string SerieNumero, DateTime FechaEmision, string ClienteNombre, string ClienteNumeroDocumento, string Moneda, decimal Total, EstadoComprobante Estado);

/// <summary>Alerta operativa no intrusiva para el panel.</summary>
public sealed record AlertaPanel(string Tipo, string Titulo, string Mensaje, string Ruta);

/// <summary>Empresa en la vista centralizada de un usuario.</summary>
public sealed record ResumenEmpresaPanel(Guid IdPublico, string Ruc, string RazonSocial, decimal VentasMes, int Emitidos, int Pendientes, int Rechazados, DateTime? CertificadoVence, IReadOnlyList<AlertaPanel> Alertas);

/// <summary>Reporte de comprobantes de una empresa por período.</summary>
public sealed record ReporteVentas(DateOnly Desde, DateOnly Hasta, decimal TotalAceptado, int Emitidos, int Pendientes, int Rechazados, IReadOnlyList<FilaReporteVentas> Comprobantes);

/// <summary>Fila visible/exportable de una venta.</summary>
public sealed record FilaReporteVentas(string Fecha, string TipoDocumento, string SerieNumero, string Cliente, string DocumentoCliente, string Moneda, decimal Total, EstadoComprobante Estado, string MensajeSunat);

/// <summary>Archivo generado para descargar desde la API.</summary>
public sealed record ArchivoReporte(string Nombre, string TipoContenido, byte[] Contenido);

/// <inheritdoc />
public sealed class PanelService(IRepositorioPanel panel, IRepositorioEmpresas empresas, TimeProvider reloj) : IPanelService
{
    private const int DiasSemana = 7;
    private const int MaximoRecientes = 8;
    private const int DiasAlertaCertificado = 30;

    /// <inheritdoc />
    public async Task<Resultado<PanelEmpresa>> ObtenerEmpresaAsync(int empresaId, CancellationToken cancellationToken = default)
    {
        var ahora = HoraPeru.Ahora(reloj);
        var hoy = DateOnly.FromDateTime(ahora);
        var inicioMes = new DateOnly(hoy.Year, hoy.Month, 1);
        var inicioSemana = hoy.AddDays(-(DiasSemana - 1));
        var comprobantes = await panel.ListarComprobantesAsync(empresaId, inicioMes.ToDateTime(TimeOnly.MinValue), hoy.AddDays(1).ToDateTime(TimeOnly.MinValue), cancellationToken);
        var aceptados = comprobantes.Where(EsAceptado).ToList();
        var deHoy = comprobantes.Where(c => DateOnly.FromDateTime(c.FechaEmision) == hoy).ToList();
        var recientes = comprobantes.Take(MaximoRecientes).Select(MapearComprobante).ToList();
        var ventasSemana = Enumerable.Range(0, DiasSemana).Select(d => inicioSemana.AddDays(d))
            .Select(fecha => new VentaDiariaPanel(fecha, aceptados.Where(c => DateOnly.FromDateTime(c.FechaEmision) == fecha && c.Moneda == "PEN").Sum(c => c.Total)))
            .ToList();
        var alertas = CrearAlertas(comprobantes, null, hoy);

        return Resultado<PanelEmpresa>.Ok(new PanelEmpresa(
            deHoy.Where(EsAceptado).Where(c => c.Moneda == "PEN").Sum(c => c.Total),
            aceptados.Where(c => c.Moneda == "PEN").Sum(c => c.Total), deHoy.Count,
            comprobantes.Count(EsPendiente), comprobantes.Count(c => c.Estado == EstadoComprobante.Rechazado),
            ventasSemana, recientes, alertas));
    }

    /// <inheritdoc />
    public async Task<Resultado<IReadOnlyList<ResumenEmpresaPanel>>> ObtenerMultiempresaAsync(Guid usuarioIdPublico, CancellationToken cancellationToken = default)
    {
        var hoy = DateOnly.FromDateTime(HoraPeru.Ahora(reloj));
        var desde = new DateOnly(hoy.Year, hoy.Month, 1).ToDateTime(TimeOnly.MinValue);
        var hasta = hoy.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var empresas = await panel.ListarResumenMultiempresaAsync(usuarioIdPublico, desde, hasta, cancellationToken);
        var resultado = empresas.Select(e => new ResumenEmpresaPanel(e.EmpresaIdPublico, e.Ruc, e.RazonSocial,
            e.TotalVentas, e.Emitidos, e.Pendientes, e.Rechazados, e.CertificadoVence,
            CrearAlertas([], e.CertificadoVence, hoy))).ToList();

        return Resultado<IReadOnlyList<ResumenEmpresaPanel>>.Ok(resultado);
    }

    /// <inheritdoc />
    public async Task<Resultado<ReporteVentas>> ObtenerReporteVentasAsync(int empresaId, DateOnly desde, DateOnly hasta, CancellationToken cancellationToken = default)
    {
        if (hasta < desde)
        {
            return Resultado<ReporteVentas>.Invalido("hasta", "La fecha final debe ser igual o posterior a la inicial.");
        }

        if (desde.AddMonths(13) <= hasta)
        {
            return Resultado<ReporteVentas>.Invalido("desde", "Elige un período de hasta 12 meses para mantener el reporte ágil.");
        }

        var comprobantes = await panel.ListarComprobantesAsync(empresaId, desde.ToDateTime(TimeOnly.MinValue), hasta.AddDays(1).ToDateTime(TimeOnly.MinValue), cancellationToken);
        var filas = comprobantes.Select(MapearFilaReporte).ToList();
        return Resultado<ReporteVentas>.Ok(new ReporteVentas(desde, hasta,
            comprobantes.Where(EsAceptado).Where(c => c.Moneda == "PEN").Sum(c => c.Total), comprobantes.Count,
            comprobantes.Count(EsPendiente), comprobantes.Count(c => c.Estado == EstadoComprobante.Rechazado), filas));
    }

    /// <inheritdoc />
    public async Task<Resultado<ArchivoReporte>> ExportarVentasAsync(int empresaId, DateOnly desde, DateOnly hasta, CancellationToken cancellationToken = default)
    {
        var reporte = await ObtenerReporteVentasAsync(empresaId, desde, hasta, cancellationToken);
        if (!reporte.Exito)
        {
            return Resultado<ArchivoReporte>.Invalido(reporte.Errores);
        }

        var contenido = new StringBuilder("\uFEFFFecha;Tipo;Comprobante;Cliente;Documento;Moneda;Total;Estado;Mensaje SUNAT\r\n");
        foreach (var fila in reporte.Valor!.Comprobantes)
        {
            contenido.AppendLine(string.Join(';', [Escapar(fila.Fecha), Escapar(fila.TipoDocumento), Escapar(fila.SerieNumero),
                Escapar(fila.Cliente), Escapar(fila.DocumentoCliente), Escapar(fila.Moneda), fila.Total.ToString("0.00", CultureInfo.InvariantCulture),
                Escapar(fila.Estado.ToString()), Escapar(fila.MensajeSunat)]));
        }

        var nombre = $"registro-ventas-{desde:yyyyMMdd}-{hasta:yyyyMMdd}.csv";
        return Resultado<ArchivoReporte>.Ok(new ArchivoReporte(nombre, "text/csv; charset=utf-8", Encoding.UTF8.GetBytes(contenido.ToString())));
    }

    /// <inheritdoc />
    public async Task<Resultado<ArchivoReporte>> ExportarSireAsync(int empresaId, DateOnly desde, DateOnly hasta, CancellationToken cancellationToken = default)
    {
        if (hasta < desde || hasta.Year != desde.Year || hasta.Month != desde.Month)
        {
            return Resultado<ArchivoReporte>.Invalido("desde", "El registro del SIRE se genera por mes: elige fechas del mismo mes.");
        }

        var empresa = await empresas.ObtenerAsync(empresaId, cancellationToken);
        if (empresa is null)
        {
            return Resultado<ArchivoReporte>.NoEncontrado("No encontramos la empresa.");
        }

        var inicio = new DateOnly(desde.Year, desde.Month, 1);
        var filas = await panel.ListarRegistroVentasAsync(empresaId, inicio.ToDateTime(TimeOnly.MinValue), inicio.AddMonths(1).ToDateTime(TimeOnly.MinValue), cancellationToken);
        var contenido = RegistroVentasSire.Generar(empresa.Ruc, empresa.RazonSocial, inicio, filas);
        var nombre = RegistroVentasSire.NombreArchivo(empresa.Ruc, inicio, contenido.Length > 0);

        return Resultado<ArchivoReporte>.Ok(new ArchivoReporte(nombre, "text/plain; charset=utf-8", new UTF8Encoding(false).GetBytes(contenido)));
    }

    private static bool EsAceptado(FilaReporteComprobante comprobante) => comprobante.Estado is EstadoComprobante.Aceptado or EstadoComprobante.AceptadoConObservaciones;

    private static bool EsPendiente(FilaReporteComprobante comprobante) => comprobante.Estado is EstadoComprobante.PendienteEnvio or EstadoComprobante.Enviado or EstadoComprobante.ErrorEnvio;

    private static ComprobantePanel MapearComprobante(FilaReporteComprobante c) => new(c.IdPublico, c.TipoDocumento, $"{c.Serie}-{c.Numero:00000000}", c.FechaEmision, c.ClienteNombre, c.ClienteNumeroDocumento, c.Moneda, c.Total, c.Estado);

    private static FilaReporteVentas MapearFilaReporte(FilaReporteComprobante c) => new(c.FechaEmision.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), c.TipoDocumento, $"{c.Serie}-{c.Numero:00000000}", c.ClienteNombre, c.ClienteNumeroDocumento, c.Moneda, c.Total, c.Estado, c.SunatMensaje);

    private static IReadOnlyList<AlertaPanel> CrearAlertas(IReadOnlyList<FilaReporteComprobante> comprobantes, DateTime? certificadoVence, DateOnly hoy)
    {
        var alertas = new List<AlertaPanel>();
        var rechazados = comprobantes.Count(c => c.Estado == EstadoComprobante.Rechazado);
        var pendientes = comprobantes.Count(EsPendiente);
        if (rechazados > 0)
        {
            alertas.Add(new AlertaPanel("error", "Comprobantes rechazados", $"Tienes {rechazados} comprobante(s) rechazado(s) que requieren revisión.", "/ventas/comprobantes/facturas"));
        }
        if (pendientes > 0)
        {
            alertas.Add(new AlertaPanel("advertencia", "Envíos pendientes", $"Hay {pendientes} comprobante(s) esperando respuesta o reintento de SUNAT.", "/ventas/comprobantes/boletas"));
        }
        if (certificadoVence is { } vence)
        {
            var dias = DateOnly.FromDateTime(vence).DayNumber - hoy.DayNumber;
            if (dias is >= 0 and <= DiasAlertaCertificado)
            {
                alertas.Add(new AlertaPanel("advertencia", "Certificado próximo a vencer", $"Tu certificado digital vence en {dias} día(s). Renuévalo para no interrumpir la emisión.", "/configuracion/certificado"));
            }
        }
        return alertas;
    }

    private static string Escapar(string valor) => $"\"{(valor ?? string.Empty).Replace("\"", "\"\"")}\"";
}