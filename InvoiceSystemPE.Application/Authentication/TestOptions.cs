namespace InvoiceSystemPE.Application.Authentication;

/// <summary>Configuración del período de prueba de las cuentas nuevas.</summary>
public sealed class TestOptions
{
    /// <summary>Código del plan activo de prueba en el catálogo.</summary>
    public string PlanCode { get; set; }

    /// <summary>Duración de la prueba en días.</summary>
    public int DurationDays { get; set; }
}