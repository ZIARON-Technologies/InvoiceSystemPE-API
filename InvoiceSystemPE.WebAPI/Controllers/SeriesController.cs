using InvoiceSystemPE.Application.Series;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.WebAPI.Seguridad;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers
{
    /// <summary>Series de numeración de la empresa activa (F001, B001…).</summary>
    [Authorize]
    [Route("api/series")]
    public class SeriesController(ISeriesService series) : ApiController
    {
        /// <summary>Cuerpo de PUT …/estado.</summary>
        public sealed record EstadoSerieRequest(bool Activo);

        /// <summary>
        /// Series de la empresa. Quien emite necesita verlas para elegir; por eso basta el permiso de emitir o el de
        /// editar la empresa.
        /// </summary>
        /// <param name="tipoDocumento">Opcional: 01 factura, 03 boleta, 07 nota de crédito, 08 nota de débito.</param>
        /// <param name="cancellationToken">Cancela la consulta.</param>
        [HttpGet]
        [RequierePermiso(Permisos.ComprobantesEmitir, Permisos.EmpresaEditar)]
        public async Task<IActionResult> Listar([FromQuery] string? tipoDocumento, CancellationToken cancellationToken) =>
            Ok(await series.ListarAsync(tipoDocumento, cancellationToken));

        /// <summary>Tipos de comprobante que llevan serie.</summary>
        [HttpGet("tipos-documento")]
        [RequierePermiso(Permisos.ComprobantesEmitir, Permisos.EmpresaEditar)]
        public IActionResult TiposDocumento() =>
            Ok(ReglasSerie.TiposDocumento.Select(t => new { Codigo = t.Key, Nombre = t.Value }));

        /// <summary>Crea una serie. Responde 409 si ya existe para ese tipo de comprobante.</summary>
        [HttpPost]
        [RequierePermiso(Permisos.EmpresaEditar)]
        public async Task<IActionResult> Crear(DatosSerie datos, CancellationToken cancellationToken) =>
            Responder(await series.CrearAsync(EmpresaActual, datos, cancellationToken), s => StatusCode(StatusCodes.Status201Created, s));

        /// <summary>Activa o desactiva una serie (las series no se borran).</summary>
        /// <param name="tipoDocumento">Tipo de comprobante de la serie.</param>
        /// <param name="codigo">Código de la serie.</param>
        /// <param name="request">Nuevo estado.</param>
        /// <param name="cancellationToken">Cancela la operación.</param>
        [HttpPut("{tipoDocumento}/{codigo}/estado")]
        [RequierePermiso(Permisos.EmpresaEditar)]
        public async Task<IActionResult> CambiarEstado(string tipoDocumento, string codigo, EstadoSerieRequest request, CancellationToken cancellationToken) =>
            Responder(await series.CambiarEstadoAsync(tipoDocumento, codigo, request.Activo, cancellationToken), Ok);
    }
}