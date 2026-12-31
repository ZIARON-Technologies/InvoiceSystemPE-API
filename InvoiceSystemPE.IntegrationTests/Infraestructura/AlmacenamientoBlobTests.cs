using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace InvoiceSystemPE.IntegrationTests.Infraestructura;

/// <summary>
/// Almacenamiento en Azure Blob Storage (con un contenedor simulado en memoria, sin conectarse a Azure) y elección del
/// proveedor según la configuración.
/// </summary>
[TestFixture]
public class AlmacenamientoBlobTests
{
    /// <summary>Contenedor simulado: guarda los blobs en un diccionario.</summary>
    private sealed class ContenedorFalso : BlobContainerClient
    {
        /// <summary>Blobs guardados, por nombre.</summary>
        public Dictionary<string, byte[]> Blobs { get; } = [];

        /// <summary>Devuelve un blob simulado que lee y escribe en el diccionario.</summary>
        /// <param name="blobName">Nombre del blob.</param>
        /// <returns>El blob simulado.</returns>
        public override BlobClient GetBlobClient(string blobName)
        {
            return new BlobFalso(this, blobName);
        }
    }

    /// <summary>Blob simulado: 404 si no existe, como Azure.</summary>
    private sealed class BlobFalso(ContenedorFalso contenedor, string nombre) : BlobClient
    {
        /// <summary>Guarda el contenido en el diccionario del contenedor.</summary>
        /// <param name="content">Contenido.</param>
        /// <param name="overwrite">Si reemplaza el blob existente.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>Una respuesta vacía.</returns>
        public override Task<Response<BlobContentInfo>> UploadAsync(BinaryData content, bool overwrite = false, CancellationToken cancellationToken = default)
        {
            Assert.That(overwrite, Is.True, "Siempre reemplaza el archivo completo.");
            contenedor.Blobs[nombre] = content.ToArray();
            return Task.FromResult<Response<BlobContentInfo>>(null);
        }

        /// <summary>Lee el contenido del diccionario o responde 404.</summary>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El contenido descargado.</returns>
        public override Task<Response<BlobDownloadResult>> DownloadContentAsync(CancellationToken cancellationToken)
        {
            if (!contenedor.Blobs.TryGetValue(nombre, out var contenido))
            {
                throw new RequestFailedException(404, "No existe.");
            }

            var resultado = BlobsModelFactory.BlobDownloadResult(content: BinaryData.FromBytes(contenido));
            return Task.FromResult(Response.FromValue(resultado, null));
        }
    }

    /// <summary>Guarda y lee con la misma ruta relativa que en disco; un archivo inexistente devuelve null.</summary>
    /// <returns>La tarea de la prueba.</returns>
    [Test]
    public async Task Guarda_y_lee_con_rutas_relativas()
    {
        var contenedor = new ContenedorFalso();
        var almacenamiento = new AlmacenamientoBlob(contenedor);

        await almacenamiento.GuardarAsync("20123456789/2027/01/a.xml", [1, 2, 3]);
        await almacenamiento.GuardarAsync("20123456789\\2027\\01\\b.xml", [4]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(await almacenamiento.LeerAsync("20123456789/2027/01/a.xml"), Is.EqualTo(new byte[] { 1, 2, 3 }));
            Assert.That(contenedor.Blobs.Keys, Does.Contain("20123456789/2027/01/b.xml"), "Las barras invertidas se guardan como /.");
            Assert.That(await almacenamiento.LeerAsync("20123456789/2027/01/no-existe.xml"), Is.Null);
        }
    }

    /// <summary>Las mismas reglas que en disco: sin rutas absolutas ni segmentos que suban de carpeta.</summary>
    /// <param name="ruta">Ruta no permitida.</param>
    [TestCase("../fuera.xml")]
    [TestCase("/raiz.xml")]
    [TestCase("a/./b.xml")]
    [TestCase("a//b.xml")]
    /// <returns>La tarea de la prueba.</returns>
    public async Task Rechaza_rutas_no_permitidas(string ruta)
    {
        var almacenamiento = new AlmacenamientoBlob(new ContenedorFalso());

        await Assert.ThatAsync(() => almacenamiento.GuardarAsync(ruta, [1]), Throws.ArgumentException);
    }

    /// <summary>Elige el proveedor según la configuración y no arranca con una configuración que perdería archivos.</summary>
    [Test]
    public void Elige_el_proveedor_segun_la_configuracion()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(Crear(new OpcionesAlmacenamiento { Proveedor = ProveedorAlmacenamiento.Blob, UrlCuenta = "https://stprueba.blob.core.windows.net" }, Environments.Production), Is.TypeOf<AlmacenamientoBlob>());
            Assert.That(Crear(new OpcionesAlmacenamiento(), Environments.Development), Is.TypeOf<AlmacenamientoLocal>());
            Assert.That(Crear(new OpcionesAlmacenamiento { RutaLocal = Path.GetTempPath() }, Environments.Production), Is.TypeOf<AlmacenamientoLocal>());
            Assert.That(() => Crear(new OpcionesAlmacenamiento(), Environments.Production), Throws.InvalidOperationException, "Fuera de Development, sin ruta persistente.");
            Assert.That(() => Crear(new OpcionesAlmacenamiento { Proveedor = ProveedorAlmacenamiento.Blob, UrlCuenta = "http://stprueba.blob.core.windows.net" }, Environments.Production), Throws.InvalidOperationException, "Solo https.");
        }
    }

    /// <summary>Crea el almacenamiento con las opciones y el entorno indicados.</summary>
    /// <param name="opciones">Opciones de almacenamiento.</param>
    /// <param name="entorno">Nombre del entorno.</param>
    /// <returns>El almacenamiento elegido.</returns>
    private static IAlmacenamientoArchivos Crear(OpcionesAlmacenamiento opciones, string entorno)
    {
        var servicios = new ServiceCollection()
            .AddSingleton(Options.Create(opciones))
            .AddSingleton<IHostEnvironment>(new EntornoPrueba { EnvironmentName = entorno })
            .BuildServiceProvider();

        return RegistroAlmacenamiento.Crear(servicios);
    }

    /// <summary>Entorno de ejecución simulado.</summary>
    private sealed class EntornoPrueba : IHostEnvironment
    {
        /// <summary>Nombre del entorno.</summary>
        public string EnvironmentName { get; set; }

        /// <summary>Nombre de la aplicación.</summary>
        public string ApplicationName { get; set; } = "Pruebas";

        /// <summary>Carpeta raíz del contenido.</summary>
        public string ContentRootPath { get; set; } = Path.GetTempPath();

        /// <summary>Proveedor de archivos del contenido.</summary>
        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; }
    }
}