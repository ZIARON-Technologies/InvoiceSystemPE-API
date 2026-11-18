namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Almacén externo de secretos. Ningún secreto se persiste en SQL.
/// </summary>
public interface IAlmacenSecretos
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="nombre">Valor de entrada 'nombre'.</param>
    /// <param name="valor">Valor de entrada 'valor'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task GuardarAsync(string nombre, string valor, CancellationToken cancellationToken = default);
}