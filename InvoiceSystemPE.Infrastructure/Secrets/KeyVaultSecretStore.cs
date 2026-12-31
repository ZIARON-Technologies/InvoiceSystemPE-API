using Azure.Identity;
using Azure.Security.KeyVault.Secrets;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Interfaces;
using Microsoft.Extensions.Options;

namespace InvoiceSystemPE.Infrastructure.Secrets;

/// <summary>
/// Escribe secretos en Azure Key Vault con identidad administrada o credenciales de desarrollo de Azure.
/// </summary>
public sealed class KeyVaultSecretStore(IOptions<KeyVaultOptions> options) : ISecretStore
{
    /// <summary>Lee un secreto por nombre o devuelve nulo si no existe.</summary>
    public async Task<string> GetAsync(string name, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await CreateCustomer(options.Value).GetSecretAsync(name, cancellationToken: cancellationToken);
            return response.Value.Value;
        }
        catch (Azure.RequestFailedException ex) when (ex.Status == 404)
        {
            return null;
        }
    }


    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="name">Valor de entrada 'name'.</param>
    /// <param name="value">Valor de entrada 'value'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task SaveAsync(string name, string value, CancellationToken cancellationToken = default)
    {
        await CreateCustomer(options.Value).SetSecretAsync(name, value, cancellationToken);
    }

    /// <summary>Elimina un secreto que ya no se usa (no falla si no existe).</summary>
    /// <param name="name">Nombre del secreto.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>La tarea de la operación.</returns>
    public async Task DeleteAsync(string name, CancellationToken cancellationToken = default)
    {
        try
        {
            // Borrado lógico de Key Vault: se puede recuperar mientras dure la retención del almacén.
            await CreateCustomer(options.Value).StartDeleteSecretAsync(name, cancellationToken);
        }
        catch (Azure.RequestFailedException ex) when (ex.Status == 404)
        {
            // Ya no existía.
        }
    }

    /// <summary>
    /// Crea el recurso solicitado.
    /// </summary>
    /// <param name="options">Valor de entrada 'options'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static SecretClient CreateCustomer(KeyVaultOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.Uri))
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message104);
        }

        return new SecretClient(new Uri(options.Uri), new DefaultAzureCredential());
    }
}