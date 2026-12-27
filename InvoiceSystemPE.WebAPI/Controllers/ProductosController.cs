using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.WebAPI.Respuestas;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Application.Productos;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.WebAPI.Seguridad;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>
/// Productos y servicios de la empresa activa.
/// </summary>
[Authorize]
[Route("api/productos")]
public sealed class ProductosController(IProductosService productos) : ApiController
{
    public sealed record EstadoProductoRequest([property: System.Text.Json.Serialization.JsonRequired] bool Activo);

    /// <summary>
    /// Lista productos por código o descripción. Por defecto solo devuelve los activos.
    /// </summary>
    /// <param name="buscar">Valor de entrada 'buscar'.</param>
    /// <param name="incluirInactivos">Valor de entrada 'incluirInactivos'.</param>
    /// <param name="pagina">Valor de entrada 'pagina'.</param>
    /// <param name="tamano">Valor de entrada 'tamano'.</param>
    /// <param name="tipoAfectacionIgv">Afectación del IGV: 10 gravado, 20 exonerado, 30 inafecto (se filtra por familia); vacío: todas.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet]
    [RequierePermiso(Permisos.ProductosVer)]
    [ProducesResponseType<ApiResponse<Pagina<ProductoDetalle>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Buscar([FromQuery] string buscar, [FromQuery] bool incluirInactivos = false,
        [FromQuery] int pagina = 1, [FromQuery] int tamano = 20, [FromQuery] string tipoAfectacionIgv = null, CancellationToken cancellationToken = default)
    {
        var response = await productos.BuscarAsync(buscar, incluirInactivos, pagina, tamano, cancellationToken, tipoAfectacionIgv);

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
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpGet("{idPublico:guid}")]
    [RequierePermiso(Permisos.ProductosVer)]
    [ProducesResponseType<ApiResponse<ProductoDetalle>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Obtener(Guid idPublico, CancellationToken cancellationToken)
    {
        var operationResponse = await productos.ObtenerAsync(idPublico, cancellationToken);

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
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpPost]
    [RequierePermiso(Permisos.ProductosEditar)]
    [ProducesResponseType<ApiResponse<ProductoDetalle>>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Crear(DatosProducto datos, CancellationToken cancellationToken)
    {
        var operationResponse = await productos.CrearAsync(EmpresaActual, datos, cancellationToken);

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
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="datos">Datos que se procesarán en la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpPut("{idPublico:guid}")]
    [RequierePermiso(Permisos.ProductosEditar)]
    [ProducesResponseType<ApiResponse<ProductoDetalle>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Actualizar(Guid idPublico, DatosProducto datos, CancellationToken cancellationToken)
    {
        var operationResponse = await productos.ActualizarAsync(idPublico, datos, cancellationToken);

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
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="request">Datos enviados en la solicitud.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    [HttpPut("{idPublico:guid}/estado")]
    [RequierePermiso(Permisos.ProductosEditar)]
    [ProducesResponseType<ApiResponse<ProductoDetalle>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> CambiarEstado(Guid idPublico, EstadoProductoRequest request, CancellationToken cancellationToken)
    {
        var operationResponse = await productos.CambiarEstadoAsync(idPublico, request.Activo, cancellationToken);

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