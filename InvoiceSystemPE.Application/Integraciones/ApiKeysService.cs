using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Application.Suscripciones;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;

namespace InvoiceSystemPE.Application.Integraciones;

public sealed record SolicitudApiKey(string Nombre, AmbienteApiKey Ambiente, DateTime? Expira, bool PermiteConsulta = false, bool PermiteEmision = false);
public sealed record ApiKeyDetalle(Guid IdPublico, string Nombre, string Prefijo, AmbienteApiKey Ambiente, DateTime? Expira, DateTime? UltimoUso, bool Revocada, DateTime CreadoEl, bool PermiteConsulta, bool PermiteEmision);
/// <summary>
/// La clave completa se muestra exclusivamente al crearla; no se puede recuperar luego.
/// </summary>
public sealed record ApiKeyCreada(ApiKeyDetalle ApiKey, string Clave);

public interface IApiKeysService
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<IReadOnlyList<ApiKeyDetalle>>> ListarAsync(int empresaId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Crea el recurso solicitado.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="usuarioIdPublico">Usuario autenticado que realiza la operación.</param>
    /// <param name="solicitud">Datos solicitados para la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<ApiKeyCreada>> CrearAsync(int empresaId, Guid usuarioIdPublico, SolicitudApiKey solicitud, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="usuarioIdPublico">Usuario autenticado que realiza la operación.</param>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<ApiResponse<ApiKeyDetalle>> RevocarAsync(int empresaId, Guid usuarioIdPublico, Guid idPublico, CancellationToken cancellationToken = default);
}

/// <inheritdoc />
[SuppressMessage("SonarAnalyzer.CSharp", "S107", Justification = "Constructor receives cohesive authentication dependencies through dependency injection.")]
public sealed class ApiKeysService(IRepositorioApiKeys apiKeys, IRepositorioSeguridad seguridad, ISuscripcionesService suscripciones, IHasherClave hasher, TimeProvider reloj, IRepositorioEmpresas empresas, IRepositorioUsuarios usuarios, IClienteActual cliente) : IApiKeysService
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<IReadOnlyList<ApiKeyDetalle>>> ListarAsync(int empresaId, CancellationToken cancellationToken = default)
    {
        if (await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken) is null)
        {
            return ApiResponse<IReadOnlyList<ApiKeyDetalle>>.NotFound(AppResponseMessages.BusinessErrors.NotFound004, AppResponseCodes.Messages.BusinessErrors.NotFound004);
        }

        return ApiResponse<IReadOnlyList<ApiKeyDetalle>>.Ok([.. (await apiKeys.ListarAsync(empresaId, cancellationToken)).Select(Mapear)], AppResponseMessages.EndpointOperations.ApiKeysListar, AppResponseCodes.Messages.EndpointOperations.ApiKeysListar);
    }

    /// <summary>
    /// Crea el recurso solicitado.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="usuarioIdPublico">Usuario autenticado que realiza la operación.</param>
    /// <param name="solicitud">Datos solicitados para la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
#pragma warning disable S3776
    public async Task<ApiResponse<ApiKeyCreada>> CrearAsync(int empresaId, Guid usuarioIdPublico, SolicitudApiKey solicitud, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        var usuario = await usuarios.ObtenerPorIdPublicoAsync(usuarioIdPublico, cancellationToken);
        if (usuario is not { Activo: true })
        {
            return ApiResponse<ApiKeyCreada>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden003, AppResponseCodes.Messages.BusinessErrors.Forbidden003);
        }

        if (solicitud is null || !Enum.IsDefined(solicitud.Ambiente))
        {
            return ApiResponse<ApiKeyCreada>.Invalid("ambiente", AppResponseMessages.BusinessErrors.Validation054, AppResponseCodes.Messages.BusinessErrors.Validation054);
        }

        if (!solicitud.PermiteConsulta && !solicitud.PermiteEmision)
        {
            return ApiResponse<ApiKeyCreada>.Invalid("permisos", AppResponseMessages.BusinessErrors.Validation055, AppResponseCodes.Messages.BusinessErrors.Validation055);
        }

        var nombre = TextHelper.Clean(solicitud.Nombre);
        if (nombre is null || nombre.Length > 80)
        {
            return ApiResponse<ApiKeyCreada>.Invalid("nombre", AppResponseMessages.BusinessErrors.Validation056, AppResponseCodes.Messages.BusinessErrors.Validation056);
        }
        if (solicitud.Expira is { } vence && vence <= reloj.GetUtcNow().UtcDateTime)
        {
            return ApiResponse<ApiKeyCreada>.Invalid("expira", AppResponseMessages.BusinessErrors.Validation057, AppResponseCodes.Messages.BusinessErrors.Validation057);
        }
        if (await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken) is not { } cuentaId)
        {
            return ApiResponse<ApiKeyCreada>.NotFound(AppResponseMessages.BusinessErrors.NotFound004, AppResponseCodes.Messages.BusinessErrors.NotFound004);
        }
        return await empresas.EjecutarConBloqueoCuentaAsync(cuentaId, async () =>
        {
            if (await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken) != cuentaId)
            {
                return ApiResponse<ApiKeyCreada>.NotFound(AppResponseMessages.BusinessErrors.NotFound004, AppResponseCodes.Messages.BusinessErrors.NotFound004);
            }

            var permitido = await suscripciones.PuedeUsarApiAsync(empresaId, cancellationToken);
            if (!permitido.Status)
            {
                return ApiResponse<ApiKeyCreada>.Forbidden(permitido.Message, permitido.MessageCode);
            }

            var ambiente = solicitud.Ambiente;
            var prefijo = Convert.ToHexString(RandomNumberGenerator.GetBytes(5)).ToLowerInvariant();
            var secreto = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).Replace('+', '-').Replace('/', '_').TrimEnd('=');
            var clave = $"isp_{(ambiente == AmbienteApiKey.Produccion ? "live" : "test")}_{prefijo}_{secreto}";
            var apiKey = new ApiKey { CuentaId = cuentaId, EmpresaId = empresaId, Nombre = nombre, Prefijo = prefijo, HashClave = hasher.Generar(clave), Ambiente = ambiente, Expira = solicitud.Expira, PermiteConsulta = solicitud.PermiteConsulta, PermiteEmision = solicitud.PermiteEmision };
            apiKeys.Agregar(apiKey);
            apiKeys.Auditar(new Auditoria { CuentaId = cuentaId, EmpresaId = empresaId, UsuarioId = usuario.Id, Ip = cliente.Ip is { Length: > 45 } ip ? ip[..45] : cliente.Ip, Accion = "api-key.creada", Entidad = "ApiKey", EntidadId = apiKey.IdPublico.ToString(), Detalle = System.Text.Json.JsonSerializer.Serialize(new { prefijo, ambiente, apiKey.PermiteConsulta, apiKey.PermiteEmision }), Fecha = reloj.GetUtcNow().UtcDateTime });
            await apiKeys.GuardarCambiosAsync(cancellationToken);

            return ApiResponse<ApiKeyCreada>.Ok(new ApiKeyCreada(Mapear(apiKey), clave), AppResponseMessages.EndpointOperations.ApiKeysCrear, AppResponseCodes.Messages.EndpointOperations.ApiKeysCrear);
        }, cancellationToken);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="usuarioIdPublico">Usuario autenticado que realiza la operación.</param>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<ApiResponse<ApiKeyDetalle>> RevocarAsync(int empresaId, Guid usuarioIdPublico, Guid idPublico, CancellationToken cancellationToken = default)
    {
        var usuario = await usuarios.ObtenerPorIdPublicoAsync(usuarioIdPublico, cancellationToken);
        if (usuario is not { Activo: true })
        {
            return ApiResponse<ApiKeyDetalle>.Forbidden(AppResponseMessages.BusinessErrors.Forbidden003, AppResponseCodes.Messages.BusinessErrors.Forbidden003);
        }

        var apiKey = await apiKeys.ObtenerAsync(empresaId, idPublico, cancellationToken);
        if (apiKey is null)
        {
            return ApiResponse<ApiKeyDetalle>.NotFound(AppResponseMessages.BusinessErrors.NotFound013, AppResponseCodes.Messages.BusinessErrors.NotFound013);
        }
        apiKey.Revocada = true;
        apiKeys.Auditar(new Auditoria { CuentaId = apiKey.CuentaId, EmpresaId = empresaId, UsuarioId = usuario.Id, Ip = cliente.Ip is { Length: > 45 } ip ? ip[..45] : cliente.Ip, ApiKeyId = apiKey.Id, Accion = "api-key.revocada", Entidad = "ApiKey", EntidadId = apiKey.IdPublico.ToString(), Detalle = $"{{\"prefijo\":\"{apiKey.Prefijo}\"}}", Fecha = reloj.GetUtcNow().UtcDateTime });
        await apiKeys.GuardarCambiosAsync(cancellationToken);

        return ApiResponse<ApiKeyDetalle>.Ok(Mapear(apiKey), AppResponseMessages.EndpointOperations.ApiKeysRevocar, AppResponseCodes.Messages.EndpointOperations.ApiKeysRevocar);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="k">Valor de entrada 'k'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static ApiKeyDetalle Mapear(ApiKey k)
    {
        return new(k.IdPublico, k.Nombre, k.Prefijo, k.Ambiente, k.Expira, k.UltimoUso, k.Revocada, k.CreadoEl, k.PermiteConsulta, k.PermiteEmision);
    }
}