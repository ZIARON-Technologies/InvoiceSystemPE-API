using InvoiceSystemPE.Domain.Interfaces;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers
{
    /// <summary>
    /// Consulta de los catálogos de SUNAT (tablas maestras). Solo lectura.
    /// </summary>
    [ApiController]
    [Authorize]
    [Route("api/catalogos")]
    public class CatalogosController(ICatalogosSunat catalogos, IProductosSunat productos, IUbigeos ubigeos) : ControllerBase
    {
        /// <summary>
        /// Devuelve un catálogo del Anexo 8 con sus códigos vigentes y activos.
        /// </summary>
        /// <param name="numero">Número del catálogo con dos dígitos: 01, 07, 51…</param>
        /// <param name="cancellationToken">Cancela la consulta.</param>
        /// <returns>El resultado de la operación.</returns>
        [HttpGet("{numero}")]
        public async Task<IActionResult> Obtener(string numero, CancellationToken cancellationToken)
        {
            var catalogo = await catalogos.ObtenerAsync(numero, cancellationToken);
            if (catalogo is null)
            {
                return NotFound(new ProblemDetails { Title = $"No existe el catálogo SUNAT N.° {numero}.", Status = StatusCodes.Status404NotFound });
            }

            return Ok(new
            {
                catalogo.Numero,
                catalogo.Nombre,
                Items = catalogo.Items.Select(i => new { i.Codigo, i.Descripcion, i.VigenteDesde, i.VigenteHasta })
            });
        }

        /// <summary>
        /// Busca códigos de producto SUNAT (catálogo 25) por texto o por inicio de código.
        /// </summary>
        /// <param name="texto">Parte de la descripción ("arroz", "servicio de taxi") o los primeros dígitos del código.</param>
        /// <param name="maximo">Cantidad máxima de resultados (1 a 100).</param>
        /// <param name="cancellationToken">Cancela la consulta.</param>
        /// <returns>El resultado de la operación.</returns>
        [HttpGet("productos")]
        public async Task<IActionResult> BuscarProductos([FromQuery] string texto, [FromQuery] int maximo = 20, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(texto) || texto.Trim().Length < 3)
            {
                return BadRequest(new ProblemDetails { Title = "Escriba al menos 3 caracteres para buscar.", Status = StatusCodes.Status400BadRequest });
            }

            var resultados = await productos.BuscarAsync(texto, maximo, cancellationToken);

            return Ok(resultados.Select(r => new { Codigo = r.Key, Descripcion = r.Value }));
        }

        /// <summary>
        /// Indica si un código de producto SUNAT es válido para enviarlo en un comprobante.
        /// </summary>
        /// <param name="codigo">Valor de entrada 'codigo'.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        [HttpGet("productos/{codigo}")]
        public async Task<IActionResult> ValidarProducto(string codigo, CancellationToken cancellationToken)
        {
            return Ok(new
            {
                Codigo = codigo,
                EsValido = await productos.EsValidoAsync(codigo, cancellationToken),
                Descripcion = await productos.DescripcionAsync(codigo, cancellationToken)
            });
        }

        /// <summary>
        /// Busca distritos del Perú (ubigeo del INEI) por nombre o por código.
        /// </summary>
        /// <param name="buscar">Parte del nombre del distrito, provincia o departamento ("miraflores"), o el inicio del código.</param>
        /// <param name="maximo">Cantidad máxima de resultados (1 a 50).</param>
        /// <param name="cancellationToken">Cancela la consulta.</param>
        /// <returns>El resultado de la operación.</returns>
        [HttpGet("ubigeos")]
        public async Task<IActionResult> BuscarUbigeos([FromQuery] string buscar, [FromQuery] int maximo = 15, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(buscar) || buscar.Trim().Length < 2)
            {
                return Ok(Array.Empty<object>());
            }

            var resultados = await ubigeos.BuscarAsync(buscar, Math.Clamp(maximo, 1, 50), cancellationToken);

            return Ok(resultados.Select(u => new { u.Codigo, u.Departamento, u.Provincia, u.Distrito }));
        }
    }
}