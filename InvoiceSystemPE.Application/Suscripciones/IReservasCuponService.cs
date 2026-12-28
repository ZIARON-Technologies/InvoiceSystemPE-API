
namespace InvoiceSystemPE.Application.Suscripciones;

/// <summary>
/// Recupera el cupo de los cupones cuyas reservas vencieron sin pago: la orden queda sin descuento y el cupón vuelve a
/// estar disponible. Deja un margen tras el vencimiento para no competir con un pago que llega en el último momento.
/// </summary>
public interface IReservasCuponService
{
    /// <summary>Libera las reservas vencidas que correspondan.</summary>
    /// <param name="cancellationToken">Cancela la operación.</param>
    /// <returns>Cantidad de reservas liberadas.</returns>
    Task<int> LiberarVencidasAsync(CancellationToken cancellationToken = default);
}