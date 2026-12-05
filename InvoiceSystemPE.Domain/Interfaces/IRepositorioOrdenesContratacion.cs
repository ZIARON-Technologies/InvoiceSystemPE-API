using InvoiceSystemPE.Domain.Entities;

namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>Persistencia de solicitudes de contratación limitadas a la cuenta pagadora.</summary>
public interface IRepositorioOrdenesContratacion
{
    /// <summary>Obtiene una orden propia para actualizarla dentro del bloqueo de cuenta.</summary>
    Task<OrdenContratacion> ObtenerParaActualizarAsync(int cuentaId, Guid ordenId, CancellationToken cancellationToken = default);

    /// <summary>Guarda la aceptación de la orden.</summary>
    Task GuardarCambiosAsync(CancellationToken cancellationToken = default);

    /// <summary>Busca una solicitud por la clave única de la cuenta.</summary>
    Task<OrdenContratacion> BuscarPorClaveAsync(int cuentaId, Guid clave, CancellationToken cancellationToken = default);

    /// <summary>Guarda una nueva orden o recupera la orden que ganó una creación concurrente.</summary>
    Task<OrdenContratacion> CrearAsync(OrdenContratacion orden, CancellationToken cancellationToken = default);

    /// <summary>Consulta una página de órdenes y sus pagos exclusivamente para la cuenta indicada.</summary>
    Task<(IReadOnlyList<OrdenConPago> Items, int Total)> ListarAsync(int cuentaId, int numeroPagina, int tamano, CancellationToken cancellationToken = default);
}