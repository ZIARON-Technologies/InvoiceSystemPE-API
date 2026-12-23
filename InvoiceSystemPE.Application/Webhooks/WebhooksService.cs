using InvoiceSystemPE.Common;
using InvoiceSystemPE.Application.Comun;
using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using System.Security.Cryptography;

namespace InvoiceSystemPE.Application.Webhooks;

/// <summary>Datos para registrar o editar un destino de eventos.</summary>
public sealed record DatosWebhook(string Url, IReadOnlyList<string> Eventos, bool Activo);

/// <summary>Webhook visible para el cliente. El secreto solo se retorna al crearlo o regenerarlo.</summary>
public sealed record WebhookDetalle(Guid IdPublico, string Url, IReadOnlyList<string> Eventos, bool Activo, DateTime? UltimaEntregaEl, string Secreto = null);

/// <summary>Evento al que se puede suscribir un webhook.</summary>
public sealed record EventoWebhook(string Codigo, string Descripcion);

/// <summary>Una entrega (intento de aviso) de un webhook, para el historial.</summary>
public sealed record EntregaWebhook(Guid IdPublico, string Evento, string IdEvento, EstadoEntregaWebhook Estado, int Intentos, int? CodigoRespuesta, DateTime? EntregadaEl, DateTime? ProximoIntento);

/// <summary>Administra los destinos de eventos de integraciones de una empresa.</summary>
public interface IWebhooksService
{
    /// <summary>Eventos que se pueden elegir al registrar un webhook.</summary>
    ApiResponse<IReadOnlyList<EventoWebhook>> Eventos();

    /// <summary>Últimas entregas de un webhook (historial con su estado y la respuesta HTTP).</summary>
    Task<ApiResponse<IReadOnlyList<EntregaWebhook>>> EntregasAsync(Guid idPublico, CancellationToken cancellationToken = default);

    Task<ApiResponse<IReadOnlyList<WebhookDetalle>>> ListarAsync(CancellationToken cancellationToken = default);
    Task<ApiResponse<WebhookDetalle>> CrearAsync(int empresaId, DatosWebhook datos, CancellationToken cancellationToken = default);
    Task<ApiResponse<WebhookDetalle>> ActualizarAsync(Guid idPublico, DatosWebhook datos, CancellationToken cancellationToken = default);
    Task<ApiResponse<WebhookDetalle>> RegenerarSecretoAsync(Guid idPublico, CancellationToken cancellationToken = default);
    Task<ApiResponse<bool>> EliminarAsync(Guid idPublico, CancellationToken cancellationToken = default);
}

/// <inheritdoc />
public sealed class WebhooksService(IRepositorioWebhooks webhooks, IProtectorDatosSensibles protector, IRegistroAuditoria auditoria) : IWebhooksService
{
    /// <summary>Eventos disponibles; la UI los lista desde <c>GET api/webhooks/eventos</c>.</summary>
    private static readonly IReadOnlyList<EventoWebhook> Disponibles =
    [
        new("comprobante.estado-cambiado", AppResponseMessages.Webhook.DocumentStatusChanged),
        new("guia-remision.estado-cambiado", AppResponseMessages.Webhook.GuideStatusChanged)
    ];

    private static readonly HashSet<string> EventosPermitidos = new(Disponibles.Select(x => x.Codigo), StringComparer.Ordinal);

    /// <summary>Cantidad de entregas que muestra el historial.</summary>
    private const int EntregasRecientes = 20;

    /// <inheritdoc />
    public ApiResponse<IReadOnlyList<EventoWebhook>> Eventos() => ApiResponse<IReadOnlyList<EventoWebhook>>.Ok(Disponibles, AppResponseMessages.Operations.WebhookEventsListed, AppResponseCodes.Messages.Operations.WebhookEventsListed);

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<EntregaWebhook>>> EntregasAsync(Guid idPublico, CancellationToken cancellationToken = default)
    {
        var webhook = await webhooks.ObtenerAsync(idPublico, cancellationToken);
        if (webhook is null)
        {
            return ApiResponse<IReadOnlyList<EntregaWebhook>>.NotFound(AppResponseMessages.Webhook.NotFound, AppResponseCodes.Messages.Webhook.NotFound);
        }

        var entregas = await webhooks.RecientesAsync(webhook.Id, EntregasRecientes, cancellationToken);

        return ApiResponse<IReadOnlyList<EntregaWebhook>>.Ok([.. entregas.Select(x => new EntregaWebhook(x.IdPublico, x.Evento, x.IdEvento, x.Estado, x.Intentos, x.CodigoRespuesta, x.EntregadaEl, x.ProximoIntento))], AppResponseMessages.Operations.WebhookDeliveriesListed, AppResponseCodes.Messages.Operations.WebhookDeliveriesListed);
    }

    public async Task<ApiResponse<IReadOnlyList<WebhookDetalle>>> ListarAsync(CancellationToken cancellationToken = default)
    {
        var items = await webhooks.ListarAsync(cancellationToken);

        return ApiResponse<IReadOnlyList<WebhookDetalle>>.Ok([.. items.Select(x => Mapear(x))], AppResponseMessages.Operations.WebhooksListed, AppResponseCodes.Messages.Operations.WebhooksListed);
    }

    public async Task<ApiResponse<WebhookDetalle>> CrearAsync(int empresaId, DatosWebhook datos, CancellationToken cancellationToken = default)
    {
        var validacion = Validar(datos);
        if (!validacion.Status)
        {
            return ApiResponse<WebhookDetalle>.Invalid(validacion.FieldErrors, validacion.MessageCode, validacion.MessageCodes);
        }

        var secreto = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
        var webhook = new Webhook
        {
            EmpresaId = empresaId,
            Url = validacion.Value.Url,
            Eventos = string.Join(',', validacion.Value.Eventos),
            Activo = validacion.Value.Activo,
            SecretoProtegido = protector.Proteger(secreto)
        };
        webhooks.Agregar(webhook);
        await webhooks.GuardarCambiosAsync(cancellationToken);
        // La URL puede llevar credenciales del cliente en la consulta: se audita solo el servidor.
        await auditoria.RegistrarOperacionAsync(AccionesAuditoria.WebhookCreado, empresaId, nameof(Webhook), webhook.IdPublico.ToString(), new { Servidor = Servidor(webhook.Url), webhook.Eventos, webhook.Activo }, cancellationToken);

        return ApiResponse<WebhookDetalle>.Ok(Mapear(webhook, secreto), AppResponseMessages.Operations.WebhookCreated, AppResponseCodes.Messages.Operations.WebhookCreated);
    }

    public async Task<ApiResponse<WebhookDetalle>> ActualizarAsync(Guid idPublico, DatosWebhook datos, CancellationToken cancellationToken = default)
    {
        var webhook = await webhooks.ObtenerAsync(idPublico, cancellationToken);
        if (webhook is null)
        {
            return ApiResponse<WebhookDetalle>.NotFound(AppResponseMessages.Webhook.NotFound, AppResponseCodes.Messages.Webhook.NotFound);
        }

        var validacion = Validar(datos);
        if (!validacion.Status)
        {
            return ApiResponse<WebhookDetalle>.Invalid(validacion.FieldErrors, validacion.MessageCode, validacion.MessageCodes);
        }

        webhook.Url = validacion.Value.Url;
        webhook.Eventos = string.Join(',', validacion.Value.Eventos);
        webhook.Activo = validacion.Value.Activo;
        await webhooks.GuardarCambiosAsync(cancellationToken);
        await auditoria.RegistrarOperacionAsync(AccionesAuditoria.WebhookActualizado, webhook.EmpresaId, nameof(Webhook), webhook.IdPublico.ToString(), new { Servidor = Servidor(webhook.Url), webhook.Eventos, webhook.Activo }, cancellationToken);

        return ApiResponse<WebhookDetalle>.Ok(Mapear(webhook), AppResponseMessages.Operations.WebhookUpdated, AppResponseCodes.Messages.Operations.WebhookUpdated);
    }

    public async Task<ApiResponse<WebhookDetalle>> RegenerarSecretoAsync(Guid idPublico, CancellationToken cancellationToken = default)
    {
        var webhook = await webhooks.ObtenerAsync(idPublico, cancellationToken);
        if (webhook is null)
        {
            return ApiResponse<WebhookDetalle>.NotFound(AppResponseMessages.Webhook.NotFound, AppResponseCodes.Messages.Webhook.NotFound);
        }

        var secreto = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
        webhook.SecretoProtegido = protector.Proteger(secreto);
        await webhooks.GuardarCambiosAsync(cancellationToken);
        await auditoria.RegistrarOperacionAsync(AccionesAuditoria.WebhookSecretoRegenerado, webhook.EmpresaId, nameof(Webhook), webhook.IdPublico.ToString(), null, cancellationToken);

        return ApiResponse<WebhookDetalle>.Ok(Mapear(webhook, secreto), AppResponseMessages.Operations.WebhookSecretRegenerated, AppResponseCodes.Messages.Operations.WebhookSecretRegenerated);
    }

    public async Task<ApiResponse<bool>> EliminarAsync(Guid idPublico, CancellationToken cancellationToken = default)
    {
        var webhook = await webhooks.ObtenerAsync(idPublico, cancellationToken);
        if (webhook is null)
        {
            return ApiResponse<bool>.NotFound(AppResponseMessages.Webhook.NotFound, AppResponseCodes.Messages.Webhook.NotFound);
        }

        webhooks.Eliminar(webhook);
        await webhooks.GuardarCambiosAsync(cancellationToken);
        await auditoria.RegistrarOperacionAsync(AccionesAuditoria.WebhookEliminado, webhook.EmpresaId, nameof(Webhook), webhook.IdPublico.ToString(), new { Servidor = Servidor(webhook.Url) }, cancellationToken);

        return ApiResponse<bool>.Ok(true);
    }

    private static ApiResponse<DatosWebhook> Validar(DatosWebhook datos)
    {
        if (datos is null || !Uri.TryCreate(datos.Url?.Trim(), UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps || !string.IsNullOrEmpty(uri.UserInfo) || !DireccionesRed.EsHostPublico(uri.Host))
        {
            return ApiResponse<DatosWebhook>.Invalid("url", AppResponseMessages.Webhook.InvalidUrl, AppResponseCodes.Messages.Webhook.InvalidUrl);
        }

        var eventos = (datos.Eventos ?? []).Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()).Distinct(StringComparer.Ordinal).ToList();
        if (eventos.Count == 0 || eventos.Any(x => !EventosPermitidos.Contains(x)))
        {
            return ApiResponse<DatosWebhook>.Invalid("eventos", AppResponseMessages.Webhook.InvalidEvents, AppResponseCodes.Messages.Webhook.InvalidEvents);
        }

        return ApiResponse<DatosWebhook>.Ok(new DatosWebhook(uri.AbsoluteUri, eventos, datos.Activo));
    }

    private static WebhookDetalle Mapear(Webhook webhook, string secreto = null)
    {
        return new WebhookDetalle(webhook.IdPublico, webhook.Url, webhook.Eventos.Split(',', StringSplitOptions.RemoveEmptyEntries), webhook.Activo, webhook.UltimaEntregaEl, secreto);
    }

    /// <summary>
    /// Servidor de la URL (sin ruta ni consulta), para auditar sin copiar posibles credenciales del cliente.
    /// </summary>
    /// <param name="url">URL del webhook.</param>
    /// <returns>El servidor, o null si la URL no es válida.</returns>
    private static string Servidor(string url)
    {
        return Uri.TryCreate(url, UriKind.Absolute, out var uri) ? uri.Host : null;
    }
}