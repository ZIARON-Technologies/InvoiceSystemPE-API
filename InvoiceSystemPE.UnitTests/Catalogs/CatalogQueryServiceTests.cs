using InvoiceSystemPE.Application.Catalogs;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.UnitTests.Catalogs;

/// <summary>Verifica las reglas y mensajes de las consultas de catálogos.</summary>
[TestFixture]
public sealed class CatalogQueryServiceTests
{
    /// <summary>Una búsqueda corta devuelve el error catalogado sin consultar productos.</summary>
    [Test]
    public async Task Search_products_short_returns_error_cataloged()
    {
        var products = new Products();
        var service = new CatalogQueryService(products, new Ubigeos(), null);

        var result = await service.SearchProductsAsync("ab", 20, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Status, Is.False);
            Assert.That(result.HttpStatusCode, Is.EqualTo(400));
            Assert.That(result.Message, Is.EqualTo(AppResponseMessages.Error.SearchTextTooShort));
            Assert.That(result.MessageCode, Is.EqualTo(AppResponseCodes.Messages.Error.SearchTextTooShort));
            Assert.That(products.Queries, Is.Zero);
        }
    }

    /// <summary>Las búsquedas exitosas incluyen datos y mensaje de la operación.</summary>
    [Test]
    public async Task Search_catalogs_returns_data_and_messages()
    {
        var ubigeos = new Ubigeos();
        var service = new CatalogQueryService(new Products(), ubigeos, null);
        var products = await service.SearchProductsAsync("arroz", 20, CancellationToken.None);
        var locations = await service.SearchUbigeosAsync("lima", 100, CancellationToken.None);
        var shortValue = await service.SearchUbigeosAsync("l", 10, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(products.Value.Single().Code, Is.EqualTo("12345678"));
            Assert.That(products.MessageCode, Is.EqualTo(AppResponseCodes.Messages.EndpointOperations.CatalogProductsSearchProducts));
            Assert.That(locations.Value.Single().District, Is.EqualTo("LIMA"));
            Assert.That(locations.MessageCode, Is.EqualTo(AppResponseCodes.Messages.EndpointOperations.CatalogUbigeosSearchUbigeos));
            Assert.That(ubigeos.Max, Is.EqualTo(50));
            Assert.That(shortValue.Value, Is.Empty);
            Assert.That(ubigeos.Queries, Is.EqualTo(1));
        }
    }

    /// <summary>Un catálogo inexistente conserva el estado y código de error.</summary>
    [Test]
    public async Task Catalog_nonexistent_returns_404()
    {
        var service = new CatalogQueryService(new Products(), new Ubigeos(), new Catalogs());
        var result = await service.GetAsync("99", CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Status, Is.False);
            Assert.That(result.HttpStatusCode, Is.EqualTo(404));
            Assert.That(result.Message, Is.EqualTo(AppResponseMessages.PublicApi.SunatCatalogNotFound("99")));
            Assert.That(result.MessageCode, Is.EqualTo(AppResponseCodes.Messages.PublicApi.SunatCatalogNotFound));
        }
    }

    private sealed class Catalogs : ISunatCatalogRepository
    {
        public Task<SunatCatalogData> GetAsync(string number, CancellationToken cancellationToken = default) => Task.FromResult<SunatCatalogData>(null);
        public Task<SunatCatalogDataItem> SearchAsync(string number, string code, CancellationToken cancellationToken = default) => Task.FromResult<SunatCatalogDataItem>(null);
        public Task<bool> IsValidAsync(string number, string code, DateOnly date, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public void Refresh() { }
    }

    private sealed class Products : ISunatProductRepository
    {
        public int Queries { get; private set; }
        public Task<bool> IsValidAsync(string code, CancellationToken cancellationToken = default) => Task.FromResult(true);
        public Task<string> DescriptionAsync(string code, CancellationToken cancellationToken = default) => Task.FromResult("Arroz");
        public Task<IReadOnlyList<KeyValuePair<string, string>>> SearchAsync(string text, int max = 20, CancellationToken cancellationToken = default)
        {
            Queries++;
            return Task.FromResult<IReadOnlyList<KeyValuePair<string, string>>>([new("12345678", "Arroz")]);
        }
    }

    private sealed class Ubigeos : IUbigeoRepository
    {
        public int Queries { get; private set; }
        public int Max { get; private set; }
        public Task<Ubigeo> GetAsync(string code, CancellationToken cancellationToken = default) => Task.FromResult<Ubigeo>(null);
        public Task<IReadOnlyList<Ubigeo>> SearchAsync(string text, int max, CancellationToken cancellationToken = default)
        {
            Queries++;
            Max = max;
            return Task.FromResult<IReadOnlyList<Ubigeo>>([new() { Code = "150101", Department = "LIMA", Province = "LIMA", District = "LIMA" }]);
        }
    }
}