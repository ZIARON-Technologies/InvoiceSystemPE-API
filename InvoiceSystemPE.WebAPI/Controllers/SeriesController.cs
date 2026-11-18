using InvoiceSystemPE.Application.Series;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.WebAPI.Seguridad;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers
{
    /// <summary>
    /// Series de numeración de la empresa activa (F001, B001…).
    /// </summary>
    [Authorize]
    [Route("api/series")]
    public class SeriesController(ISeriesService series) : ApiController
    {
        /// <summary>
        /// Cuerpo de PUT …/estado.
        /// </summary>
        public sealed record EstadoSerieRequest(bool Activo);

        /// <summary>
        /// Series de la empresa. Quien emite necesita verlas para elegir; por eso basta el permiso de emitir o el de
        /// editar la empresa.
        /// </summary>
        /// <param name="tipoDocumento">Opcional: 01 factura, 03 boleta, 07 nota de crédito, 08 nota de débito.</param>
        /// <param name="cancellationToken">Cancela la consulta.</param>
        /// <returns>El resultado de la operación.</returns>
        [HttpGet]
        [RequierePermiso(Permisos.ComprobantesEmitir, Permisos.EmpresaEditar)]
        public async Task<IActionResult> Listar([FromQuery] string tipoDocumento, CancellationToken cancellationToken)
        {
            return Ok(await series.ListarAsync(tipoDocumento, cancellationToken));
        }

        /// <summary>
        /// Tipos de comprobante que llevan serie.
        /// </summary>
        /// <returns>El resultado de la operación.</returns>
        [HttpGet("tipos-documento")]
        [RequierePermiso(Permisos.ComprobantesEmitir, Permisos.EmpresaEditar)]
        public IActionResult TiposDocumento()
        {
            return Ok(ReglasSerie.TiposDocumento.Select(t => new { Codigo = t.Key, Nombre = t.Value }));
        }

        /// <summary>
        /// Crea una serie. Responde 409 si ya existe para ese tipo de comprobante.
        /// </summary>
        /// <param name="datos">Datos que se procesarán en la operación.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El resultado de la operación.</returns>
        [HttpPost]
        [RequierePermiso(Permisos.EmpresaEditar)]
        public async Task<IActionResult> Crear(DatosSerie datos, CancellationToken cancellationToken)
        {
            return Responder(await series.CrearAsync(EmpresaActual, datos, cancellationToken), s => StatusCode(StatusCodes.Status201Created, s));
        }

        /// <summary>
        /// Activa o desactiva una serie (las series no se borran).
        /// </summary>
        /// <param name="tipoDocumento">Tipo de comprobante de la serie.</param>
        /// <param name="codigo">Código de la serie.</param>
        /// <param name="request">Nuevo estado.</param>
        /// <param name="cancellationToken">Cancela la operación.</param>
        /// <returns>El resultado de la operación.</returns>
        [HttpPut("{tipoDocumento}/{codigo}/estado")]
        [RequierePermiso(Permisos.EmpresaEditar)]
        public async Task<IActionResult> CambiarEstado(string tipoDocumento, string codigo, EstadoSerieRequest request, CancellationToken cancellationToken)
        {
            return Responder(await series.CambiarEstadoAsync(tipoDocumento, codigo, request.Activo, cancellationToken), Ok);
        }
    }
}