using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace InvoiceSystemPE.IntegrationTests.Infrastructure;

/// <summary>
/// Almacenamiento en Azure Blob Storage (con un contenedor simulado en memoria, sin conectarse a Azure) y elección del
/// proveedor según la configuración.
/// </summary>
[TestFixture]
public class BlobFileStorageTests
{
    /// <summary>Contenedor simulado: guarda los blobs en un diccionario.</summary>
    private sealed class FakeContainer : BlobContainerClient
    {
        /// <summary>Blobs guardados, por nombre.</summary>
        public Dictionary<string, byte[]> Blobs { get; } = [];

        /// <summary>Devuelve un blob simulado que lee y escribe en el diccionario.</summary>
        /// <param name="blobName">Nombre del blob.</param>
        /// <returns>El blob simulado.</returns>
        public override BlobClient GetBlobClient(string blobName)
        {
            return new FakeBlob(this, blobName);
        }
    }

    /// <summary>Blob simulado: 404 si no existe, como Azure.</summary>
    private sealed class FakeBlob(FakeContainer container, string name) : BlobClient
    {
        /// <summary>Guarda el contenido en el diccionario del contenedor.</summary>
        /// <param name="content">Contenido.</param>
        /// <param name="overwrite">Si reemplaza el blob existente.</param>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>Una respuesta vacía.</returns>
        public override Task<Response<BlobContentInfo>> UploadAsync(BinaryData content, bool overwrite = false, CancellationToken cancellationToken = default)
        {
            Assert.That(overwrite, Is.True, "Siempre reemplaza el archivo completo.");
            container.Blobs[name] = content.ToArray();
            return Task.FromResult<Response<BlobContentInfo>>(null);
        }

        /// <summary>Lee el contenido del diccionario o responde 404.</summary>
        /// <param name="cancellationToken">Token para cancelar la operación asíncrona.</param>
        /// <returns>El contenido descargado.</returns>
        public override Task<Response<BlobDownloadResult>> DownloadContentAsync(CancellationToken cancellationToken)
        {
            if (!container.Blobs.TryGetValue(name, out var content))
            {
                throw new RequestFailedException(404, "No existe.");
            }

            var result = BlobsModelFactory.BlobDownloadResult(content: BinaryData.FromBytes(content));
            return Task.FromResult(Response.FromValue(result, null));
        }
    }

    /// <summary>Guarda y lee con la misma ruta relativa que en disco; un archivo inexistente devuelve null.</summary>
    /// <returns>La tarea de la prueba.</returns>
    [Test]
    public async Task Saves_and_reads_with_paths_relative()
    {
        var container = new FakeContainer();
        var storage = new BlobFileStorage(container);

        await storage.SaveAsync("20123456789/2027/01/a.xml", [1, 2, 3]);
        await storage.SaveAsync("20123456789\\2027\\01\\b.xml", [4]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(await storage.ReadAsync("20123456789/2027/01/a.xml"), Is.EqualTo(new byte[] { 1, 2, 3 }));
            Assert.That(container.Blobs.Keys, Does.Contain("20123456789/2027/01/b.xml"), "Las barras invertidas se guardan como /.");
            Assert.That(await storage.ReadAsync("20123456789/2027/01/does-not-exist.xml"), Is.Null);
        }
    }

    /// <summary>Las mismas reglas que en disco: sin rutas absolutas ni segmentos que suban de carpeta.</summary>
    /// <param name="path">Ruta no permitida.</param>
    [TestCase("../fuera.xml")]
    [TestCase("/raiz.xml")]
    [TestCase("a/./b.xml")]
    [TestCase("a//b.xml")]
    // <returns>La tarea de la prueba.</returns>
    public async Task Rejects_paths_not_allowed(string path)
    {
        var storage = new BlobFileStorage(new FakeContainer());

        await Assert.ThatAsync(() => storage.SaveAsync(path, [1]), Throws.ArgumentException);
    }

    /// <summary>Elige el proveedor según la configuración y no arranca con una configuración que perdería archivos.</summary>
    [Test]
    public void Chooses_the_provider_by_the_settings()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(Create(new FileStorageOptions { Provider = FileStorageProvider.Blob, AccountUrl = "https://stprueba.blob.core.windows.net" }, Environments.Production), Is.TypeOf<BlobFileStorage>());
            Assert.That(Create(new FileStorageOptions(), Environments.Development), Is.TypeOf<LocalFileStorage>());
            Assert.That(Create(new FileStorageOptions { LocalPath = Path.GetTempPath() }, Environments.Production), Is.TypeOf<LocalFileStorage>());
            Assert.That(() => Create(new FileStorageOptions(), Environments.Production), Throws.InvalidOperationException, "Fuera de Development, sin ruta persistente.");
            Assert.That(() => Create(new FileStorageOptions { Provider = FileStorageProvider.Blob, AccountUrl = "http://stprueba.blob.core.windows.net" }, Environments.Production), Throws.InvalidOperationException, "Solo https.");
        }
    }

    /// <summary>Crea el almacenamiento con las opciones y el entorno indicados.</summary>
    /// <param name="options">Opciones de almacenamiento.</param>
    /// <param name="environment">Nombre del entorno.</param>
    /// <returns>El almacenamiento elegido.</returns>
    private static IFileStorage Create(FileStorageOptions options, string environment)
    {
        var services = new ServiceCollection()
            .AddSingleton(Options.Create(options))
            .AddSingleton<IHostEnvironment>(new TestEnvironment { EnvironmentName = environment })
            .BuildServiceProvider();

        return StorageRegistration.Create(services);
    }

    /// <summary>Entorno de ejecución simulado.</summary>
    private sealed class TestEnvironment : IHostEnvironment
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