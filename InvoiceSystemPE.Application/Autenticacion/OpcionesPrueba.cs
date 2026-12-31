namespace InvoiceSystemPE.Application.Autenticacion;

/// <summary>Configuración del período de prueba de las cuentas nuevas.</summary>
public sealed class OpcionesPrueba
{
    /// <summary>Código del plan activo de prueba en el catálogo.</summary>
    public string CodigoPlan { get; set; }

    /// <summary>Duración de la prueba en días.</summary>
    public int DuracionDias { get; set; }
}