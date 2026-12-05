using InvoiceSystemPE.Application.Suscripciones;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.WebAPI.Seguridad;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>Solicitudes comerciales de la cuenta propietaria.</summary>
[Authorize]
[Route("api/configuracion/plan/personalizado")]
public sealed class SolicitudesPlanPersonalizadoController(SolicitudesPlanPersonalizadoService solicitudes, PropuestasPersonalizadasService propuestas, CotizacionPropuestaInmediataService cotizaciones) : ApiController
{
    /// <summary>Evita almacenar respuestas con información sensible.</summary>
    private const string SinAlmacenamiento = "no-store";

    /// <summary>Registra necesidades para una futura propuesta; no contrata ni inicia un cobro.</summary>
    /// <param name="entrada">Necesidades estimadas y clave de idempotencia.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Solicitud registrada o existente.</returns>
    [HttpPost]
    [RequierePermiso(Permisos.EmpresaEditar)]
    public async Task<IActionResult> Registrar(SolicitudPlanPersonalizadoEntrada entrada, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = SinAlmacenamiento;
        return Responder(await solicitudes.RegistrarAsync(EmpresaActual, UsuarioActual, entrada, cancellationToken), Ok);
    }

    /// <summary>Retira una solicitud sin propuesta aceptada.</summary>
    /// <param name="solicitudId">Identificador público de la solicitud.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Resultado del retiro.</returns>
    [HttpPost("{solicitudId:guid}/retirar")]
    [RequierePermiso(Permisos.EmpresaEditar)]
    [RequiereReautenticacion]
    public async Task<IActionResult> Retirar(Guid solicitudId, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = SinAlmacenamiento;
        return Responder(await solicitudes.RetirarAsync(EmpresaActual, UsuarioActual, solicitudId, cancellationToken), resultado => Ok(resultado));
    }

    /// <summary>Obtiene la propuesta asociada a una solicitud propia.</summary>
    /// <param name="solicitudId">Identificador público de la solicitud.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Propuesta comercial sin contratación.</returns>
    [HttpGet("{solicitudId:guid}/propuesta")]
    [RequierePermiso(Permisos.EmpresaEditar)]
    public async Task<IActionResult> ObtenerPropuesta(Guid solicitudId, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = SinAlmacenamiento;
        return Responder(await propuestas.ObtenerAsync(EmpresaActual, UsuarioActual, solicitudId, cancellationToken), Ok);
    }

    /// <summary>Lista las versiones de propuesta de una solicitud propia.</summary>
    /// <param name="solicitudId">Identificador público de la solicitud.</param>
    /// <param name="antesVersion">Versión anterior; cero para comenzar.</param>
    /// <param name="limite">Máximo de resultados entre 1 y 100.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Versiones vigentes y reemplazadas.</returns>
    [HttpGet("{solicitudId:guid}/propuestas")]
    [RequierePermiso(Permisos.EmpresaEditar)]
    public async Task<IActionResult> Historial(Guid solicitudId, int antesVersion = 0, int limite = 20, CancellationToken cancellationToken = default)
    {
        Response.Headers.CacheControl = SinAlmacenamiento;
        return Responder(await propuestas.HistorialAsync(EmpresaActual, UsuarioActual, solicitudId, antesVersion, limite, cancellationToken), Ok);
    }

    /// <summary>Simula el importe de una mejora inmediata a una propuesta aceptada.</summary>
    /// <param name="solicitudId">Identificador de la solicitud comercial.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Cálculo informativo sin contratación ni pago.</returns>
    [HttpGet("{solicitudId:guid}/cotizacion-inmediata")]
    [RequierePermiso(Permisos.EmpresaEditar)]
    public async Task<IActionResult> CotizarInmediata(Guid solicitudId, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = SinAlmacenamiento;
        return Responder(await cotizaciones.ConsultarAsync(EmpresaActual, UsuarioActual, solicitudId, cancellationToken), Ok);
    }

    /// <summary>Acepta una propuesta vigente sin contratar ni pagar.</summary>
    /// <param name="propuestaId">Identificador público de la propuesta.</param>
    /// <param name="entrada">Confirmación expresa de aceptación.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Condiciones aceptadas.</returns>
    [HttpPost("propuestas/{propuestaId:guid}/aceptar")]
    [RequierePermiso(Permisos.EmpresaEditar)]
    [RequiereReautenticacion]
    public async Task<IActionResult> Aceptar(Guid propuestaId, AceptarPropuestaPersonalizada entrada, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = SinAlmacenamiento;
        return Responder(await propuestas.AceptarAsync(EmpresaActual, UsuarioActual, propuestaId, entrada?.Acepta == true, cancellationToken), Ok);
    }

    /// <summary>Crea una orden para una propuesta aceptada sin iniciar un pago.</summary>
    /// <param name="propuestaId">Identificador público de la propuesta.</param>
    /// <param name="entrada">Clave de idempotencia de la orden.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Orden registrada; el pago o aplicación requieren pasos adicionales.</returns>
    [HttpPost("propuestas/{propuestaId:guid}/ordenes")]
    [RequierePermiso(Permisos.EmpresaEditar)]
    [RequiereReautenticacion]
    public async Task<IActionResult> CrearOrden(Guid propuestaId, OrdenPropuestaPersonalizadaEntrada entrada, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = SinAlmacenamiento;
        return Responder(await propuestas.CrearOrdenAsync(EmpresaActual, UsuarioActual, propuestaId, entrada?.ClaveIdempotencia ?? Guid.Empty, cancellationToken), Ok);
    }

    /// <summary>Crea una orden inmediata con el desglose confirmado por el titular.</summary>
    /// <param name="entrada">Cotización informativa, aceptación y clave idempotente.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Orden registrada sin iniciar un cobro.</returns>
    [HttpPost("propuestas/ordenes-inmediatas")]
    [RequierePermiso(Permisos.EmpresaEditar)]
    [RequiereReautenticacion]
    public async Task<IActionResult> CrearOrdenInmediata(OrdenInmediataPersonalizadaEntrada entrada, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = SinAlmacenamiento;
        return Responder(await propuestas.CrearOrdenInmediataAsync(EmpresaActual, UsuarioActual, entrada, cancellationToken), Ok);
    }

    /// <summary>Aplica una propuesta gratuita aceptada sin crear un pago.</summary>
    /// <param name="ordenId">Identificador público de la orden gratuita.</param>
    /// <param name="entrada">Confirmación expresa del titular.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Resultado de la aplicación.</returns>
    [HttpPost("ordenes/{ordenId:guid}/aplicar-gratis")]
    [RequierePermiso(Permisos.EmpresaEditar)]
    [RequiereReautenticacion]
    public async Task<IActionResult> AplicarGratuita(Guid ordenId, AceptarPropuestaPersonalizada entrada, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = SinAlmacenamiento;
        return Responder(await propuestas.AplicarGratuitaAsync(EmpresaActual, UsuarioActual, ordenId, entrada?.Acepta == true, cancellationToken), resultado => Ok(resultado));
    }

    /// <summary>Lista las solicitudes del titular de la cuenta.</summary>
    /// <param name="antesDe">Cursor anterior; cero para la primera página.</param>
    /// <param name="limite">Máximo de resultados entre 1 y 100.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Solicitudes de la cuenta ordenadas de forma descendente.</returns>
    [HttpGet]
    [RequierePermiso(Permisos.EmpresaEditar)]
    public async Task<IActionResult> Listar(long antesDe = 0, int limite = 20, CancellationToken cancellationToken = default)
    {
        Response.Headers.CacheControl = SinAlmacenamiento;
        return Responder(await solicitudes.ListarAsync(EmpresaActual, UsuarioActual, antesDe, limite, cancellationToken), Ok);
    }
}