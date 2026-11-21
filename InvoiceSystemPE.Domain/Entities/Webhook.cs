using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Suscripción HTTPS de una empresa para recibir eventos de su propia información.</summary>
public class Webhook : EntidadAuditable, IPerteneceAEmpresa
{
    public long Id { get; set; }
    public Guid IdPublico { get; set; } = Guid.NewGuid();
    public int EmpresaId { get; set; }
    public string Url { get; set; } = null!;
    public string SecretoProtegido { get; set; } = null!;
    public string Eventos { get; set; } = null!;
    public bool Activo { get; set; } = true;
    public DateTime? UltimaEntregaEl { get; set; }
    public Empresa Empresa { get; set; } = null!;
    public ICollection<WebhookEntrega> Entregas { get; set; } = [];
}