using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.WebAPI.Respuestas;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Application.Suscripciones;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.WebAPI.Seguridad;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>Tarjetas tokenizadas de prueba de la cuenta propietaria.</summary>
[Authorize]
[Route("api/configuracion/plan/tarjetas")]
public sealed class TarjetasPagoController(ITarjetasPagoService tarjetas) : ApiController
{
    /// <summary>Evita almacenar respuestas con información sensible.</summary>
    private const string SinAlmacenamiento = "no-store";

    /// <summary>Obtiene las condiciones que deben mostrarse antes de guardar una tarjeta.</summary>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Versión, enlace, texto, huella SHA-256 y disponibilidad del registro de prueba.</returns>
    [HttpGet("condiciones")]
    [RequierePermiso(Permisos.EmpresaEditar)]
    [ProducesResponseType<ApiResponse<CondicionesTarjetaPublicadas>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Condiciones(CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = SinAlmacenamiento;
        var operationResponse = await tarjetas.CondicionesAsync(EmpresaActual, UsuarioActual, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Consulta las tarjetas de la cuenta sin revelar referencias del proveedor.</summary>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Estado y datos visibles de cada tarjeta.</returns>
    [HttpGet]
    [RequierePermiso(Permisos.EmpresaEditar)]
    [ProducesResponseType<ApiResponse<IReadOnlyList<TarjetaPagoDetalle>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Listar(CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = SinAlmacenamiento;
        var operationResponse = await tarjetas.ListarAsync(EmpresaActual, UsuarioActual, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Registra una tarjeta de prueba mediante un token temporal y aceptación expresa.</summary>
    /// <param name="solicitud">Token de prueba y condiciones aceptadas.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Estado de la operación; un resultado desconocido requiere conciliación.</returns>
    [HttpPost]
    [RequierePermiso(Permisos.EmpresaEditar)]
    [RequiereReautenticacion]
    [ProducesResponseType<ApiResponse<TarjetaPagoDetalle>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Registrar(SolicitudTarjetaPago solicitud, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = SinAlmacenamiento;
        var operationResponse = await tarjetas.RegistrarAsync(EmpresaActual, UsuarioActual, solicitud, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Consulta las condiciones que el titular aceptó para una tarjeta.</summary>
    /// <param name="tarjetaId">Identificador público de la tarjeta de la cuenta.</param>
    /// <param name="cancellationToken">Cancela la consulta.</param>
    /// <returns>Texto, versión y huella de la aceptación.</returns>
    [HttpGet("{tarjetaId:guid}/aceptacion")]
    [RequierePermiso(Permisos.EmpresaEditar)]
    [ProducesResponseType<ApiResponse<CondicionesTarjetaAceptadas>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Aceptacion(Guid tarjetaId, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = SinAlmacenamiento;
        var operationResponse = await tarjetas.AceptacionAsync(EmpresaActual, UsuarioActual, tarjetaId, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Deshabilita una tarjeta para futuros usos en el sistema; no la elimina del proveedor.</summary>
    /// <param name="tarjetaId">Identificador público de la tarjeta de la cuenta.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Estado local de la tarjeta.</returns>
    [HttpPost("{tarjetaId:guid}/deshabilitar")]
    [RequierePermiso(Permisos.EmpresaEditar)]
    [RequiereReautenticacion]
    [ProducesResponseType<ApiResponse<TarjetaPagoDetalle>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Deshabilitar(Guid tarjetaId, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = SinAlmacenamiento;
        var operationResponse = await tarjetas.DeshabilitarAsync(EmpresaActual, UsuarioActual, tarjetaId, cancellationToken);

        if (operationResponse.Status)
        {
            return Ok(operationResponse);
        }
        else
        {
            return StatusCode(operationResponse.HttpStatusCode, operationResponse);
        }
    }

    /// <summary>Solicita eliminar una tarjeta deshabilitada de la pasarela de prueba.</summary>
    /// <param name="tarjetaId">Identificador público de la tarjeta de la cuenta.</param>
    /// <param name="cancellationToken">Cancela la solicitud.</param>
    /// <returns>Confirmación o resultado pendiente de conciliación.</returns>
    [HttpPost("{tarjetaId:guid}/eliminar-proveedor")]
    [RequierePermiso(Permisos.EmpresaEditar)]
    [RequiereReautenticacion]
    [ProducesResponseType<ApiResponse<TarjetaPagoDetalle>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> EliminarEnProveedor(Guid tarjetaId, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = SinAlmacenamiento;
        var operationResponse = await tarjetas.EliminarEnProveedorAsync(EmpresaActual, UsuarioActual, tarjetaId, cancellationToken);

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