using InvoiceSystemPE.Application.Customers;
using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.WebAPI.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>
/// Clientes de la empresa activa.
/// </summary>
[Authorize]
[Route("api/customers")]
public class CustomerController(ICustomerService customers) : ApiController
{
    /// <summary>
    /// Estado que se asigna al cliente.
    /// </summary>
    /// <param name="Active">Indica si está activo.</param>
    public sealed record StatusRequest([property: System.Text.Json.Serialization.JsonRequired] bool Active);

    /// <summary>
    /// Busca por número de documento o por nombre (sin distinguir tildes ni mayúsculas).
    /// </summary>
    /// <param name="search">Valor de entrada 'search'.</param>
    /// <param name="includeInactive">Valor de entrada 'includeInactive'.</param>
    /// <param name="page">Valor de entrada 'page'.</param>
    /// <param name="size">Valor de entrada 'size'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet]
    [RequiresPermission(Permissions.ViewCustomers)]
    [ProducesResponseType<ApiResponse<Page<CustomerDetail>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] string search, [FromQuery] bool includeInactive = false, [FromQuery] int page = 1, [FromQuery] int size = 20, CancellationToken cancellationToken = default)
    {
        var response = await customers.SearchAsync(search, includeInactive, page, size, cancellationToken);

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
    /// Busca un documento para completar el cliente al emitir: primero en los clientes de la empresa y luego en
    /// SUNAT (RUC) o RENIEC (DNI). Responde 404 si no se encontró (el usuario escribe los datos).
    /// </summary>
    /// <param name="documentType">6 RUC, 1 DNI, 4 carné de extranjería, 7 pasaporte.</param>
    /// <param name="number">Número del documento.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet("query")]
    [RequiresPermission(Permissions.DocumentsIssue, Permissions.CustomersEdit)]
    [EnableRateLimiting(Program.IssuanceLimit)]
    [ProducesResponseType<ApiResponse<DocumentQuery>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Query([FromQuery] string documentType, [FromQuery] string number, CancellationToken cancellationToken)
    {
        var response = await customers.QueryDocumentAsync(documentType, number, cancellationToken);

        if (response.Status)
        {
            return StatusCode(StatusCodes.Status200OK, response);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
    }

    /// <summary>
    /// Tipos de documento aceptados (catálogo 06).
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet("document-types")]
    [RequiresPermission(Permissions.ViewCustomers)]
    [ProducesResponseType<ApiResponse<IReadOnlyList<CatalogOption>>>(StatusCodes.Status200OK)]
    public IActionResult DocumentTypes()
    {
        var response = customers.DocumentTypes();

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
    /// Obtiene un cliente de la empresa activa por su identificador público.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet("{publicId:guid}")]
    [RequiresPermission(Permissions.ViewCustomers)]
    [ProducesResponseType<ApiResponse<CustomerDetail>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(Guid publicId, CancellationToken cancellationToken)
    {
        var response = await customers.GetAsync(publicId, cancellationToken);

        if (response.Status)
        {
            return StatusCode(StatusCodes.Status200OK, response);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
    }

    /// <summary>
    /// Crea un cliente para la empresa activa.
    /// </summary>
    /// <param name="data">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpPost]
    [RequiresPermission(Permissions.CustomersEdit)]
    [ProducesResponseType<ApiResponse<CustomerDetail>>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CustomerData data, CancellationToken cancellationToken)
    {
        var response = await customers.CreateAsync(CurrentCompany, data, cancellationToken);

        if (response.Status)
        {
            return StatusCode(StatusCodes.Status201Created, response);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
    }

    /// <summary>
    /// Actualiza los datos de un cliente existente.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="data">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpPut("{publicId:guid}")]
    [RequiresPermission(Permissions.CustomersEdit)]
    [ProducesResponseType<ApiResponse<CustomerDetail>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(Guid publicId, CustomerData data, CancellationToken cancellationToken)
    {
        var response = await customers.UpdateAsync(publicId, data, cancellationToken);

        if (response.Status)
        {
            return StatusCode(StatusCodes.Status200OK, response);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
    }

    /// <summary>
    /// Activa o desactiva el cliente (se conserva su historial).
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="request">Datos enviados en la solicitud.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpPut("{publicId:guid}/status")]
    [RequiresPermission(Permissions.CustomersEdit)]
    [ProducesResponseType<ApiResponse<CustomerDetail>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ChangeStatus(Guid publicId, StatusRequest request, CancellationToken cancellationToken)
    {
        var response = await customers.ChangeStatusAsync(publicId, request.Active, cancellationToken);

        if (response.Status)
        {
            return StatusCode(StatusCodes.Status200OK, response);
        }
        else
        {
            return StatusCode(response.HttpStatusCode, response);
        }
    }
}