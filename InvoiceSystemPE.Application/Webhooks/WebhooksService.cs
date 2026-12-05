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
    IReadOnlyList<EventoWebhook> Eventos();

    /// <summary>Últimas entregas de un webhook (historial con su estado y la respuesta HTTP).</summary>
    Task<Resultado<IReadOnlyList<EntregaWebhook>>> EntregasAsync(Guid idPublico, CancellationToken cancellationToken = default);

    Task<Resultado<IReadOnlyList<WebhookDetalle>>> ListarAsync(CancellationToken cancellationToken = default);
    Task<Resultado<WebhookDetalle>> CrearAsync(int empresaId, DatosWebhook datos, CancellationToken cancellationToken = default);
    Task<Resultado<WebhookDetalle>> ActualizarAsync(Guid idPublico, DatosWebhook datos, CancellationToken cancellationToken = default);
    Task<Resultado<WebhookDetalle>> RegenerarSecretoAsync(Guid idPublico, CancellationToken cancellationToken = default);
    Task<Resultado<bool>> EliminarAsync(Guid idPublico, CancellationToken cancellationToken = default);
}

/// <inheritdoc />
public sealed class WebhooksService(IRepositorioWebhooks webhooks, IProtectorDatosSensibles protector, IRegistroAuditoria auditoria) : IWebhooksService
{
#pragma warning disable S1192
    /// <summary>Eventos disponibles; la UI los lista desde <c>GET api/webhooks/eventos</c>.</summary>
    private static readonly IReadOnlyList<EventoWebhook> Disponibles =
    [
        new("comprobante.estado-cambiado", "Cambia el estado de un comprobante en SUNAT"),
        new("guia-remision.estado-cambiado", "Cambia el estado de una guía de remisión en SUNAT")
    ];

    private static readonly HashSet<string> EventosPermitidos = new(Disponibles.Select(x => x.Codigo), StringComparer.Ordinal);

    /// <summary>Cantidad de entregas que muestra el historial.</summary>
    private const int EntregasRecientes = 20;
    private const string Mensaje = "No encontramos el webhook.";
#pragma warning restore S1192

    /// <inheritdoc />
    public IReadOnlyList<EventoWebhook> Eventos() => Disponibles;

    /// <inheritdoc />
    public async Task<Resultado<IReadOnlyList<EntregaWebhook>>> EntregasAsync(Guid idPublico, CancellationToken cancellationToken = default)
    {
        var webhook = await webhooks.ObtenerAsync(idPublico, cancellationToken);
        if (webhook is null)
        {
            return Resultado<IReadOnlyList<EntregaWebhook>>.NoEncontrado(Mensaje);
        }

        var entregas = await webhooks.RecientesAsync(webhook.Id, EntregasRecientes, cancellationToken);

        return Resultado<IReadOnlyList<EntregaWebhook>>.Ok([.. entregas.Select(x => new EntregaWebhook(x.IdPublico, x.Evento, x.IdEvento, x.Estado, x.Intentos, x.CodigoRespuesta, x.EntregadaEl, x.ProximoIntento))]);
    }

    public async Task<Resultado<IReadOnlyList<WebhookDetalle>>> ListarAsync(CancellationToken cancellationToken = default)
    {
        var items = await webhooks.ListarAsync(cancellationToken);

        return Resultado<IReadOnlyList<WebhookDetalle>>.Ok([.. items.Select(x => Mapear(x))]);
    }

    public async Task<Resultado<WebhookDetalle>> CrearAsync(int empresaId, DatosWebhook datos, CancellationToken cancellationToken = default)
    {
        var validacion = Validar(datos);
        if (!validacion.Exito)
        {
            return Resultado<WebhookDetalle>.Invalido(validacion.Errores);
        }

        var secreto = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
        var webhook = new Webhook
        {
            EmpresaId = empresaId,
            Url = validacion.Valor.Url,
            Eventos = string.Join(',', validacion.Valor.Eventos),
            Activo = validacion.Valor.Activo,
            SecretoProtegido = protector.Proteger(secreto)
        };
        webhooks.Agregar(webhook);
        await webhooks.GuardarCambiosAsync(cancellationToken);
        // La URL puede llevar credenciales del cliente en la consulta: se audita solo el servidor.
        await auditoria.RegistrarOperacionAsync(AccionesAuditoria.WebhookCreado, empresaId, nameof(Webhook), webhook.IdPublico.ToString(), new { Servidor = Servidor(webhook.Url), webhook.Eventos, webhook.Activo }, cancellationToken);

        return Resultado<WebhookDetalle>.Ok(Mapear(webhook, secreto));
    }

    public async Task<Resultado<WebhookDetalle>> ActualizarAsync(Guid idPublico, DatosWebhook datos, CancellationToken cancellationToken = default)
    {
        var webhook = await webhooks.ObtenerAsync(idPublico, cancellationToken);
        if (webhook is null)
        {
            return Resultado<WebhookDetalle>.NoEncontrado("No encontramos el webhook.");
        }

        var validacion = Validar(datos);
        if (!validacion.Exito)
        {
            return Resultado<WebhookDetalle>.Invalido(validacion.Errores);
        }

        webhook.Url = validacion.Valor.Url;
        webhook.Eventos = string.Join(',', validacion.Valor.Eventos);
        webhook.Activo = validacion.Valor.Activo;
        await webhooks.GuardarCambiosAsync(cancellationToken);
        await auditoria.RegistrarOperacionAsync(AccionesAuditoria.WebhookActualizado, webhook.EmpresaId, nameof(Webhook), webhook.IdPublico.ToString(), new { Servidor = Servidor(webhook.Url), webhook.Eventos, webhook.Activo }, cancellationToken);

        return Resultado<WebhookDetalle>.Ok(Mapear(webhook));
    }

    public async Task<Resultado<WebhookDetalle>> RegenerarSecretoAsync(Guid idPublico, CancellationToken cancellationToken = default)
    {
        var webhook = await webhooks.ObtenerAsync(idPublico, cancellationToken);
        if (webhook is null)
        {
            return Resultado<WebhookDetalle>.NoEncontrado("No encontramos el webhook.");
        }

        var secreto = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
        webhook.SecretoProtegido = protector.Proteger(secreto);
        await webhooks.GuardarCambiosAsync(cancellationToken);
        await auditoria.RegistrarOperacionAsync(AccionesAuditoria.WebhookSecretoRegenerado, webhook.EmpresaId, nameof(Webhook), webhook.IdPublico.ToString(), null, cancellationToken);

        return Resultado<WebhookDetalle>.Ok(Mapear(webhook, secreto));
    }

    public async Task<Resultado<bool>> EliminarAsync(Guid idPublico, CancellationToken cancellationToken = default)
    {
        var webhook = await webhooks.ObtenerAsync(idPublico, cancellationToken);
        if (webhook is null)
        {
            return Resultado<bool>.NoEncontrado("No encontramos el webhook.");
        }

        webhooks.Eliminar(webhook);
        await webhooks.GuardarCambiosAsync(cancellationToken);
        await auditoria.RegistrarOperacionAsync(AccionesAuditoria.WebhookEliminado, webhook.EmpresaId, nameof(Webhook), webhook.IdPublico.ToString(), new { Servidor = Servidor(webhook.Url) }, cancellationToken);

        return Resultado<bool>.Ok(true);
    }

    private static Resultado<DatosWebhook> Validar(DatosWebhook datos)
    {
        if (datos is null || !Uri.TryCreate(datos.Url?.Trim(), UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps || !string.IsNullOrEmpty(uri.UserInfo) || !DireccionesRed.EsHostPublico(uri.Host))
        {
            return Resultado<DatosWebhook>.Invalido("url", "Indica una URL HTTPS pública y sin credenciales.");
        }

        var eventos = (datos.Eventos ?? []).Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()).Distinct(StringComparer.Ordinal).ToList();
        if (eventos.Count == 0 || eventos.Any(x => !EventosPermitidos.Contains(x)))
        {
            return Resultado<DatosWebhook>.Invalido("eventos", "Elige uno o más eventos permitidos.");
        }

        return Resultado<DatosWebhook>.Ok(new DatosWebhook(uri.AbsoluteUri, eventos, datos.Activo));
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