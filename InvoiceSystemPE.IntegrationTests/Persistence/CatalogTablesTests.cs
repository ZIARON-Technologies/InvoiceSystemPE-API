using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;
using InvoiceSystemPE.IntegrationTests.Seed;
using InvoiceSystemPE.UnitTests.Seed;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace InvoiceSystemPE.IntegrationTests.Persistence;

/// <summary>
/// Lectura de los catálogos SUNAT desde sus tablas maestras, con una base de datos en memoria cargada con las filas de
/// los scripts de semilla. La búsqueda de productos por texto usa funciones de SQL Server y se prueba contra SQL Server.
/// </summary>
[TestFixture]
public class CatalogTablesTests
{

    /// <summary>
    /// Contexto de la base en memoria.
    /// </summary>
    private AppDbContext _context;

    /// <summary>
    /// Almacena el estado asociado a _cache.
    /// </summary>
    private MemoryCache _cache;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [SetUp]
    public async Task Prepare()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _context = new AppDbContext(options, new CurrentCompany());
        _cache = new MemoryCache(new MemoryCacheOptions());

        await SeedLoader.LoadCatalogsAsync(_context);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [TearDown]
    public void Clear()
    {
        _context.Dispose();
        _cache.Dispose();
    }

    /// <summary>
    /// Las cinco tablas maestras quedan con todas las filas de los scripts de semilla.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task The_initial_load_fills_the_five_tables()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(await _context.Catalogs.CountAsync(), Is.EqualTo(SeedData.Catalogs.Count));
            Assert.That(await _context.ItemCatalogs.CountAsync(), Is.EqualTo(SeedData.Catalogs.Sum(c => c.Items.Count)));
            Assert.That(await _context.SunatProducts.CountAsync(), Is.EqualTo(SeedData.Products.Count));
            Assert.That(await _context.Ubigeos.CountAsync(), Is.EqualTo(SeedData.Ubigeos.Count));
            Assert.That((await _context.Ubigeos.FindAsync("150122"))?.District, Is.EqualTo("MIRAFLORES"));
            Assert.That(await _context.SunatResponseCodes.CountAsync(), Is.EqualTo(SeedData.ResponseCodes.Count));
        }
    }

    /// <summary>
    /// La descripción de un código de retorno sale de la tabla, así una corrección en la base se usa sin desplegar.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Response_code_description_comes_from_the_table()
    {
        var row = await _context.SunatResponseCodes.FirstAsync(c => c.Code == "2800");
        row.Description = "Descripción corregida en la tabla";
        await _context.SaveChangesAsync();

        using var cache = new MemoryCache(new MemoryCacheOptions());
        var repository = new SunatResponseCodeRepository(_context, cache);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(await repository.GetDescriptionAsync("2800"), Is.EqualTo("Descripción corregida en la tabla"));
            Assert.That(await repository.GetDescriptionAsync("0100"), Does.StartWith("El sistema no puede responder"));
            Assert.That(await repository.GetDescriptionAsync("9999"), Is.Null);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Reads_the_catalogs_of_the_table_with_its_columns_additional()
    {
        var catalogs = new SunatCatalogRepository(_context, _cache);

        var igv = await catalogs.SearchAsync("05", Tax.Igv);
        var invoice = await catalogs.SearchAsync("01", DocumentType.Invoice);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(invoice?.Description, Is.EqualTo("Factura"));
            Assert.That(igv?.Extras["Nombre"], Is.EqualTo("IGV"));
            Assert.That(igv?.Extras["Código internacional"], Is.EqualTo("VAT"));
            Assert.That((await catalogs.GetAsync("07"))?.Items, Has.Count.EqualTo(19));
            Assert.That(await catalogs.GetAsync("XX"), Is.Null);
            Assert.That(await catalogs.SearchAsync("07", "99"), Is.Null);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Respects_the_validities_saved_in_the_table()
    {
        var catalogs = new SunatCatalogRepository(_context, _cache);
        var before = new DateOnly(2026, 12, 31);
        var from = new DateOnly(2027, 1, 1);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(await catalogs.IsValidAsync("10", DebitNoteReason.Penalties, before), Is.False);
            Assert.That(await catalogs.IsValidAsync("10", DebitNoteReason.Penalties, from), Is.True);
            Assert.That(await catalogs.IsValidAsync("11", "05", from), Is.False);
            Assert.That(await catalogs.IsValidAsync("07", IgvAffectationType.Taxable, from), Is.True);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task A_change_in_the_table_sees_to_refresh_without_touch_the_code()
    {
        var catalogs = new SunatCatalogRepository(_context, _cache);
        var date = new DateOnly(2027, 3, 1);
        Assert.That(await catalogs.IsValidAsync("10", "02", date), Is.True);

        var item = await _context.ItemCatalogs.FirstAsync(i => i.Catalog.Number == "10" && i.Code == "02");
        item.Active = false;
        await _context.SaveChangesAsync();

        Assert.That(await catalogs.IsValidAsync("10", "02", date), Is.True, "Sigue en caché hasta refrescar.");
        catalogs.Refresh();
        Assert.That(await catalogs.IsValidAsync("10", "02", date), Is.False);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="code">Valor de entrada 'code'.</param>
    /// <param name="expected">Valor de entrada 'expected'.</param>
    /// <returns>El resultado de la operación.</returns>
    [TestCase("10101502", true)]
    [TestCase("10101500", true)]
    [TestCase("00000000", true)]
    [TestCase("99999999", true)]
    [TestCase("10100000", false)]
    [TestCase("12345678", false)]
    [TestCase("1010150A", false)]
    [TestCase(null, false)]
    public async Task Valid_the_code_of_product_against_the_table(string code, bool expected)
    {
        var products = new SunatProductRepository(_context);

        Assert.That(await products.IsValidAsync(code), Is.EqualTo(expected));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Searches_products_by_start_of_code()
    {
        var products = new SunatProductRepository(_context);

        var results = await products.SearchAsync("101015");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(results, Is.Not.Empty);
            Assert.That(results.All(r => r.Key.StartsWith("101015", StringComparison.Ordinal)), Is.True);
            Assert.That(await products.DescriptionAsync("10101502"), Is.EqualTo("Perros"));
        }
    }
}