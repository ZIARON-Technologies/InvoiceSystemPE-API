namespace InvoiceSystemPE.Application.Batches;

/// <summary>
/// Envía RA/RC pendientes y consulta sus tickets. Lo invoca exclusivamente el Worker.
/// </summary>
public interface ISunatBatchProcessor
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task ProcessPendingAsync(CancellationToken cancellationToken = default);
}