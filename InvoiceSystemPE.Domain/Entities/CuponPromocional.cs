namespace InvoiceSystemPE.Domain.Entities;

/// <summary>Regla promocional configurable; su existencia no implica que se haya aplicado a una orden.</summary>
public sealed class CuponPromocional : EntidadAuditable
{
    /// <summary>Identificador interno.</summary>
    public long Id { get; set; }

    /// <summary>Identificador público.</summary>
    public Guid IdPublico { get; set; } = Guid.NewGuid();

    /// <summary>Código comercial normalizado.</summary>
    public string Codigo { get; set; }

    /// <summary>Porcentaje de descuento sobre el precio aplicable.</summary>
    public decimal Porcentaje { get; set; }

    /// <summary>Inicio UTC incluido para aceptar el cupón.</summary>
    public DateTime VigenteDesde { get; set; }

    /// <summary>Fin UTC exclusivo, o nulo sin fecha final.</summary>
    public DateTime? VigenteHasta { get; set; }

    /// <summary>Duración en días o nulo cuando se usan meses o no tiene límite.</summary>
    public int? DuracionDias { get; set; }

    /// <summary>Duración en meses o nulo cuando se usan días o no tiene límite.</summary>
    public int? DuracionMeses { get; set; }

    /// <summary>Número máximo de redenciones o nulo sin límite.</summary>
    public int? MaxUsos { get; set; }

    /// <summary>Plan restringido o nulo para todos los planes elegibles.</summary>
    public short? PlanId { get; set; }

    /// <summary>Cuenta destinataria o nulo para cualquier cuenta elegible.</summary>
    public int? CuentaId { get; set; }

    /// <summary>Indica si puede ofrecerse a nuevos usos.</summary>
    public bool Activo { get; set; } = true;

    /// <summary>Plan opcional.</summary>
    public Plan Plan { get; set; }

    /// <summary>Cuenta destinataria opcional.</summary>
    public Cuenta Cuenta { get; set; }
}