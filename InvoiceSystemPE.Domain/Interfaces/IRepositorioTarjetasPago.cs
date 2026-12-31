using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Reserva y actualiza referencias de tarjetas sin almacenar datos sensibles en claro.</summary>
public interface IRepositorioTarjetasPago
{
    /// <summary>Reserva una clave por cuenta antes de llamar a la pasarela.</summary>
    Task<(TarjetaPago Tarjeta, bool Creada)> ReservarAsync(TarjetaPago tarjeta, CancellationToken cancellationToken = default);

    /// <summary>Conserva cifrada la referencia de cliente antes de crear la tarjeta.</summary>
    Task<bool> GuardarClienteAsync(long id, string clienteProtegido, CancellationToken cancellationToken = default);

    /// <summary>Activa la referencia confirmada si la reserva sigue pendiente.</summary>
    Task<bool> ActivarAsync(long id, string tarjetaProtegida, string marca, string ultimosCuatro, CancellationToken cancellationToken = default);

    /// <summary>Marca el resultado incierto para impedir nuevos intentos automáticos.</summary>
    Task MarcarDesconocidaAsync(long id, CancellationToken cancellationToken = default);

    /// <summary>Lista únicamente las tarjetas de la cuenta indicada.</summary>
    Task<IReadOnlyList<TarjetaPago>> ListarAsync(int cuentaId, CancellationToken cancellationToken = default);

    /// <summary>Obtiene únicamente la evidencia de aceptación de una tarjeta de la cuenta.</summary>
    Task<TarjetaPago> ObtenerCondicionesAsync(int cuentaId, Guid tarjetaId, CancellationToken cancellationToken = default);

    /// <summary>Deshabilita localmente una tarjeta activa sin afirmar que el proveedor la eliminó.</summary>
    Task<bool> DeshabilitarAsync(int cuentaId, Guid tarjetaId, DateTime fecha, CancellationToken cancellationToken = default);

    /// <summary>Reserva un único intento externo para una tarjeta localmente deshabilitada.</summary>
    Task<bool> ReservarEliminacionAsync(int cuentaId, Guid tarjetaId, DateTime fecha, CancellationToken cancellationToken = default);

    /// <summary>Registra la confirmación recibida y elimina la referencia de tarjeta almacenada.</summary>
    Task<bool> ConfirmarEliminacionAsync(int cuentaId, Guid tarjetaId, DateTime fecha, CancellationToken cancellationToken = default);

    /// <summary>Obtiene un registro con resultado incierto para revisión interna.</summary>
    Task<TarjetaPago> ObtenerPendienteAsync(Guid tarjetaId, CancellationToken cancellationToken = default);

    /// <summary>Obtiene una eliminación incierta con las referencias necesarias para consultar al proveedor.</summary>
    Task<TarjetaPago> ObtenerEliminacionPendienteAsync(Guid tarjetaId, CancellationToken cancellationToken = default);

    /// <summary>Vincula una referencia verificada y registra la revisión de forma atómica.</summary>
#pragma warning disable S107
    Task<bool> ConciliarRegistroAsync(Guid tarjetaId, string clienteProtegido, string tarjetaProtegida, string marca, string ultimosCuatro, int operadorId, string motivo, DateTime fecha, CancellationToken cancellationToken = default);
#pragma warning restore S107
}