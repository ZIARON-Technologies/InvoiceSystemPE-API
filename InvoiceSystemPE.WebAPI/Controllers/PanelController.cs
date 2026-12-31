using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Application.Panel;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.WebAPI.Security;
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
    [RequiresPermission(Permissions.ViewDocuments)]
    [ProducesResponseType<ApiResponse<CompanyPanel>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCompany(CancellationToken cancellationToken)
    {
        var operationResponse = await panel.GetCompanyAsync(CurrentCompany, cancellationToken);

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
    [HttpGet("multicompany")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<CompanyPanelSummary>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMulticompany(CancellationToken cancellationToken)
    {
        var operationResponse = await panel.GetMulticompanyAsync(CurrentUser, cancellationToken);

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
    /// <param name="from">Fecha inicial inclusiva, formato AAAA-MM-DD.</param>
    /// <param name="until">Fecha final inclusiva, formato AAAA-MM-DD.</param>
    /// <param name="documentType">Tipo (catálogo 01); vacío: todos.</param>
    /// <param name="status">Estado; vacío: todos. "Aceptado" incluye con observaciones y "SubmissionPending" lo que aún espera a SUNAT.</param>
    /// <param name="cancellationToken">Token para cancelar la consulta.</param>
    /// <returns>Totales y comprobantes del período.</returns>
    [HttpGet("sales")]
    [RequiresPermission(Permissions.ViewReports)]
    [ProducesResponseType<ApiResponse<SaleReport>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSales(DateOnly from, DateOnly until, string documentType, DocumentStatus? status, CancellationToken cancellationToken)
    {
        var operationResponse = await panel.GetSaleReportAsync(CurrentCompany, from, until, new SaleReportFilter(documentType, status), cancellationToken);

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
    /// <param name="from">Fecha inicial inclusiva, formato AAAA-MM-DD.</param>
    /// <param name="until">Fecha final inclusiva, formato AAAA-MM-DD.</param>
    /// <param name="documentType">Tipo (catálogo 01); vacío: todos.</param>
    /// <param name="status">Estado; vacío: todos.</param>
    /// <param name="cancellationToken">Token para cancelar la operación.</param>
    /// <returns>Archivo CSV descargable.</returns>
    [HttpGet("sales/export")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
    [RequiresPermission(Permissions.ViewReports)]
    public async Task<IActionResult> ExportSales(DateOnly from, DateOnly until, string documentType, DocumentStatus? status, CancellationToken cancellationToken)
    {
        var result = await panel.ExportSalesAsync(CurrentCompany, from, until, new SaleReportFilter(documentType, status), cancellationToken);
        if (result.Status)
        {
            return File(result.Value.Content, result.Value.ContentType, result.Value.Name);
        }
        else
        {
            return StatusCode(result.HttpStatusCode, result);
        }
    }

    /// <summary>
    /// Descarga el archivo de reemplazo de la propuesta del Registro de Ventas e Ingresos Electrónico (SIRE) del mes:
    /// comprobantes aceptados y anulados en el formato del Anexo N.º 3 de la R.S. 112-2021/SUNAT.
    /// </summary>
    /// <param name="from">Un día del mes (normalmente el primero).</param>
    /// <param name="until">Un día del mismo mes (normalmente el último).</param>
    /// <param name="cancellationToken">Cancela la generación.</param>
    /// <returns>Archivo TXT UTF-8 con el nombre que pide SUNAT (LE…140400…).</returns>
    [HttpGet("sales/export-sire")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    [RequiresPermission(Permissions.ViewReports)]
    public async Task<IActionResult> ExportSire(DateOnly from, DateOnly until, CancellationToken cancellationToken)
    {
        var result = await panel.ExportSireAsync(CurrentCompany, from, until, cancellationToken);

        if (result.Status)
        {
            return File(result.Value.Content, result.Value.ContentType, result.Value.Name);
        }
        else
        {
            return StatusCode(result.HttpStatusCode, result);
        }
    }
}