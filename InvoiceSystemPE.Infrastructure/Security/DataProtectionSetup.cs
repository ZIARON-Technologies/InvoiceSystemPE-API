using Azure.Identity;
using InvoiceSystemPE.Common;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace InvoiceSystemPE.Infrastructure.Security;

/// <summary>
/// Registro de Data Protection según <see cref="DataProtectionKeyOptions"/>.
/// </summary>
public static class DataProtectionSetup
{
    /// <summary>
    /// Configura Data Protection: blob + Key Vault (Azure), carpeta local, o las llaves por defecto solo en Development.
    /// Fuera de Development, sin un lugar persistente para las llaves, la aplicación no arranca.
    /// </summary>
    /// <param name="services">Contenedor de servicios.</param>
    /// <param name="settings">Configuración de la aplicación.</param>
    /// <param name="environment">Entorno de ejecución.</param>
    /// <returns>El mismo contenedor, para encadenar.</returns>
    public static IServiceCollection AddDataProtectionKeys(this IServiceCollection services, IConfiguration settings, IHostEnvironment environment)
    {
        var options = settings.GetSection(DataProtectionKeyOptions.Section).Get<DataProtectionKeyOptions>() ?? new DataProtectionKeyOptions();
        var builder = services.AddDataProtection().SetApplicationName(options.ApplicationName);
        if (!string.IsNullOrWhiteSpace(options.KeysBlobUrl))
        {
            if (string.IsNullOrWhiteSpace(options.KeyVaultKeyUrl))
            {
                throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message106);
            }

            var credential = new DefaultAzureCredential();
            builder.PersistKeysToAzureBlobStorage(new Uri(options.KeysBlobUrl), credential)
                .ProtectKeysWithAzureKeyVault(new Uri(options.KeyVaultKeyUrl), credential);
        }
        else if (!string.IsNullOrWhiteSpace(options.KeyFolder))
        {
            builder.PersistKeysToFileSystem(new DirectoryInfo(options.KeyFolder));
        }
        else if (!environment.IsDevelopment())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message107);
        }

        return services;
    }
}