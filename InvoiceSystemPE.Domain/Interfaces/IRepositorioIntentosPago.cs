using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Reserva y actualiza intentos de pago sin duplicar una orden externa.</summary>
public interface IRepositorioIntentosPago
{
    /// <summary>Consulta una orden únicamente dentro de la cuenta indicada.</summary>
    Task<OrdenContratacion> ObtenerOrdenAsync(int cuentaId, Guid idPublico, CancellationToken cancellationToken = default);

    /// <summary>Consulta el intento existente de una orden.</summary>
    Task<IntentoPago> ObtenerAsync(long ordenId, CancellationToken cancellationToken = default);

    /// <summary>Busca un intento por referencia confirmada por el proveedor, con su orden.</summary>
    Task<IntentoPago> ObtenerPorReferenciaAsync(string referencia, CancellationToken cancellationToken = default);

    /// <summary>Busca el intento de una orden por su identificador público, con su orden asociada.</summary>
    Task<IntentoPago> ObtenerPorOrdenPublicaAsync(Guid ordenId, CancellationToken cancellationToken = default);

    /// <summary>Busca el intento Izipay de una transacción, con su orden y su sesión.</summary>
    Task<IntentoPago> ObtenerPorTransaccionIzipayAsync(string transaccion, CancellationToken cancellationToken = default);

    /// <summary>Reserva el intento serializando los intentos pendientes de la cuenta.</summary>
    Task<ResultadoReservaPago> ReservarAsync(int cuentaId, IntentoPago intento, CancellationToken cancellationToken = default);

    /// <summary>Finaliza una sesión Izipay reservada sin guardar el token ni sobrescribir un resultado anterior.</summary>
    Task<bool> FinalizarSesionIzipayAsync(long intentoId, string transaccion, bool sesionRecibida, CancellationToken cancellationToken = default);

    /// <summary>Vincula una referencia verificada mientras la preparación no tenga un resultado confirmado.</summary>
    Task<bool> VincularReferenciaConciliadaAsync(long intentoId, string referencia, CancellationToken cancellationToken = default);

    /// <summary>Finaliza la preparación sin sobrescribir una referencia ya recuperada por otra solicitud.</summary>
    Task<IntentoPago> FinalizarPreparacionAsync(long intentoId, string referencia, CancellationToken cancellationToken = default);

    /// <summary>
    /// Pasa un intento en <c>Preparando</c> (sin referencia) a <c>RequiereAutenticacion</c> y guarda la huella del token y
    /// del dispositivo. Devuelve falso si el intento ya cambió.
    /// </summary>
    Task<bool> MarcarRequiereAutenticacionAsync(long intentoId, string huella, CancellationToken cancellationToken = default);

    /// <summary>
    /// Toma la única continuación 3DS permitida: pasa el intento de <c>RequiereAutenticacion</c> a <c>Preparando</c> solo
    /// si la huella coincide y la cuenta, la empresa, el titular y el vencimiento siguen vigentes bajo bloqueo.
    /// </summary>
    Task<bool> TomarContinuacionAutenticacionAsync(int cuentaId, int empresaId, Guid usuarioIdPublico, long intentoId, string huella, CancellationToken cancellationToken = default);

    /// <summary>
    /// Cierra sin cobro el intento de una orden, bajo bloqueo de la cuenta y en la misma transacción que su auditoría,
    /// solo si no tiene pago verificado y venció su última posibilidad de cobro (orden o sesión) más la gracia indicada.
    /// </summary>
    Task<ResultadoCierreIntento> CerrarSinPagoAsync(Guid ordenId, Guid operadorId, string motivo, TimeSpan gracia, DateTime ahoraUtc, CancellationToken cancellationToken = default);
}