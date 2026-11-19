using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Cuentas de la demo sin registro (<see cref="Cuenta.EsDemo"/>).</summary>
public interface IRepositorioDemo
{
    /// <summary>Guarda la demo completa (usuario, cuenta, empresa, series y datos de ejemplo) en una sola operación.</summary>
    /// <param name="usuario">Usuario visitante.</param>
    /// <param name="cuenta">Cuenta demo con su empresa y series.</param>
    /// <param name="productos">Productos de ejemplo.</param>
    /// <param name="clientes">Clientes de ejemplo.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Una tarea que termina al guardar.</returns>
    Task CrearAsync(Usuario usuario, Cuenta cuenta, IEnumerable<Producto> productos, IEnumerable<Cliente> clientes, CancellationToken cancellationToken = default);

    /// <summary>Indica si el usuario pertenece a una cuenta demo.</summary>
    /// <param name="usuarioIdPublico">Usuario.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns><see langword="true"/> si es un visitante de la demo.</returns>
    Task<bool> EsUsuarioDemoAsync(Guid usuarioIdPublico, CancellationToken cancellationToken = default);

    /// <summary>Vencimiento de la demo del usuario, o null si no es un visitante de la demo.</summary>
    /// <param name="usuarioId">Usuario.</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>El vencimiento (UTC) o null.</returns>
    Task<DateTime?> VencimientoAsync(int usuarioId, CancellationToken cancellationToken = default);

    /// <summary>Desactiva las demos vencidas: su usuario queda inactivo, sus sesiones se cierran y la cuenta, inactiva.</summary>
    /// <param name="ahora">Momento actual (UTC).</param>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Cuántas demos se desactivaron.</returns>
    Task<int> DesactivarVencidasAsync(DateTime ahora, CancellationToken cancellationToken = default);
}