using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Suscripción HTTPS de una empresa para recibir eventos de su propia información.</summary>
public class Webhook : AuditableEntity, ICompanyOwned
{
    /// <summary>
    /// Identificador interno.
    /// </summary>
    public long Id { get; set; }
    /// <summary>
    /// Identificador público que expone la API.
    /// </summary>
    public Guid PublicId { get; set; } = Guid.NewGuid();
    /// <summary>
    /// Empresa dueña del registro.
    /// </summary>
    public int CompanyId { get; set; }
    /// <summary>
    /// URL HTTPS a la que se envían los eventos.
    /// </summary>
    public string Url { get; set; }
    /// <summary>
    /// Secreto para firmar los envíos, cifrado con Data Protection.
    /// </summary>
    public string ProtectedSecret { get; set; }
    /// <summary>
    /// Eventos suscritos, separados por comas.
    /// </summary>
    public string Events { get; set; }
    /// <summary>
    /// Indica si el webhook recibe eventos.
    /// </summary>
    public bool Active { get; set; } = true;
    /// <summary>
    /// Fecha (UTC) de la última entrega exitosa.
    /// </summary>
    public DateTime? LastDeliveryAt { get; set; }
    /// <summary>
    /// Empresa dueña del webhook.
    /// </summary>
    public Company Company { get; set; }
    /// <summary>
    /// Entregas realizadas o pendientes.
    /// </summary>
    public ICollection<WebhookDelivery> Deliveries { get; set; } = [];
}