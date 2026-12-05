namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Adaptador de cargos de prueba para tarjetas guardadas.</summary>
public interface IPasarelaCargosRecurrentes
{
    /// <summary>Indica si el adaptador de prueba está expresamente habilitado.</summary>
    bool Disponible();

    /// <summary>Crea un cargo de prueba; el llamador debe reservarlo y conciliar respuestas ambiguas.</summary>
    Task<CargoPasarela> CrearAsync(SolicitudCargoRecurrentePasarela solicitud, CancellationToken cancellationToken = default);
}