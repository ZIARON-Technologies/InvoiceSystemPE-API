using InvoiceSystemPE.Application.Productos;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.WebAPI.Seguridad;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>Productos y servicios de la empresa activa.</summary>
[Authorize]
[Route("api/productos")]
public sealed class ProductosController(IProductosService productos) : ApiController
{
    public sealed record EstadoProductoRequest(bool Activo);

    /// <summary>Lista productos por código o descripción. Por defecto solo devuelve los activos.</summary>
    [HttpGet]
    [RequierePermiso(Permisos.ProductosVer)]
    public async Task<IActionResult> Buscar([FromQuery] string buscar, [FromQuery] bool incluirInactivos = false,
        [FromQuery] int pagina = 1, [FromQuery] int tamano = 20, CancellationToken cancellationToken = default) =>
        Ok(await productos.BuscarAsync(buscar, incluirInactivos, pagina, tamano, cancellationToken));

    /// <summary>Obtiene un producto de la empresa activa por su identificador público.</summary>
    [HttpGet("{idPublico:guid}")]
    [RequierePermiso(Permisos.ProductosVer)]
    public async Task<IActionResult> Obtener(Guid idPublico, CancellationToken cancellationToken) =>
        Responder(await productos.ObtenerAsync(idPublico, cancellationToken), Ok);

    /// <summary>Crea un producto o servicio para reutilizarlo al emitir comprobantes.</summary>
    [HttpPost]
    [RequierePermiso(Permisos.ProductosEditar)]
    public async Task<IActionResult> Crear(DatosProducto datos, CancellationToken cancellationToken) =>
        Responder(await productos.CrearAsync(EmpresaActual, datos, cancellationToken), p => StatusCode(StatusCodes.Status201Created, p));

    /// <summary>Actualiza los datos de un producto de la empresa activa.</summary>
    [HttpPut("{idPublico:guid}")]
    [RequierePermiso(Permisos.ProductosEditar)]
    public async Task<IActionResult> Actualizar(Guid idPublico, DatosProducto datos, CancellationToken cancellationToken) =>
        Responder(await productos.ActualizarAsync(idPublico, datos, cancellationToken), Ok);

    /// <summary>Activa o desactiva un producto sin borrar su historial de comprobantes.</summary>
    [HttpPut("{idPublico:guid}/estado")]
    [RequierePermiso(Permisos.ProductosEditar)]
    public async Task<IActionResult> CambiarEstado(Guid idPublico, EstadoProductoRequest request, CancellationToken cancellationToken) =>
        Responder(await productos.CambiarEstadoAsync(idPublico, request.Activo, cancellationToken), Ok);
}