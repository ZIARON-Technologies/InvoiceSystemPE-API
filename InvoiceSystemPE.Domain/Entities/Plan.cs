namespace InvoiceSystemPE.Domain.Entities;

/// <summary>
/// Plan comercial: define los límites de una cuenta.
/// </summary>
public class Plan : EntidadAuditable
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public short Id { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Codigo { get; set; } = null!;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Nombre { get; set; } = null!;

    /// <summary>Precio mensual en soles; cero durante el período de prueba.</summary>
    public decimal PrecioMensual { get; set; }

    /// <summary>Precio anual en soles; contempla el descuento por pago adelantado.</summary>
    public decimal PrecioAnual { get; set; }

    /// <summary>Texto comercial breve que se muestra al comparar planes.</summary>
    public string Descripcion { get; set; } = null!;

    /// <summary>Orden de presentación en la pantalla comercial.</summary>
    public short Orden { get; set; }

    /// <summary>Indica el plan recomendado para la mayoría de negocios.</summary>
    public bool Recomendado { get; set; }

    /// <summary>
    /// null = sin límite.
    /// </summary>
    public int? MaxEmpresas { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int? MaxUsuarios { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public int? MaxComprobantesMes { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public bool PermiteApi { get; set; }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public bool Activo { get; set; } = true;

    /// <summary>Beneficios visibles del plan.</summary>
    public ICollection<PlanBeneficio> Beneficios { get; set; } = [];
}