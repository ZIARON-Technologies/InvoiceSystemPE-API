using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Reserva un cálculo de renovación una sola vez por período.</summary>
public interface IRepositorioReservasRenovacion
{
    /// <summary>Lista candidatos con paginación por cursor sin incluir intentos ya tomados.</summary>
    Task<IReadOnlyList<CandidatoRenovacion>> ListarCandidatosAsync(long despuesDe, int tamano, string versionCondiciones, DateTime ahoraUtc, TimeSpan anticipacion, CancellationToken cancellationToken = default);

    /// <summary>Reserva el cálculo validando autorización, tarjeta, plan y límite bajo el bloqueo de cuenta.</summary>
    Task<ReservaRenovacion> ReservarAsync(Guid autorizacionId, string versionCondiciones, DateTime ahoraUtc, TimeSpan anticipacion, CancellationToken cancellationToken = default);

    /// <summary>Prepara una única orden e intento tras volver a validar las condiciones vigentes.</summary>
    Task<(IntentoPago Intento, bool Creado)> PrepararIntentoAsync(Guid reservaId, string versionCondiciones, DateTime ahoraUtc, CancellationToken cancellationToken = default);

    /// <summary>Toma el intento una sola vez para envío tras comprobar nuevamente la autorización.</summary>
    Task<EnvioRenovacionReservado> TomarParaEnvioAsync(Guid reservaId, string versionCondiciones, DateTime ahoraUtc, CancellationToken cancellationToken = default);

    /// <summary>Aplica una renovación cubierta al cien por ciento sin crear un intento ni un pago.</summary>
    Task<PeriodoContratado> AplicarGratuitaAsync(Guid reservaId, string versionCondiciones, DateTime ahoraUtc, CancellationToken cancellationToken = default);
}