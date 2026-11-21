using InvoiceSystemPE.Common.Enums;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Intento auditable e idempotente de notificar un evento a un webhook.</summary>
public class WebhookEntrega : IPerteneceAEmpresa
{
    public long Id { get; set; }
    public Guid IdPublico { get; set; } = Guid.NewGuid();
    public int EmpresaId { get; set; }
    public long WebhookId { get; set; }
    public string Evento { get; set; } = null!;
    public string IdEvento { get; set; } = null!;
    public string Carga { get; set; } = null!;
    public EstadoEntregaWebhook Estado { get; set; } = EstadoEntregaWebhook.Pendiente;
    public int Intentos { get; set; }
    public DateTime? ProximoIntento { get; set; }
    public DateTime? EntregadaEl { get; set; }
    public int? CodigoRespuesta { get; set; }
    public string Respuesta { get; set; }
    public Webhook Webhook { get; set; } = null!;
}