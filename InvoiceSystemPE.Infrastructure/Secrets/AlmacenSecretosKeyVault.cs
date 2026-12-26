using InvoiceSystemPE.Common;
using Azure.Identity;
using Azure.Security.KeyVault.Secrets;

using InvoiceSystemPE.Domain.Interfaces;

using Microsoft.Extensions.Options;

namespace InvoiceSystemPE.Infrastructure.Secrets;

public sealed class OpcionesKeyVault
{

    /// <summary>
    /// Define el valor constante Seccion.
    /// </summary>
    public const string Seccion = "KeyVault";

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    public string Uri { get; set; }
}

/// <summary>
/// Escribe secretos en Azure Key Vault con identidad administrada o credenciales de desarrollo de Azure.
/// </summary>
public sealed class AlmacenSecretosKeyVault(IOptions<OpcionesKeyVault> opciones) : IAlmacenSecretos
{
    /// <inheritdoc />
    public async Task<string> ObtenerAsync(string nombre, CancellationToken cancellationToken = default)
    {
        try
        {
            var respuesta = await CrearCliente(opciones.Value).GetSecretAsync(nombre, cancellationToken: cancellationToken);
            return respuesta.Value.Value;
        }
        catch (Azure.RequestFailedException ex) when (ex.Status == 404)
        {
            return null;
        }
    }


    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="nombre">Valor de entrada 'nombre'.</param>
    /// <param name="valor">Valor de entrada 'valor'.</param>
    /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
    /// <returns>El resultado de la operación.</returns>
    public async Task GuardarAsync(string nombre, string valor, CancellationToken cancellationToken = default)
    {
        await CrearCliente(opciones.Value).SetSecretAsync(nombre, valor, cancellationToken);
    }

    /// <inheritdoc />
    public async Task EliminarAsync(string nombre, CancellationToken cancellationToken = default)
    {
        try
        {
            // Borrado lógico de Key Vault: se puede recuperar mientras dure la retención del almacén.
            await CrearCliente(opciones.Value).StartDeleteSecretAsync(nombre, cancellationToken);
        }
        catch (Azure.RequestFailedException ex) when (ex.Status == 404)
        {
            // Ya no existía.
        }
    }

    /// <summary>
    /// Crea el recurso solicitado.
    /// </summary>
    /// <param name="opciones">Valor de entrada 'opciones'.</param>
    /// <returns>El resultado de la operación.</returns>
    private static SecretClient CrearCliente(OpcionesKeyVault opciones)
    {
        if (string.IsNullOrWhiteSpace(opciones.Uri))
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message104);
        }

        return new SecretClient(new Uri(opciones.Uri), new DefaultAzureCredential());
    }
}