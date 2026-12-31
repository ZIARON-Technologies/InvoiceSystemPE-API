using InvoiceSystemPE.Application.Shared;
using InvoiceSystemPE.Application.Products;
using InvoiceSystemPE.Common.Security;
using InvoiceSystemPE.WebAPI.Security;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>
/// Productos y servicios de la empresa activa.
/// </summary>
[Authorize]
[Route("api/products")]
public sealed class ProductController(IProductService products) : ApiController
{
    /// <summary>
    /// Estado que se asigna al producto.
    /// </summary>
    /// <param name="Active">Indica si está activo.</param>
    public sealed record ProductStatusRequest([property: System.Text.Json.Serialization.JsonRequired] bool Active);

    /// <summary>
    /// Lista productos por código o descripción. Por defecto solo devuelve los activos.
    /// </summary>
    /// <param name="search">Valor de entrada 'search'.</param>
    /// <param name="includeInactive">Valor de entrada 'includeInactive'.</param>
    /// <param name="page">Valor de entrada 'page'.</param>
    /// <param name="size">Valor de entrada 'size'.</param>
    /// <param name="igvAffectationType">Afectación del IGV: 10 gravado, 20 exonerado, 30 inafecto (se filtra por familia); vacío: todas.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet]
    [RequiresPermission(Permissions.ViewProducts)]
    [ProducesResponseType<ApiResponse<Page<ProductDetail>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] string search, [FromQuery] bool includeInactive = false,
        [FromQuery] int page = 1, [FromQuery] int size = 20, [FromQuery] string igvAffectationType = null, CancellationToken cancellationToken = default)
    {
        var response = await products.SearchAsync(search, includeInactive, page, size, igvAffectationType, cancellationToken);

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
    /// Obtiene un producto de la empresa activa por su identificador público.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet("{publicId:guid}")]
    [RequiresPermission(Permissions.ViewProducts)]
    [ProducesResponseType<ApiResponse<ProductDetail>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(Guid publicId, CancellationToken cancellationToken)
    {
        var operationResponse = await products.GetAsync(publicId, cancellationToken);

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
    /// Crea un producto o servicio para reutilizarlo al emitir comprobantes.
    /// </summary>
    /// <param name="data">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpPost]
    [RequiresPermission(Permissions.ProductsEdit)]
    [ProducesResponseType<ApiResponse<ProductDetail>>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(ProductData data, CancellationToken cancellationToken)
    {
        var operationResponse = await products.CreateAsync(CurrentCompany, data, cancellationToken);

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
    /// Actualiza los datos de un producto de la empresa activa.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="data">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpPut("{publicId:guid}")]
    [RequiresPermission(Permissions.ProductsEdit)]
    [ProducesResponseType<ApiResponse<ProductDetail>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(Guid publicId, ProductData data, CancellationToken cancellationToken)
    {
        var operationResponse = await products.UpdateAsync(publicId, data, cancellationToken);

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
    /// Activa o desactiva un producto sin borrar su historial de comprobantes.
    /// </summary>
    /// <param name="publicId">Identificador público del recurso.</param>
    /// <param name="request">Datos enviados en la solicitud.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpPut("{publicId:guid}/status")]
    [RequiresPermission(Permissions.ProductsEdit)]
    [ProducesResponseType<ApiResponse<ProductDetail>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ChangeStatus(Guid publicId, ProductStatusRequest request, CancellationToken cancellationToken)
    {
        var operationResponse = await products.ChangeStatusAsync(publicId, request.Active, cancellationToken);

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