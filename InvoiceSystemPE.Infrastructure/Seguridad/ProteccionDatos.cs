using Azure.Identity;

using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace InvoiceSystemPE.Infrastructure.Seguridad;

/// <summary>
/// Sección <c>ProteccionDatos</c>: dónde se guardan las llaves de Data Protection (protegen los datos sensibles cifrados
/// por la aplicación). La API y el Worker deben compartir las mismas llaves y el mismo nombre de aplicación; si las llaves
/// se pierden (reinicio de un contenedor, varias instancias), lo cifrado deja de poder leerse.
/// </summary>
public sealed class OpcionesProteccionDatos
{
    /// <summary>Nombre de la sección en la configuración.</summary>
    public const string Seccion = "ProteccionDatos";

    /// <summary>Nombre de aplicación común a la API y al Worker (aísla sus llaves de otras aplicaciones).</summary>
    public string NombreAplicacion { get; init; } = "InvoiceSystemPE";

    /// <summary>Carpeta local de las llaves (fuera del repositorio). Para un servidor propio o Development.</summary>
    public string CarpetaLlaves { get; init; } = "";

    /// <summary>URL del blob donde se guardan las llaves (Azure Storage, con identidad administrada).</summary>
    public string UrlBlobLlaves { get; init; } = "";

    /// <summary>URL de la llave de Key Vault que cifra las llaves guardadas en el blob.</summary>
    public string UrlLlaveKeyVault { get; init; } = "";
}

/// <summary>
/// Registro de Data Protection según <see cref="OpcionesProteccionDatos"/>.
/// </summary>
public static class ProteccionDatos
{
    /// <summary>
    /// Configura Data Protection: blob + Key Vault (Azure), carpeta local, o las llaves por defecto solo en Development.
    /// Fuera de Development, sin un lugar persistente para las llaves, la aplicación no arranca.
    /// </summary>
    /// <param name="services">Contenedor de servicios.</param>
    /// <param name="configuracion">Configuración de la aplicación.</param>
    /// <param name="entorno">Entorno de ejecución.</param>
    /// <returns>El mismo contenedor, para encadenar.</returns>
    public static IServiceCollection AddProteccionDatos(this IServiceCollection services, IConfiguration configuracion, IHostEnvironment entorno)
    {
        var opciones = configuracion.GetSection(OpcionesProteccionDatos.Seccion).Get<OpcionesProteccionDatos>() ?? new OpcionesProteccionDatos();
        var builder = services.AddDataProtection().SetApplicationName(opciones.NombreAplicacion);
        if (!string.IsNullOrWhiteSpace(opciones.UrlBlobLlaves))
        {
            if (string.IsNullOrWhiteSpace(opciones.UrlLlaveKeyVault))
            {
                throw new InvalidOperationException("ProteccionDatos:UrlLlaveKeyVault es obligatoria cuando las llaves se guardan en un blob.");
            }

            var credencial = new DefaultAzureCredential();
            builder.PersistKeysToAzureBlobStorage(new Uri(opciones.UrlBlobLlaves), credencial)
                .ProtectKeysWithAzureKeyVault(new Uri(opciones.UrlLlaveKeyVault), credencial);
        }
        else if (!string.IsNullOrWhiteSpace(opciones.CarpetaLlaves))
        {
            builder.PersistKeysToFileSystem(new DirectoryInfo(opciones.CarpetaLlaves));
        }
        else if (!entorno.IsDevelopment())
        {
            throw new InvalidOperationException("Configura ProteccionDatos:UrlBlobLlaves y UrlLlaveKeyVault (Azure) o ProteccionDatos:CarpetaLlaves: sin un lugar persistente, las llaves se pierden al reiniciar.");
        }

        return services;
    }
}