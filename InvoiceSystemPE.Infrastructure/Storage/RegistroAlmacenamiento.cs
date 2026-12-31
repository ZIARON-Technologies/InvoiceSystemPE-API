using Azure.Identity;
using Azure.Storage.Blobs;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace InvoiceSystemPE.Infrastructure.Storage;

/// <summary>Elige el almacenamiento de archivos según <see cref="OpcionesAlmacenamiento"/>.</summary>
public static class RegistroAlmacenamiento
{
    /// <summary>
    /// Crea el almacenamiento: Blob Storage con identidad administrada, o la carpeta local. Fuera de Development, la
    /// carpeta local exige una ruta explícita (persistente); si no, la aplicación no arranca en vez de perder archivos.
    /// </summary>
    /// <param name="servicios">Proveedor de servicios.</param>
    /// <returns>El almacenamiento configurado.</returns>
    public static IAlmacenamientoArchivos Crear(IServiceProvider servicios)
    {
        var opciones = servicios.GetRequiredService<IOptions<OpcionesAlmacenamiento>>();
        var valor = opciones.Value;
        if (valor.Proveedor == ProveedorAlmacenamiento.Blob)
        {
            if (!Uri.TryCreate(valor.UrlCuenta, UriKind.Absolute, out var cuenta) || cuenta.Scheme != Uri.UriSchemeHttps || string.IsNullOrWhiteSpace(valor.Contenedor))
            {
                throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message132);
            }

            var contenedor = new Uri(cuenta, valor.Contenedor.Trim('/'));
            return new AlmacenamientoBlob(new BlobContainerClient(contenedor, new DefaultAzureCredential()));
        }

        if (string.IsNullOrWhiteSpace(valor.RutaLocal) && !servicios.GetRequiredService<IHostEnvironment>().IsDevelopment())
        {
            throw new InvalidOperationException(AppResponseMessages.TechnicalErrors.Message133);
        }

        return new AlmacenamientoLocal(opciones);
    }
}