namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Almacén de secretos (clave SOL, certificado y su contraseña). Por defecto, la tabla <c>Secreto</c> con los valores
/// cifrados con Data Protection (nunca legibles en la base); con <c>Secrets:Store = KeyVault</c>, Azure Key Vault.
/// </summary>
public interface ISecretStore
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="name">Valor de entrada 'name'.</param>
    /// <param name="value">Valor de entrada 'value'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    Task SaveAsync(string name, string value, CancellationToken cancellationToken = default);

    /// <summary>Lee un secreto por nombre o devuelve nulo si no existe.</summary>
    Task<string> GetAsync(string name, CancellationToken cancellationToken = default);

    /// <summary>Elimina un secreto que ya no se usa (no falla si no existe).</summary>
    /// <param name="name">Nombre del secreto.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>La tarea de la operación.</returns>
    Task DeleteAsync(string name, CancellationToken cancellationToken = default);
}