using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Application.Suscripciones;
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
    Task<Resultado<IReadOnlyList<ApiKeyDetalle>>> ListarAsync(int empresaId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Crea el recurso solicitado.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="usuarioIdPublico">Usuario autenticado que realiza la operación.</param>
    /// <param name="solicitud">Datos solicitados para la operación.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Resultado<ApiKeyCreada>> CrearAsync(int empresaId, Guid usuarioIdPublico, SolicitudApiKey solicitud, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="empresaId">Identificador interno de la empresa activa.</param>
    /// <param name="usuarioIdPublico">Usuario autenticado que realiza la operación.</param>
    /// <param name="idPublico">Identificador público del recurso.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task<Resultado<ApiKeyDetalle>> RevocarAsync(int empresaId, Guid usuarioIdPublico, Guid idPublico, CancellationToken cancellationToken = default);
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
    public async Task<Resultado<IReadOnlyList<ApiKeyDetalle>>> ListarAsync(int empresaId, CancellationToken cancellationToken = default)
    {
        if (await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken) is null)
        {
            return Resultado<IReadOnlyList<ApiKeyDetalle>>.NoEncontrado("No encontramos la empresa activa.");
        }

        return Resultado<IReadOnlyList<ApiKeyDetalle>>.Ok([.. (await apiKeys.ListarAsync(empresaId, cancellationToken)).Select(Mapear)]);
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
    public async Task<Resultado<ApiKeyCreada>> CrearAsync(int empresaId, Guid usuarioIdPublico, SolicitudApiKey solicitud, CancellationToken cancellationToken = default)
#pragma warning restore S3776
    {
        var usuario = await usuarios.ObtenerPorIdPublicoAsync(usuarioIdPublico, cancellationToken);
        if (usuario is not { Activo: true })
        {
            return Resultado<ApiKeyCreada>.Prohibido("El usuario no está disponible para administrar integraciones.");
        }

        if (solicitud is null || !Enum.IsDefined(solicitud.Ambiente))
        {
            return Resultado<ApiKeyCreada>.Invalido("ambiente", "Selecciona un ambiente válido para la integración.");
        }

        if (!solicitud.PermiteConsulta && !solicitud.PermiteEmision)
        {
            return Resultado<ApiKeyCreada>.Invalido("permisos", "Selecciona al menos un permiso para esta integración.");
        }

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
        return await empresas.EjecutarConBloqueoCuentaAsync(cuentaId, async () =>
        {
            if (await seguridad.CuentaDeEmpresaAsync(empresaId, cancellationToken) != cuentaId)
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
            var secreto = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).Replace('+', '-').Replace('/', '_').TrimEnd('=');
            var clave = $"isp_{(ambiente == AmbienteApiKey.Produccion ? "live" : "test")}_{prefijo}_{secreto}";
            var apiKey = new ApiKey { CuentaId = cuentaId, EmpresaId = empresaId, Nombre = nombre, Prefijo = prefijo, HashClave = hasher.Generar(clave), Ambiente = ambiente, Expira = solicitud.Expira, PermiteConsulta = solicitud.PermiteConsulta, PermiteEmision = solicitud.PermiteEmision };
            apiKeys.Agregar(apiKey);
            apiKeys.Auditar(new Auditoria { CuentaId = cuentaId, EmpresaId = empresaId, UsuarioId = usuario.Id, Ip = cliente.Ip is { Length: > 45 } ip ? ip[..45] : cliente.Ip, Accion = "api-key.creada", Entidad = "ApiKey", EntidadId = apiKey.IdPublico.ToString(), Detalle = System.Text.Json.JsonSerializer.Serialize(new { prefijo, ambiente, apiKey.PermiteConsulta, apiKey.PermiteEmision }), Fecha = reloj.GetUtcNow().UtcDateTime });
            await apiKeys.GuardarCambiosAsync(cancellationToken);

            return Resultado<ApiKeyCreada>.Ok(new ApiKeyCreada(Mapear(apiKey), clave));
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
    public async Task<Resultado<ApiKeyDetalle>> RevocarAsync(int empresaId, Guid usuarioIdPublico, Guid idPublico, CancellationToken cancellationToken = default)
    {
        var usuario = await usuarios.ObtenerPorIdPublicoAsync(usuarioIdPublico, cancellationToken);
        if (usuario is not { Activo: true })
        {
            return Resultado<ApiKeyDetalle>.Prohibido("El usuario no está disponible para administrar integraciones.");
        }

        var apiKey = await apiKeys.ObtenerAsync(empresaId, idPublico, cancellationToken);
        if (apiKey is null)
        {
            return Resultado<ApiKeyDetalle>.NoEncontrado("No encontramos la API key.");
        }
        apiKey.Revocada = true;
        apiKeys.Auditar(new Auditoria { CuentaId = apiKey.CuentaId, EmpresaId = empresaId, UsuarioId = usuario.Id, Ip = cliente.Ip is { Length: > 45 } ip ? ip[..45] : cliente.Ip, ApiKeyId = apiKey.Id, Accion = "api-key.revocada", Entidad = "ApiKey", EntidadId = apiKey.IdPublico.ToString(), Detalle = $"{{\"prefijo\":\"{apiKey.Prefijo}\"}}", Fecha = reloj.GetUtcNow().UtcDateTime });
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
        return new(k.IdPublico, k.Nombre, k.Prefijo, k.Ambiente, k.Expira, k.UltimoUso, k.Revocada, k.CreadoEl, k.PermiteConsulta, k.PermiteEmision);
    }
}