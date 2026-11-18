using InvoiceSystemPE.Application.Clientes;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.WebAPI.Seguridad;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace InvoiceSystemPE.WebAPI.Controllers
{
    /// <summary>
    /// Clientes de la empresa activa.
    /// </summary>
    [Authorize]
    [Route("api/clientes")]
    public class ClientesController(IClientesService clientes) : ApiController
    {
        public sealed record EstadoRequest(bool Activo);

        /// <summary>
        /// Busca por número de documento o por nombre (sin distinguir tildes ni mayúsculas).
        /// </summary>
        /// <param name="buscar">Valor de entrada 'buscar'.</param>
        /// <param name="incluirInactivos">Valor de entrada 'incluirInactivos'.</param>
        /// <param name="pagina">Valor de entrada 'pagina'.</param>
        /// <param name="tamano">Valor de entrada 'tamano'.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        [HttpGet]
        [RequierePermiso(Permisos.ClientesVer)]
        public async Task<IActionResult> Buscar([FromQuery] string buscar, [FromQuery] bool incluirInactivos = false, [FromQuery] int pagina = 1, [FromQuery] int tamano = 20, CancellationToken cancellationToken = default)
        {
            return Ok(await clientes.BuscarAsync(buscar, incluirInactivos, pagina, tamano, cancellationToken));
        }

        /// <summary>
        /// Busca un documento para completar el cliente al emitir: primero en los clientes de la empresa y luego en
        /// SUNAT (RUC) o RENIEC (DNI). Responde 404 si no se encontró (el usuario escribe los datos).
        /// </summary>
        /// <param name="tipoDocumento">6 RUC, 1 DNI, 4 carné de extranjería, 7 pasaporte.</param>
        /// <param name="numero">Número del documento.</param>
        /// <param name="cancellationToken">Cancela la consulta.</param>
        /// <returns>El resultado de la operación.</returns>
        [HttpGet("consultar")]
        [RequierePermiso(Permisos.ComprobantesEmitir, Permisos.ClientesEditar)]
        [EnableRateLimiting(Program.LimiteEmision)]
        public async Task<IActionResult> Consultar([FromQuery] string tipoDocumento, [FromQuery] string numero, CancellationToken cancellationToken)
        {
            return Responder(await clientes.ConsultarDocumentoAsync(tipoDocumento, numero, cancellationToken), Ok);
        }

        /// <summary>
        /// Tipos de documento aceptados (catálogo 06).
        /// </summary>
        /// <returns>El resultado de la operación.</returns>
        [HttpGet("tipos-documento")]
        [RequierePermiso(Permisos.ClientesVer)]
        public IActionResult TiposDocumento()
        {
            return Ok(ReglasCliente.TiposDocumento.Select(t => new { Codigo = t.Key, Nombre = t.Value }));
        }

        /// <summary>
        /// Obtiene un cliente de la empresa activa por su identificador público.
        /// </summary>
        /// <param name="idPublico">Identificador público del recurso.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        [HttpGet("{idPublico:guid}")]
        [RequierePermiso(Permisos.ClientesVer)]
        public async Task<IActionResult> Obtener(Guid idPublico, CancellationToken cancellationToken)
        {
            return Responder(await clientes.ObtenerAsync(idPublico, cancellationToken), Ok);
        }

        /// <summary>
        /// Crea un cliente para la empresa activa.
        /// </summary>
        /// <param name="datos">Datos que se procesarán en la operación.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        [HttpPost]
        [RequierePermiso(Permisos.ClientesEditar)]
        public async Task<IActionResult> Crear(DatosCliente datos, CancellationToken cancellationToken)
        {
            return Responder(await clientes.CrearAsync(EmpresaActual, datos, cancellationToken), c => StatusCode(StatusCodes.Status201Created, c));
        }

        /// <summary>
        /// Actualiza los datos de un cliente existente.
        /// </summary>
        /// <param name="idPublico">Identificador público del recurso.</param>
        /// <param name="datos">Datos que se procesarán en la operación.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        [HttpPut("{idPublico:guid}")]
        [RequierePermiso(Permisos.ClientesEditar)]
        public async Task<IActionResult> Actualizar(Guid idPublico, DatosCliente datos, CancellationToken cancellationToken)
        {
            return Responder(await clientes.ActualizarAsync(idPublico, datos, cancellationToken), Ok);
        }

        /// <summary>
        /// Activa o desactiva el cliente (se conserva su historial).
        /// </summary>
        /// <param name="idPublico">Identificador público del recurso.</param>
        /// <param name="request">Datos enviados en la solicitud.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        [HttpPut("{idPublico:guid}/estado")]
        [RequierePermiso(Permisos.ClientesEditar)]
        public async Task<IActionResult> CambiarEstado(Guid idPublico, EstadoRequest request, CancellationToken cancellationToken)
        {
            return Responder(await clientes.CambiarEstadoAsync(idPublico, request.Activo, cancellationToken), Ok);
        }
    }
}