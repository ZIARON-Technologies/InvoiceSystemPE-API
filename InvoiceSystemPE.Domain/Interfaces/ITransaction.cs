namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Transacción de base de datos. Si se libera sin confirmar, se deshace.
/// </summary>
public interface ITransaction : IAsyncDisposable
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task ConfirmAsync(CancellationToken cancellationToken = default);
}