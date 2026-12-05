namespace InvoiceSystemPE.Infrastructure.Observabilidad;

/// <summary>Sección <c>Observabilidad</c>: límites del registro de eventos técnicos y umbral de solicitudes lentas.</summary>
public sealed class OpcionesObservabilidad
{
    /// <summary>Nombre de la sección en la configuración.</summary>
    public const string Seccion = "Observabilidad";

    /// <summary>Guarda los eventos técnicos en la base. Apagado, solo quedan el log y las métricas.</summary>
    public bool RegistrarEventos { get; init; } = true;

    /// <summary>Eventos que caben en memoria esperando a guardarse; si se llena, los nuevos se descartan.</summary>
    public int CapacidadCola { get; init; } = 2000;

    /// <summary>Eventos que se guardan juntos en cada escritura.</summary>
    public int TamanoLote { get; init; } = 100;

    /// <summary>Una solicitud que tarda más que esto (en milisegundos) se registra como lenta.</summary>
    public int UmbralSolicitudLentaMs { get; init; } = 3000;

    /// <summary>
    /// Comprueba que los valores estén en rangos razonables.
    /// </summary>
    /// <exception cref="InvalidOperationException">Si algún valor no es válido.</exception>
    public void Validar()
    {
        if (CapacidadCola is < 10 or > 100_000 || TamanoLote is < 1 or > 1000 || UmbralSolicitudLentaMs is < 100 or > 600_000)
        {
            throw new InvalidOperationException("La sección Observabilidad tiene valores fuera de rango (CapacidadCola 10–100000, TamanoLote 1–1000, UmbralSolicitudLentaMs 100–600000).");
        }
    }
}