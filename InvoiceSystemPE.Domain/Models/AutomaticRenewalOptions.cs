namespace InvoiceSystemPE.Domain.Models;

/// <summary>Configuración del proceso de renovaciones en entorno de prueba.</summary>
public sealed class AutomaticRenewalOptions
{
    /// <summary>Sección de configuración.</summary>
    public const string Section = "Payments:AutomaticRenewal";

    /// <summary>Habilita expresamente el proceso de prueba.</summary>
    public bool Enabled { get; set; }

    /// <summary>Horas previas al vencimiento para evaluar una renovación.</summary>
    public int AdvanceHours { get; set; }

    /// <summary>Intervalo entre recorridos del proceso.</summary>
    public int IntervalSeconds { get; set; }

    /// <summary>Máximo de autorizaciones a evaluar en cada recorrido.</summary>
    public int BatchSize { get; set; }
}