namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Configuración del proceso de renovaciones en entorno de prueba.</summary>
public sealed class OpcionesRenovacionAutomatica
{
    /// <summary>Sección de configuración.</summary>
    public const string Seccion = "Pagos:RenovacionAutomatica";

    /// <summary>Habilita expresamente el proceso de prueba.</summary>
    public bool Habilitado { get; set; }

    /// <summary>Horas previas al vencimiento para evaluar una renovación.</summary>
    public int AnticipacionHoras { get; set; }

    /// <summary>Intervalo entre recorridos del proceso.</summary>
    public int IntervaloSegundos { get; set; }

    /// <summary>Máximo de autorizaciones a evaluar en cada recorrido.</summary>
    public int TamanoLote { get; set; }
}