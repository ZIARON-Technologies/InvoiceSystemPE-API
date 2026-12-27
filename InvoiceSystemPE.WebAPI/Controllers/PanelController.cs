using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.WebAPI.Respuestas;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Application.Panel;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.WebAPI.Seguridad;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>Datos reales para el panel, la vista central multiempresa y los reportes de ventas.</summary>
[Authorize]
[Route("api/panel")]
public sealed class PanelController(IPanelService panel) : ApiController
{
    /// <summary>Devuelve indicadores, comprobantes recientes y alertas de la empresa activa.</summary>
    /// <param name="cancellationToken">Token para cancelar la consulta.</param>
    /// <returns>Indicadores del día, del mes y de la semana.</returns>
    [HttpGet]
    [RequierePermiso(Permisos.ComprobantesVer)]
    [ProducesResponseType<ApiResponse<PanelEmpresa>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerEmpresa(CancellationToken cancellationToken)
    {
        var operationResponse = await panel.ObtenerEmpresaAsync(EmpresaActual, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Devuelve el resumen del mes de cada empresa a la que el usuario autenticado tiene acceso.</summary>
    /// <param name="cancellationToken">Token para cancelar la consulta.</param>
    /// <returns>Totales y alertas por empresa, sin exponer empresas ajenas.</returns>
    [HttpGet("multiempresa")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<ResumenEmpresaPanel>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerMultiempresa(CancellationToken cancellationToken)
    {
        var operationResponse = await panel.ObtenerMultiempresaAsync(UsuarioActual, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Devuelve el reporte de ventas de la empresa activa en el período solicitado.</summary>
    /// <param name="desde">Fecha inicial inclusiva, formato AAAA-MM-DD.</param>
    /// <param name="hasta">Fecha final inclusiva, formato AAAA-MM-DD.</param>
    /// <param name="tipoDocumento">Tipo (catálogo 01); vacío: todos.</param>
    /// <param name="estado">Estado; vacío: todos. "Aceptado" incluye con observaciones y "PendienteEnvio" todo lo que espera a SUNAT.</param>
    /// <param name="cancellationToken">Token para cancelar la consulta.</param>
    /// <returns>Totales y comprobantes del período.</returns>
    [HttpGet("ventas")]
    [RequierePermiso(Permisos.ReportesVer)]
    [ProducesResponseType<ApiResponse<ReporteVentas>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerVentas(DateOnly desde, DateOnly hasta, string tipoDocumento, EstadoComprobante? estado, CancellationToken cancellationToken)
    {
        var operationResponse = await panel.ObtenerReporteVentasAsync(EmpresaActual, desde, hasta, new FiltroReporteVentas(tipoDocumento, estado), cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Descarga el registro de ventas en CSV UTF-8, compatible con Microsoft Excel.</summary>
    /// <param name="desde">Fecha inicial inclusiva, formato AAAA-MM-DD.</param>
    /// <param name="hasta">Fecha final inclusiva, formato AAAA-MM-DD.</param>
    /// <param name="tipoDocumento">Tipo (catálogo 01); vacío: todos.</param>
    /// <param name="estado">Estado; vacío: todos.</param>
    /// <param name="cancellationToken">Token para cancelar la operación.</param>
    /// <returns>Archivo CSV descargable.</returns>
    [HttpGet("ventas/exportar")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
    [RequierePermiso(Permisos.ReportesVer)]
    public async Task<IActionResult> ExportarVentas(DateOnly desde, DateOnly hasta, string tipoDocumento, EstadoComprobante? estado, CancellationToken cancellationToken)
    {
        var resultado = await panel.ExportarVentasAsync(EmpresaActual, desde, hasta, new FiltroReporteVentas(tipoDocumento, estado), cancellationToken);
        if (resultado.Status)
        {
            return File(resultado.Value.Contenido, resultado.Value.TipoContenido, resultado.Value.Nombre);
        }
        else
        {
            return StatusCode(resultado.HttpStatusCode, resultado);
        }
    }

    /// <summary>
    /// Descarga el archivo de reemplazo de la propuesta del Registro de Ventas e Ingresos Electrónico (SIRE) del mes:
    /// comprobantes aceptados y anulados en el formato del Anexo N.º 3 de la R.S. 112-2021/SUNAT.
    /// </summary>
    /// <param name="desde">Un día del mes (normalmente el primero).</param>
    /// <param name="hasta">Un día del mismo mes (normalmente el último).</param>
    /// <param name="cancellationToken">Cancela la generación.</param>
    /// <returns>Archivo TXT UTF-8 con el nombre que pide SUNAT (LE…140400…).</returns>
    [HttpGet("ventas/exportar-sire")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    [RequierePermiso(Permisos.ReportesVer)]
    public async Task<IActionResult> ExportarSire(DateOnly desde, DateOnly hasta, CancellationToken cancellationToken)
    {
        var resultado = await panel.ExportarSireAsync(EmpresaActual, desde, hasta, cancellationToken);

        if (resultado.Status)
        {
            return File(resultado.Value.Contenido, resultado.Value.TipoContenido, resultado.Value.Nombre);
        }
        else
        {
            return StatusCode(resultado.HttpStatusCode, resultado);
        }
    }
}