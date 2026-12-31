using InvoiceSystemPE.Application.Documents;
using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Application.Batches;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.WebAPI.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using InvoiceSystemPE.Domain.Models;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>
/// Comprobantes electrónicos de la empresa activa: emitir, consultar, reenviar y descargar.
/// </summary>
[Authorize]
[Route("api/documents")]
public class DocumentController(IDocumentService documents, ISunatBatchService batches, IBulkDownloadService downloads, IIssuanceShortcutsService shortcuts) : ApiController
{
    /// <summary>
    /// Emite una factura, boleta o nota electrónica y la envía a SUNAT. Responde 201 con el comprobante y su estado: <c>Aceptado</c>,
    /// <c>AcceptedWithObservations</c>, <c>Rechazado</c> o <c>SubmissionError</c> (si SUNAT no respondió, se reintenta
    /// solo). Con <c>idempotencyKey</c> repetida devuelve el comprobante ya emitido.
    /// </summary>
    /// <param name="data">Datos de la venta; el número lo asigna el sistema.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpPost]
    [RequiresPermission(Permissions.DocumentsIssue, Permissions.NotesIssue)]
    [EnableRateLimiting(Program.IssuanceLimit)]
    [ProducesResponseType<ApiResponse<DocumentDetail>>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Issue(IssuanceData data, CancellationToken cancellationToken)
    {
        // Facturas y boletas, notas y notas que anulan una venta piden permisos distintos.
        if (!IssuancePermissions.Required(data).All(User.HasPermission))
        {
            return RequiresPermissionAttribute.Forbidden(AppResponseMessages.AccessMessages.Message006, AppResponseCodes.Messages.AccessMessages.Message006);
        }

        var operationResponse = await documents.IssueAsync(CurrentCompany, data, cancellationToken);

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
    /// Lista paginada, del más reciente al más antiguo.
    /// </summary>
    /// <param name="filters">Filtros de tipo, estado, fechas, búsqueda y paginación.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Comprobantes que coinciden con los filtros.</returns>
    [HttpGet]
    [RequiresPermission(Permissions.ViewDocuments)]
    [ProducesResponseType<ApiResponse<Page<DocumentSummary>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] DocumentQueryParams filters, CancellationToken cancellationToken = default)
    {
        var response = await documents.SearchAsync(new ListFilter(filters.DocumentType, filters.Status, filters.From, filters.Until, filters.Search) { State = filters.State }, filters.Page, filters.Size, cancellationToken);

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
    /// Facturas de anticipo del cliente (aceptadas, en la moneda indicada) que todavía se pueden descontar en una
    /// factura final.
    /// </summary>
    /// <param name="customerDocumentNumber">RUC del cliente.</param>
    /// <param name="currency">Moneda de la factura final (PEN por defecto).</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Anticipos disponibles.</returns>
    [HttpGet("prepayments")]
    [RequiresPermission(Permissions.DocumentsIssue)]
    [ProducesResponseType<ApiResponse<IReadOnlyList<AvailablePrepayment>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListPrepayments([FromQuery] string customerDocumentNumber, [FromQuery] string currency, CancellationToken cancellationToken)
    {
        var response = await documents.ListPrepaymentsAsync(customerDocumentNumber, currency, cancellationToken);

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
    /// Ítems de la última factura o boleta emitida al cliente, para repetir la venta. Sin ventas previas, el valor es nulo.
    /// </summary>
    /// <param name="customerDocumentNumber">Documento del cliente.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Última venta al cliente.</returns>
    [HttpGet("last-sale")]
    [RequiresPermission(Permissions.DocumentsIssue)]
    [ProducesResponseType<ApiResponse<CustomerLastSale>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> LastSale([FromQuery] string customerDocumentNumber, CancellationToken cancellationToken)
    {
        var response = await shortcuts.LastSaleAsync(customerDocumentNumber, cancellationToken);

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
    /// Ítems que la empresa vendió con más frecuencia en los últimos 90 días, con el precio de su última venta.
    /// </summary>
    /// <param name="currency">Moneda de la venta (PEN por defecto).</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Ítems frecuentes.</returns>
    [HttpGet("frequent-items")]
    [RequiresPermission(Permissions.DocumentsIssue, Permissions.NotesIssue)]
    [ProducesResponseType<ApiResponse<IReadOnlyList<FrequentItem>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> FrequentItems([FromQuery] string currency, CancellationToken cancellationToken)
    {
        var response = await shortcuts.FrequentAsync(currency, cancellationToken);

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
    /// Detalle del comprobante con sus ítems y su estado en SUNAT.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet("{publicId:guid}")]
    [RequiresPermission(Permissions.ViewDocuments)]
    [ProducesResponseType<ApiResponse<DocumentDetail>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(Guid publicId, CancellationToken cancellationToken)
    {
        var operationResponse = await documents.GetAsync(publicId, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>
    /// Lista las notas de crédito y débito emitidas para este comprobante.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet("{publicId:guid}/notes")]
    [RequiresPermission(Permissions.ViewDocuments)]
    [ProducesResponseType<ApiResponse<IReadOnlyList<NoteSummary>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListNotes(Guid publicId, CancellationToken cancellationToken)
    {
        var operationResponse = await documents.ListNotesAsync(publicId, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>
    /// Vuelve a enviar a SUNAT un comprobante con error de envío. Responde 409 si ya fue aceptado o rechazado.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpPost("{publicId:guid}/resend")]
    [RequiresPermission(Permissions.DocumentsIssue, Permissions.NotesIssue)]
    [EnableRateLimiting(Program.IssuanceLimit)]
    [ProducesResponseType<ApiResponse<DocumentDetail>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Resend(Guid publicId, CancellationToken cancellationToken)
    {
        var operationResponse = await documents.ResendAsync(publicId, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>
    /// Solicita la anulación mediante comunicación de baja o resumen diario, según el tipo de comprobante.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="request">Datos solicitados para la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpPost("{publicId:guid}/void")]
    [RequiresPermission(Permissions.DocumentsVoid)]
    [EnableRateLimiting(Program.IssuanceLimit)]
    [ProducesResponseType<ApiResponse<CreatedBatch>>(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> Void(Guid publicId, VoidingRequest request, CancellationToken cancellationToken)
    {
        var operationResponse = await batches.VoidAsync(publicId, request, cancellationToken);

        if (operationResponse.Status)
        {
            return Accepted(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>
    /// Descarga el XML firmado.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet("{publicId:guid}/xml")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    [RequiresPermission(Permissions.ViewDocuments)]
    public async Task<IActionResult> DownloadXml(Guid publicId, CancellationToken cancellationToken)
    {
        var operationResponse = await documents.DownloadXmlAsync(publicId, cancellationToken);

        if (operationResponse.Status)
        {
            return File(operationResponse.Value.Content, operationResponse.Value.ContentType, operationResponse.Value.Name);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>
    /// Descarga la constancia de recepción de SUNAT (CDR), en ZIP.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet("{publicId:guid}/cdr")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    [RequiresPermission(Permissions.ViewDocuments)]
    public async Task<IActionResult> DownloadCdr(Guid publicId, CancellationToken cancellationToken)
    {
        var operationResponse = await documents.DownloadCdrAsync(publicId, cancellationToken);

        if (operationResponse.Status)
        {
            return File(operationResponse.Value.Content, operationResponse.Value.ContentType, operationResponse.Value.Name);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>
    /// Genera la representación impresa A4 o ticket de 80 mm.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="format">Valor de entrada 'format'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet("{publicId:guid}/pdf")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    [RequiresPermission(Permissions.ViewDocuments)]
    public async Task<IActionResult> GeneratePdf(Guid publicId, [FromQuery] DocumentPdfFormat format = DocumentPdfFormat.A4,
        CancellationToken cancellationToken = default)
    {
        var operationResponse = await documents.GeneratePdfAsync(publicId, format, cancellationToken);

        if (operationResponse.Status)
        {
            return File(operationResponse.Value.Content, operationResponse.Value.ContentType, operationResponse.Value.Name);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>
    /// Envía al cliente el comprobante aceptado por SUNAT, con el PDF y el XML adjuntos. Si no se indica un correo,
    /// usa el del cliente del comprobante. 409 si el envío de correos aún no está configurado.
    /// </summary>
    /// <param name="publicId">Comprobante.</param>
    /// <param name="request">Correo de destino (opcional).</param>
    /// <param name="documentEmail">Servicio de envío.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>El correo al que se envió.</returns>
    [HttpPost("{publicId:guid}/send-email")]
    [RequiresPermission(Permissions.DocumentsIssue, Permissions.NotesIssue)]
    [EnableRateLimiting(Program.IssuanceLimit)]
    [ProducesResponseType<ApiResponse<ResponseDestination>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> SendByEmail(Guid publicId, EmailSubmissionRequest request, [FromServices] IDocumentEmailService documentEmail, CancellationToken cancellationToken)
    {
        var operationResponse = await documentEmail.SendAsync(CurrentCompany, CurrentUser, publicId, request, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Crea un enlace temporal para compartir un comprobante aceptado por WhatsApp u otro canal.</summary>
    /// <param name="publicId">Comprobante aceptado que se compartirá.</param>
    /// <param name="share">Servicio de enlaces compartibles.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>URL del comprobante, URL prellenada para WhatsApp y vencimiento.</returns>
    [HttpPost("{publicId:guid}/shared-links")]
    [RequiresPermission(Permissions.ViewDocuments)]
    [ProducesResponseType<ApiResponse<DocumentShareLinkDetail>>(StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateSharedLink(Guid publicId, [FromServices] IDocumentSharingService share, CancellationToken cancellationToken)
    {
        var operationResponse = await share.CreateAsync(CurrentCompany, CurrentUser, publicId, cancellationToken);

        if (operationResponse.Status)
        {
            return StatusCode(StatusCodes.Status201Created, operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Revoca un enlace compartido para que deje de dar acceso público al comprobante.</summary>
    /// <param name="publicId">Comprobante dueño del enlace.</param>
    /// <param name="linkId">Identificador del enlace a revocar.</param>
    /// <param name="share">Servicio de enlaces compartibles.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Confirmación de revocación.</returns>
    [HttpDelete("{publicId:guid}/shared-links/{linkId:long}")]
    [RequiresPermission(Permissions.ViewDocuments)]
    public async Task<IActionResult> RevokeSharedLink(Guid publicId, long linkId, [FromServices] IDocumentSharingService share, CancellationToken cancellationToken)
    {
        var operationResponse = await share.RevokeAsync(CurrentCompany, CurrentUser, publicId, linkId, cancellationToken);

        if (operationResponse.Status)
        {
            return NoContent();
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Descarga en un ZIP los XML, CDR y PDF disponibles de un período.</summary>
    /// <param name="from">Fecha inicial inclusiva.</param>
    /// <param name="until">Fecha final inclusiva.</param>
    /// <param name="cancellationToken">Cancela la generación del archivo.</param>
    /// <returns>Archivo ZIP de documentos de la empresa activa.</returns>
    [HttpGet("bulk-downloads")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    [RequiresPermission(Permissions.ViewDocuments)]
    public async Task<IActionResult> DownloadBulk(DateOnly from, DateOnly until, CancellationToken cancellationToken)
    {
        var operationResponse = await downloads.DownloadAsync(CurrentCompany, from, until, cancellationToken);

        if (operationResponse.Status)
        {
            return File(operationResponse.Value.Content, operationResponse.Value.ContentType, operationResponse.Value.Name);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }
}