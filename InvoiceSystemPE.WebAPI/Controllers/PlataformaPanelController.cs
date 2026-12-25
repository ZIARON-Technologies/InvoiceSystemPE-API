using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.WebAPI.Respuestas;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Application.Suscripciones;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.WebAPI.Seguridad;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>Indicadores operativos para el personal autorizado de plataforma.</summary>
[Authorize]
[Route("api/plataforma/panel")]
[RequierePermisoPlataforma(PermisosPlataforma.PagosConsultar)]
public sealed class PlataformaPanelController(IPanelPlataformaService panel, ConciliacionAdministrativaService conciliacion, ConciliacionTarjetasService conciliacionTarjetas) : ApiController
{
    /// <summary>Evita almacenar respuestas con información sensible.</summary>
    private const string SinAlmacenamiento = "no-store";

    /// <summary>Consulta en la pasarela el estado de una eliminación de tarjeta pendiente.</summary>
    /// <param name="tarjetaId">Identificador público local.</param>
    /// <param name="solicitud">Motivo de la revisión.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Estado observado; no confirma por sí solo la eliminación.</returns>
    [HttpPost("tarjetas/{tarjetaId:guid}/consultar-eliminacion")]
    [RequierePermisoPlataforma(PermisosPlataforma.PagosResolver)]
    [RequiereReautenticacion]
    [ProducesResponseType<ApiResponse<EstadoEliminacionTarjeta>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ConsultarEliminacionTarjeta(Guid tarjetaId, SolicitudRevisionIncidencia solicitud, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = SinAlmacenamiento;
        var operationResponse = await conciliacionTarjetas.ConsultarEliminacionAsync(UsuarioActual, tarjetaId, solicitud?.Motivo, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Verifica en la pasarela una referencia de tarjeta cuyo registro quedó incierto.</summary>
    /// <param name="tarjetaId">Identificador público local.</param>
    /// <param name="solicitud">Referencia de prueba y motivo de la revisión.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Resultado de la revisión sin revelar la referencia.</returns>
    [HttpPost("tarjetas/{tarjetaId:guid}/conciliar-registro")]
    [RequierePermisoPlataforma(PermisosPlataforma.PagosResolver)]
    [RequiereReautenticacion]
    [ProducesResponseType<ApiResponse<bool>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ConciliarTarjeta(Guid tarjetaId, SolicitudConciliacionTarjeta solicitud, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = SinAlmacenamiento;
        var operationResponse = await conciliacionTarjetas.ConciliarRegistroAsync(UsuarioActual, tarjetaId, solicitud, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Lista registros y eliminaciones de tarjetas que requieren seguimiento.</summary>
    /// <param name="numeroPagina">Página desde uno.</param>
    /// <param name="tamano">Resultados por página, entre uno y cien.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Datos mínimos sin referencias de la pasarela.</returns>
    [HttpGet("tarjetas-pendientes")]
    [ProducesResponseType<ApiResponse<Pagina<TarjetaPendienteDetalle>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarTarjetasPendientes([FromQuery] int numeroPagina = 1, [FromQuery] int tamano = 20, CancellationToken cancellationToken = default)
    {
        Response.Headers.CacheControl = SinAlmacenamiento;
        var operationResponse = await panel.ListarTarjetasPendientesAsync(UsuarioActual, numeroPagina, tamano, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Verifica una referencia de prueba con el proveedor antes de conciliar una orden.</summary>
    /// <param name="ordenId">Identificador público de la orden.</param>
    /// <param name="solicitud">Referencia de prueba y motivo de la revisión.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Resultado de la conciliación sin reenviar el cobro.</returns>
    [HttpPost("ordenes/{ordenId:guid}/conciliar")]
    [RequierePermisoPlataforma(PermisosPlataforma.PagosResolver)]
    [RequiereReautenticacion]
    [ProducesResponseType<ApiResponse<bool>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Conciliar(Guid ordenId, SolicitudConciliacionAdministrativa solicitud, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = SinAlmacenamiento;
        var operationResponse = await conciliacion.ConciliarAsync(UsuarioActual, ordenId, solicitud, cancellationToken);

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
    /// Cierra sin cobro el intento vencido de una orden para que deje de bloquear nuevos pagos de la cuenta. Requiere el
    /// plazo de gracia configurado, que el operador confirme que revisó el proveedor y, si hay referencia de Culqi, que el
    /// proveedor no informe un cobro. No reenvía ni anula cobros; uno que llegue después queda para revisión.
    /// </summary>
    /// <param name="ordenId">Identificador público de la orden.</param>
    /// <param name="solicitud">Motivo y confirmación de que no hubo cobro.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Verdadero si quedó cerrado.</returns>
    [HttpPost("ordenes/{ordenId:guid}/cerrar-intento")]
    [RequierePermisoPlataforma(PermisosPlataforma.PagosResolver)]
    [RequiereReautenticacion]
    [ProducesResponseType<ApiResponse<bool>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> CerrarIntento(Guid ordenId, SolicitudCierreIntento solicitud, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = SinAlmacenamiento;
        var operationResponse = await conciliacion.CerrarSinPagoAsync(UsuarioActual, ordenId, solicitud, cancellationToken);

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
    /// Levanta el bloqueo de los períodos vigentes de una cuenta (por devolución, disputa o reversión) cuando todas sus
    /// incidencias de pago ya fueron revisadas. La decisión es del operador y queda auditada con su motivo.
    /// </summary>
    /// <param name="cuentaId">Identificador público de la cuenta.</param>
    /// <param name="solicitud">Motivo de la rehabilitación.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Cantidad de períodos rehabilitados.</returns>
    [HttpPost("cuentas/{cuentaId:guid}/rehabilitar")]
    [RequierePermisoPlataforma(PermisosPlataforma.PagosResolver)]
    [RequiereReautenticacion]
    [ProducesResponseType<ApiResponse<int>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> RehabilitarPeriodos(Guid cuentaId, SolicitudRevisionIncidencia solicitud, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = SinAlmacenamiento;
        var operationResponse = await panel.RehabilitarPeriodosAsync(UsuarioActual, cuentaId, solicitud, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Lista intentos online que aún no tienen un período aplicado.</summary>
    /// <param name="numeroPagina">Página desde uno.</param>
    /// <param name="tamano">Resultados por página, entre uno y cien.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Intentos para seguimiento, sin datos de tarjeta ni credenciales.</returns>
    [HttpGet("intentos-pendientes")]
    [ProducesResponseType<ApiResponse<Pagina<IntentoPendienteDetalle>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarIntentosPendientes([FromQuery] int numeroPagina = 1, [FromQuery] int tamano = 20, CancellationToken cancellationToken = default)
    {
        Response.Headers.CacheControl = SinAlmacenamiento;
        var operationResponse = await panel.ListarIntentosPendientesAsync(UsuarioActual, numeroPagina, tamano, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Registra la revisión de una incidencia sin levantar la suspensión.</summary>
    /// <param name="pagoId">Identificador del pago.</param>
    /// <param name="solicitud">Motivo de la revisión.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Resultado de la revisión auditada.</returns>
    [HttpPost("incidencias-pago/{pagoId:guid}/revisar")]
    [RequierePermisoPlataforma(PermisosPlataforma.PagosResolver)]
    [ProducesResponseType<ApiResponse<bool>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> RevisarIncidencia(Guid pagoId, SolicitudRevisionIncidencia solicitud, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = SinAlmacenamiento;
        var operationResponse = await panel.RevisarIncidenciaAsync(UsuarioActual, pagoId, solicitud, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Lista las incidencias de pago pendientes de revisión administrativa.</summary>
    /// <param name="numeroPagina">Página desde uno.</param>
    /// <param name="tamano">Resultados por página, entre uno y cien.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Incidencias sin información de tarjeta.</returns>
    [HttpGet("incidencias-pago")]
    [ProducesResponseType<ApiResponse<Pagina<IncidenciaPagoDetalle>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarIncidencias([FromQuery] int numeroPagina = 1, [FromQuery] int tamano = 20, CancellationToken cancellationToken = default)
    {
        Response.Headers.CacheControl = SinAlmacenamiento;
        var operationResponse = await panel.ListarIncidenciasAsync(UsuarioActual, numeroPagina, tamano, cancellationToken);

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
    /// Indicadores por mes calendario de Perú: cuentas nuevas, primeras contrataciones, planes vencidos sin renovar,
    /// períodos aplicados y lo cobrado por pasarela (en soles). El importe de períodos no es ingreso conciliado.
    /// </summary>
    /// <param name="meses">Meses hacia atrás, incluido el actual (de 3 a 24; 12 por defecto).</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Un indicador por mes, del más antiguo al actual.</returns>
    [HttpGet("tendencias")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<TendenciaMensualPlataforma>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Tendencias([FromQuery] int meses = 12, CancellationToken cancellationToken = default)
    {
        Response.Headers.CacheControl = SinAlmacenamiento;
        var operationResponse = await panel.TendenciasAsync(UsuarioActual, meses, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Consulta cuentas, planes, pagos pendientes y períodos aplicados del mes UTC.</summary>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Indicadores agregados; el importe aplicado no es ingreso conciliado.</returns>
    [HttpGet]
    [ProducesResponseType<ApiResponse<ResumenPlataforma>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Obtener(CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = SinAlmacenamiento;
        var operationResponse = await panel.ObtenerAsync(UsuarioActual, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Lista pagos verificados de una cuenta y si se aplicaron a un período.</summary>
    /// <param name="cuentaId">Identificador público de la cuenta.</param>
    /// <param name="numeroPagina">Página desde uno.</param>
    /// <param name="tamano">Resultados por página, entre uno y cien.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Pagos, devoluciones e incidencias sin referencias de proveedor.</returns>
    [HttpGet("cuentas/{cuentaId:guid}/pagos")]
    [ProducesResponseType<ApiResponse<Pagina<PagoCuentaPlataformaDetalle>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarPagosCuenta(Guid cuentaId, [FromQuery] int numeroPagina = 1, [FromQuery] int tamano = 20, CancellationToken cancellationToken = default)
    {
        Response.Headers.CacheControl = SinAlmacenamiento;
        var operationResponse = await panel.ListarPagosCuentaAsync(UsuarioActual, cuentaId, numeroPagina, tamano, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Lista el historial de períodos contratados de una cuenta.</summary>
    /// <param name="cuentaId">Identificador público de la cuenta.</param>
    /// <param name="numeroPagina">Página desde uno.</param>
    /// <param name="tamano">Resultados por página, entre uno y cien.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Períodos y condiciones, sin datos de tarjeta ni referencias de pago.</returns>
    [HttpGet("cuentas/{cuentaId:guid}/periodos")]
    [ProducesResponseType<ApiResponse<Pagina<PeriodoCuentaPlataformaDetalle>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarPeriodosCuenta(Guid cuentaId, [FromQuery] int numeroPagina = 1, [FromQuery] int tamano = 20, CancellationToken cancellationToken = default)
    {
        Response.Headers.CacheControl = SinAlmacenamiento;
        var operationResponse = await panel.ListarPeriodosCuentaAsync(UsuarioActual, cuentaId, numeroPagina, tamano, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Lista cuentas activas y suscripciones, con filtros de estado y próximos vencimientos.</summary>
    /// <param name="texto">Nombre o correo de contacto opcional.</param>
    /// <param name="estado">Estado comercial opcional.</param>
    /// <param name="vencenEnDias">Plazo opcional de vencimiento futuro, entre uno y 365 días.</param>
    /// <param name="numeroPagina">Página desde uno.</param>
    /// <param name="tamano">Resultados por página, entre uno y cien.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Cuentas y datos comerciales mínimos.</returns>
    [HttpGet("cuentas")]
    [ProducesResponseType<ApiResponse<Pagina<CuentaPlataformaDetalle>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarCuentas([FromQuery] string texto, [FromQuery] EstadoCuentaPlataforma? estado, [FromQuery] int? vencenEnDias, [FromQuery] int numeroPagina = 1, [FromQuery] int tamano = 20, CancellationToken cancellationToken = default)
    {
        Response.Headers.CacheControl = SinAlmacenamiento;
        var operationResponse = await panel.ListarCuentasAsync(UsuarioActual, texto, estado, vencenEnDias, numeroPagina, tamano, cancellationToken);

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