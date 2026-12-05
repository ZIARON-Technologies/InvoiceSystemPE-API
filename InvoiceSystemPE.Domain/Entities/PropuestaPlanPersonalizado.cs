using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Oferta comercial inmutable; su aceptación no implica contratación ni cobro.</summary>
public sealed class PropuestaPlanPersonalizado
{
    /// <summary>Identificador interno.</summary>
    public long Id { get; set; }

    /// <summary>Identificador público de la propuesta.</summary>
    public Guid IdPublico { get; set; } = Guid.NewGuid();

    /// <summary>Solicitud que origina la propuesta.</summary>
    public long SolicitudId { get; set; }

    /// <summary>Plan del catálogo que sirve de base a la contratación.</summary>
    public short PlanBaseId { get; set; }

    /// <summary>Código del plan base al publicar la propuesta.</summary>
    public string CodigoPlanBase { get; set; }

    /// <summary>Nombre del plan base al publicar la propuesta.</summary>
    public string NombrePlanBase { get; set; }

    /// <summary>Precio por ciclo.</summary>
    public decimal Precio { get; set; }

    /// <summary>Precio de renovación por ciclo; nulo indica que la propuesta no autoriza renovaciones automáticas.</summary>
    public decimal? PrecioRenovacion { get; set; }

    /// <summary>Moneda de la propuesta.</summary>
    public string Moneda { get; set; }

    /// <summary>Frecuencia de facturación.</summary>
    public CicloFacturacion Ciclo { get; set; }

    /// <summary>Límite de empresas; nulo indica ilimitado.</summary>
    public int? MaxEmpresas { get; set; }

    /// <summary>Límite de usuarios; nulo indica ilimitado.</summary>
    public int? MaxUsuarios { get; set; }

    /// <summary>Límite mensual de comprobantes; nulo indica ilimitado.</summary>
    public int? MaxComprobantes { get; set; }

    /// <summary>Habilita el beneficio de API pública.</summary>
    public bool PermiteApi { get; set; }

    /// <summary>Descripción de las condiciones comerciales.</summary>
    public string Condiciones { get; set; }

    /// <summary>Fecha UTC de vencimiento para aceptar.</summary>
    public DateTime VenceEl { get; set; }

    /// <summary>Fecha UTC de creación.</summary>
    public DateTime CreadoEl { get; set; }

    /// <summary>Operador que publicó la propuesta.</summary>
    public Guid CreadoPor { get; set; }

    /// <summary>Versión correlativa dentro de la solicitud.</summary>
    public int Version { get; set; }

    /// <summary>Instante UTC de sustitución por una propuesta posterior.</summary>
    public DateTime? ReemplazadaEl { get; set; }

    /// <summary>Fecha UTC en que el titular la aceptó.</summary>
    public DateTime? AceptadoEl { get; set; }

    /// <summary>Titular que aceptó la propuesta.</summary>
    public Guid? AceptadoPor { get; set; }

    /// <summary>Plan base de catálogo.</summary>
    public Plan PlanBase { get; set; }

    /// <summary>Solicitud de origen.</summary>
    public SolicitudPlanPersonalizado Solicitud { get; set; }
}