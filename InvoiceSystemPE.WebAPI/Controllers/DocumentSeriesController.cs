using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Application.Series;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.WebAPI.Security;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>
/// Series de numeración de la empresa activa (F001, B001…).
/// </summary>
[Authorize]
[Route("api/series")]
public class DocumentSeriesController(IDocumentSeriesService series) : ApiController
{
    /// <summary>
    /// Cuerpo de PUT …/estado.
    /// </summary>
    public sealed record DocumentSeriesStatusRequest([property: System.Text.Json.Serialization.JsonRequired] bool Active);

    /// <summary>
    /// Series de la empresa. Quien emite necesita verlas para elegir; por eso basta el permiso de emitir o el de
    /// editar la empresa.
    /// </summary>
    /// <param name="documentType">Opcional: 01 factura, 03 boleta, 07 nota de crédito, 08 nota de débito.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet]
    [RequiresPermission(Permissions.DocumentsIssue, Permissions.NotesIssue, Permissions.DespatchAdvicesIssue, Permissions.CompanyEdit)]
    [ProducesResponseType<ApiResponse<IReadOnlyList<DocumentSeriesDetail>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List([FromQuery] string documentType, CancellationToken cancellationToken)
    {
        var response = await series.ListAsync(documentType, cancellationToken);

        if (response.Status)
        {
            return Ok(response);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
    }

    /// <summary>
    /// Tipos de comprobante que llevan serie.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet("document-types")]
    [RequiresPermission(Permissions.DocumentsIssue, Permissions.NotesIssue, Permissions.DespatchAdvicesIssue, Permissions.CompanyEdit)]
    [ProducesResponseType<ApiResponse<IReadOnlyList<CatalogOption>>>(StatusCodes.Status200OK)]
    public IActionResult DocumentTypes()
    {
        var response = series.DocumentTypes();

        if (response.Status)
        {
            return Ok(response);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
    }

    /// <summary>
    /// Crea una serie. Responde 409 si ya existe para ese tipo de comprobante.
    /// </summary>
    /// <param name="data">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpPost]
    [RequiresPermission(Permissions.CompanyEdit)]
    [ProducesResponseType<ApiResponse<DocumentSeriesDetail>>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(DocumentSeriesData data, CancellationToken cancellationToken)
    {
        var operationResponse = await series.CreateAsync(CurrentCompany, data, cancellationToken);

        if (operationResponse.Status)
        {
            return StatusCode(StatusCodes.Status201Created, operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>
    /// Activa o desactiva una serie (las series no se borran).
    /// </summary>
    /// <param name="documentType">Tipo de comprobante de la serie.</param>
    /// <param name="code">Código de la serie.</param>
    /// <param name="request">Nuevo estado.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpPut("{documentType}/{code}/status")]
    [RequiresPermission(Permissions.CompanyEdit)]
    [ProducesResponseType<ApiResponse<DocumentSeriesDetail>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ChangeStatus(string documentType, string code, DocumentSeriesStatusRequest request, CancellationToken cancellationToken)
    {
        var operationResponse = await series.ChangeStatusAsync(documentType, code, request.Active, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }
}