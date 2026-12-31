using Azure.Identity;
using Azure.Storage.Blobs;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace InvoiceSystemPE.Infrastructure.Storage;

/// <summary>Elige el almacenamiento de archivos según <see cref="FileStorageOptions"/>.</summary>
public static class StorageRegistration
{
    /// <summary>
    /// Crea el almacenamiento: Blob Storage con identidad administrada, o la carpeta local. Fuera de Development, la
    /// carpeta local exige una ruta explícita (persistente); si no, la aplicación no arranca en vez de perder archivos.
    /// </summary>
    /// <param name="services">Proveedor de servicios.</param>
    /// <returns>El almacenamiento configurado.</returns>
    public static IFileStorage Create(IServiceProvider services)
    {
        var options = services.GetRequiredService<IOptions<FileStorageOptions>>();
        var value = options.Value;
        if (value.Provider == FileStorageProvider.Blob)
        {
            if (!Uri.TryCreate(value.AccountUrl, UriKind.Absolute, out var account) || account.Scheme != Uri.UriSchemeHttps || string.IsNullOrWhiteSpace(value.Container))
            {
                throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message132);
            }

            var container = new Uri(account, value.Container.Trim('/'));
            return new BlobFileStorage(new BlobContainerClient(container, new DefaultAzureCredential()));
        }

        if (string.IsNullOrWhiteSpace(value.LocalPath) && !services.GetRequiredService<IHostEnvironment>().IsDevelopment())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message133);
        }

        return new LocalFileStorage(options);
    }
}