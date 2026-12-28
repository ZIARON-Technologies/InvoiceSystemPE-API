namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Initializers;

/// <summary>
/// Contrato de la actualización de perfiles de las cuentas creadas antes de separar los permisos. Una cuenta ya
/// actualizada no se vuelve a tocar, así que se puede ejecutar en cada inicio.
/// </summary>
public interface IPerfilesInitializer
{
    /// <summary>Actualiza las cuentas pendientes.</summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>Cantidad de cuentas actualizadas.</returns>
    Task<int> ActualizarAsync(CancellationToken cancellationToken = default);
}