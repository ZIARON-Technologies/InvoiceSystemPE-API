using Azure.Identity;
using Azure.Security.KeyVault.Secrets;

using InvoiceSystemPE.Domain.Interfaces;

using Microsoft.Extensions.Options;

namespace InvoiceSystemPE.Infrastructure.Secrets;

public sealed class OpcionesKeyVault
{
    public const string Seccion = "KeyVault";
    public string Uri { get; set; }
}

/// <summary>Escribe secretos en Azure Key Vault con identidad administrada o credenciales de desarrollo de Azure.</summary>
public sealed class AlmacenSecretosKeyVault(IOptions<OpcionesKeyVault> opciones) : IAlmacenSecretos
{
    public async Task GuardarAsync(string nombre, string valor, CancellationToken cancellationToken = default) =>
        await CrearCliente(opciones.Value).SetSecretAsync(nombre, valor, cancellationToken);
    private static SecretClient CrearCliente(OpcionesKeyVault opciones)
    {
        if (string.IsNullOrWhiteSpace(opciones.Uri)) throw new InvalidOperationException("Configura KeyVault:Uri para registrar credenciales de producción.");
        return new SecretClient(new Uri(opciones.Uri), new DefaultAzureCredential());
    }
}