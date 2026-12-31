namespace InvoiceSystemPE.Domain.Interfaces;

/// <summary>
/// Almacén de secretos (clave SOL, certificado y su contraseña). Por defecto, la tabla <c>Secreto</c> con los valores
/// cifrados con Data Protection (nunca legibles en la base); con <c>Secretos:Almacen = KeyVault</c>, Azure Key Vault.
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

    /// <summary>Lee un secreto por nombre o devuelve nulo si no existe.</summary>
    Task<string> ObtenerAsync(string nombre, CancellationToken cancellationToken = default);

    /// <summary>Elimina un secreto que ya no se usa (no falla si no existe).</summary>
    /// <param name="nombre">Nombre del secreto.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>La tarea de la operación.</returns>
    Task EliminarAsync(string nombre, CancellationToken cancellationToken = default);
}