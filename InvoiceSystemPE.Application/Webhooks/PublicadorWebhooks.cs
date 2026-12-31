using InvoiceSystemPE.Domain.Interfaces;
using System.Text.Json;

namespace InvoiceSystemPE.Application.Webhooks;

/// <summary>Encola eventos internos para integradores sin exponer entidades de dominio.</summary>
public interface IPublicadorWebhooks
{
    Task PublicarEstadoComprobanteAsync(int empresaId, Guid comprobanteIdPublico, string estado, string codigoSunat, CancellationToken cancellationToken = default);
}

/// <inheritdoc />
public sealed class PublicadorWebhooks(IRepositorioWebhooks repositorio) : IPublicadorWebhooks
{
    /// <summary>
    /// Opciones JSON de la web (camelCase), creadas una sola vez.
    /// </summary>
    private static readonly JsonSerializerOptions OpcionesJson = new(JsonSerializerDefaults.Web);

    private const string EventoEstadoComprobante = "comprobante.estado-cambiado";

    public async Task PublicarEstadoComprobanteAsync(int empresaId, Guid comprobanteIdPublico, string estado, string codigoSunat, CancellationToken cancellationToken = default)
    {
        var destinos = await repositorio.ActivosParaEventoAsync(empresaId, EventoEstadoComprobante, cancellationToken);
        if (destinos.Count == 0)
        {
            return;
        }

        var idEvento = $"comprobante:{comprobanteIdPublico}:{estado}:{codigoSunat}";
        var carga = JsonSerializer.Serialize(new { id = comprobanteIdPublico, estado, codigoSunat }, OpcionesJson);
        foreach (var destino in destinos)
        {
            repositorio.AgregarEntrega(new Domain.Entities.WebhookEntrega
            {
                EmpresaId = empresaId,
                WebhookId = destino.Id,
                Evento = EventoEstadoComprobante,
                IdEvento = idEvento,
                Carga = carga
            });
        }

        await repositorio.GuardarCambiosAsync(cancellationToken);
    }
}