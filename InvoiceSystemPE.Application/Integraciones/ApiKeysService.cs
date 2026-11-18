using System.Security.Cryptography;

using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Application.Suscripciones;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Application.Integraciones;

public sealed record SolicitudApiKey(string Nombre, AmbienteApiKey Ambiente, DateTime? Expira);
public sealed record ApiKeyDetalle(Guid IdPublico, string Nombre, string Prefijo, AmbienteApiKey Ambiente, DateTime? Expira, DateTime? UltimoUso, bool Revocada, DateTime CreadoEl);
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
    Task<Resultado<IReadOnlyList<ApiKeyDetalle>>> ListarAsync(int empresaId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Crea el recurso solicitado.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="solicitud">Datos solicitados para la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Resultado<ApiKeyCreada>> CrearAsync(int empresaId, SolicitudApiKey solicitud, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Resultado<ApiKeyDetalle>> RevocarAsync(int empresaId, Guid idPublico, CancellationToken cancellationToken = default);
}

/// <inheritdoc />
public sealed class ApiKeysService(IRepositorioApiKeys apiKeys, IRepositorioSeguridad seguridad, ISuscripcionesService suscripciones, IHasherClave hasher, TimeProvider reloj) : IApiKeysService
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<Resultado<IReadOnlyList<ApiKeyDetalle>>> ListarAsync(int empresaId, CancellationToken cancellationToken = default)
    {
        var permitido = await suscripciones.PuedeUsarApiAsync(empresaId, cancellationToken);
        if (!permitido.Exito)
        {
            return Resultado<IReadOnlyList<ApiKeyDetalle>>.Prohibido(permitido.Mensaje);
        }
        return Resultado<IReadOnlyList<ApiKeyDetalle>>.Ok((await apiKeys.ListarAsync(empresaId, cancellationToken)).Select(Mapear).ToList());
    }

    /// <summary>
    /// Crea el recurso solicitado.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="solicitud">Datos solicitados para la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<Resultado<ApiKeyCreada>> CrearAsync(int empresaId, SolicitudApiKey solicitud, CancellationToken cancellationToken = default)
    {
        var nombre = Texto.Limpiar(solicitud.Nombre);
        if (nombre is null || nombre.Length > 80)
        {
            return Resultado<ApiKeyCreada>.Invalido("nombre", "Escribe un nombre de hasta 80 caracteres para identificar esta integración.");
        }
        if (solicitud.Expira is { } vence && vence <= reloj.GetUtcNow().UtcDateTime)
        {
            return Resultado<ApiKeyCreada>.Invalido("expira", "La fecha de vencimiento debe ser futura.");
        }
        if (await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken) is not { } cuentaId)
        {
            return Resultado<ApiKeyCreada>.NoEncontrado("No encontramos la empresa activa.");
        }
        var permitido = await suscripciones.PuedeUsarApiAsync(empresaId, cancellationToken);
        if (!permitido.Exito)
        {
            return Resultado<ApiKeyCreada>.Prohibido(permitido.Mensaje);
        }
        var ambiente = solicitud.Ambiente;
        var prefijo = Convert.ToHexString(RandomNumberGenerator.GetBytes(5)).ToLowerInvariant();
        var secreto = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).Replace('+', 'A').Replace('/', 'B').TrimEnd('=');
        var clave = $"isp_{(ambiente == AmbienteApiKey.Produccion ? "live" : "test")}_{prefijo}_{secreto}";
        var apiKey = new ApiKey { CuentaId = cuentaId, EmpresaId = empresaId, Nombre = nombre, Prefijo = prefijo, HashClave = hasher.Generar(clave), Ambiente = ambiente, Expira = solicitud.Expira };
        apiKeys.Agregar(apiKey);
        apiKeys.Auditar(new Auditoria { CuentaId = cuentaId, EmpresaId = empresaId, Accion = "api-key.creada", Entidad = "ApiKey", EntidadId = apiKey.IdPublico.ToString(), Detalle = $"{{\"prefijo\":\"{prefijo}\",\"ambiente\":\"{ambiente}\"}}", Fecha = reloj.GetUtcNow().UtcDateTime });
        await apiKeys.GuardarCambiosAsync(cancellationToken);

        return Resultado<ApiKeyCreada>.Ok(new ApiKeyCreada(Mapear(apiKey), clave));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task<Resultado<ApiKeyDetalle>> RevocarAsync(int empresaId, Guid idPublico, CancellationToken cancellationToken = default)
    {
        var apiKey = await apiKeys.ObtenerAsync(empresaId, idPublico, cancellationToken);
        if (apiKey is null)
        {
            return Resultado<ApiKeyDetalle>.NoEncontrado("No encontramos la API key.");
        }
        apiKey.Revocada = true;
        apiKeys.Auditar(new Auditoria { CuentaId = apiKey.CuentaId, EmpresaId = empresaId, ApiKeyId = apiKey.Id, Accion = "api-key.revocada", Entidad = "ApiKey", EntidadId = apiKey.IdPublico.ToString(), Detalle = $"{{\"prefijo\":\"{apiKey.Prefijo}\"}}", Fecha = reloj.GetUtcNow().UtcDateTime });
        await apiKeys.GuardarCambiosAsync(cancellationToken);

        return Resultado<ApiKeyDetalle>.Ok(Mapear(apiKey));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="k">Valor de entrada 'k'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static ApiKeyDetalle Mapear(ApiKey k)
    {
        return new(k.IdPublico, k.Nombre, k.Prefijo, k.Ambiente, k.Expira, k.UltimoUso, k.Revocada, k.CreadoEl);
    }
}