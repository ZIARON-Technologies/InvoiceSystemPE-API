using InvoiceSystemPE.Application.Clientes;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.WebAPI.Seguridad;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers
{
    /// <summary>Clientes de la empresa activa.</summary>
    [Authorize]
    [Route("api/clientes")]
    public class ClientesController(IClientesService clientes) : ApiController
    {
        public sealed record EstadoRequest(bool Activo);

        /// <summary>Busca por número de documento o por nombre (sin distinguir tildes ni mayúsculas).</summary>
        [HttpGet]
        [RequierePermiso(Permisos.ClientesVer)]
        public async Task<IActionResult> Buscar([FromQuery] string? buscar, [FromQuery] bool incluirInactivos = false,
            [FromQuery] int pagina = 1, [FromQuery] int tamano = 20, CancellationToken cancellationToken = default) =>
            Ok(await clientes.BuscarAsync(buscar, incluirInactivos, pagina, tamano, cancellationToken));

        /// <summary>Tipos de documento aceptados (catálogo 06).</summary>
        [HttpGet("tipos-documento")]
        [RequierePermiso(Permisos.ClientesVer)]
        public IActionResult TiposDocumento() =>
            Ok(ReglasCliente.TiposDocumento.Select(t => new { Codigo = t.Key, Nombre = t.Value }));

        [HttpGet("{idPublico:guid}")]
        [RequierePermiso(Permisos.ClientesVer)]
        public async Task<IActionResult> Obtener(Guid idPublico, CancellationToken cancellationToken) =>
            Responder(await clientes.ObtenerAsync(idPublico, cancellationToken), Ok);

        [HttpPost]
        [RequierePermiso(Permisos.ClientesEditar)]
        public async Task<IActionResult> Crear(DatosCliente datos, CancellationToken cancellationToken) =>
            Responder(await clientes.CrearAsync(EmpresaActual, datos, cancellationToken), c => StatusCode(StatusCodes.Status201Created, c));

        [HttpPut("{idPublico:guid}")]
        [RequierePermiso(Permisos.ClientesEditar)]
        public async Task<IActionResult> Actualizar(Guid idPublico, DatosCliente datos, CancellationToken cancellationToken) =>
            Responder(await clientes.ActualizarAsync(idPublico, datos, cancellationToken), Ok);

        /// <summary>Activa o desactiva el cliente (se conserva su historial).</summary>
        [HttpPut("{idPublico:guid}/estado")]
        [RequierePermiso(Permisos.ClientesEditar)]
        public async Task<IActionResult> CambiarEstado(Guid idPublico, EstadoRequest request, CancellationToken cancellationToken) =>
            Responder(await clientes.CambiarEstadoAsync(idPublico, request.Activo, cancellationToken), Ok);
    }
}