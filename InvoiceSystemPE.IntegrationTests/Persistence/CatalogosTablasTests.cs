using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Initializers;
using InvoiceSystemPE.Infrastructure.DataAccess.Repositories;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;

namespace InvoiceSystemPE.IntegrationTests.Persistence;

/// <summary>
/// Carga inicial y lectura de los catálogos SUNAT desde sus tablas maestras, con una base de datos en
/// memoria. La búsqueda de productos por texto usa funciones de SQL Server y se prueba contra SQL Server.
/// </summary>
[TestFixture]
public class CatalogosTablasTests
{

    /// <summary>
    /// Almacena el estado asociado a _contexto.
    /// </summary>
    private AppDbContext _contexto;

    /// <summary>
    /// Almacena el estado asociado a _cache.
    /// </summary>
    private MemoryCache _cache;

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [SetUp]
    public async Task Preparar()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _contexto = new AppDbContext(options, new EmpresaActual());
        _cache = new MemoryCache(new MemoryCacheOptions());

        await new CatalogosInitializer(_contexto, NullLogger<CatalogosInitializer>.Instance).CargarAsync();
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    [TearDown]
    public void Limpiar()
    {
        _contexto.Dispose();
        _cache.Dispose();
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task La_carga_inicial_llena_las_cuatro_tablas()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(await _contexto.Catalogos.CountAsync(), Is.EqualTo(CatalogosSunat.Todos.Count));
            Assert.That(await _contexto.CatalogosItems.CountAsync(), Is.EqualTo(CatalogosSunat.Todos.Sum(c => c.Items.Count)));
            Assert.That(await _contexto.ProductosSunat.CountAsync(), Is.EqualTo(CodigosProductoSunat.Cantidad));
            Assert.That(await _contexto.Ubigeos.CountAsync(), Is.EqualTo(UbigeosInei.Todos.Count));
            Assert.That((await _contexto.Ubigeos.FindAsync("150122"))?.Distrito, Is.EqualTo("MIRAFLORES"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Repetir_la_carga_no_duplica_ni_pisa_cambios_hechos_en_la_tabla()
    {
        var item = await _contexto.CatalogosItems.FirstAsync(i => i.Catalogo.Numero == "01" && i.Codigo == "01");
        item.Descripcion = "Factura (editado en la tabla)";
        await _contexto.SaveChangesAsync();

        var resultado = await new CatalogosInitializer(_contexto, NullLogger<CatalogosInitializer>.Instance).CargarAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado, Is.EqualTo(new CatalogosInitializer.Resultado(0, 0, 0, 0)));
            Assert.That((await _contexto.CatalogosItems.FirstAsync(i => i.Id == item.Id)).Descripcion, Is.EqualTo("Factura (editado en la tabla)"));
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task La_carga_agrega_solo_lo_que_falta()
    {
        var item = await _contexto.CatalogosItems.FirstAsync(i => i.Catalogo.Numero == "07" && i.Codigo == "10");
        _contexto.CatalogosItems.Remove(item);
        await _contexto.SaveChangesAsync();

        var resultado = await new CatalogosInitializer(_contexto, NullLogger<CatalogosInitializer>.Instance).CargarAsync();

        Assert.That(resultado, Is.EqualTo(new CatalogosInitializer.Resultado(0, 1, 0, 0)));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Lee_los_catalogos_de_la_tabla_con_sus_columnas_adicionales()
    {
        var catalogos = new CatalogosSunatRepository(_contexto, _cache);

        var igv = await catalogos.BuscarAsync("05", Tributo.Igv);
        var factura = await catalogos.BuscarAsync("01", TipoDocumento.Factura);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(factura?.Descripcion, Is.EqualTo("Factura"));
            Assert.That(igv?.Extras["Nombre"], Is.EqualTo("IGV"));
            Assert.That(igv?.Extras["Código internacional"], Is.EqualTo("VAT"));
            Assert.That((await catalogos.ObtenerAsync("07"))?.Items, Has.Count.EqualTo(19));
            Assert.That(await catalogos.ObtenerAsync("XX"), Is.Null);
            Assert.That(await catalogos.BuscarAsync("07", "99"), Is.Null);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Respeta_las_vigencias_guardadas_en_la_tabla()
    {
        var catalogos = new CatalogosSunatRepository(_contexto, _cache);
        var antes = new DateOnly(2026, 12, 31);
        var desde = new DateOnly(2027, 1, 1);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(await catalogos.EsValidoAsync("10", MotivoNotaDebito.Penalidades, antes), Is.False);
            Assert.That(await catalogos.EsValidoAsync("10", MotivoNotaDebito.Penalidades, desde), Is.True);
            Assert.That(await catalogos.EsValidoAsync("11", "05", desde), Is.False);
            Assert.That(await catalogos.EsValidoAsync("07", TipoAfectacionIgv.Gravado, desde), Is.True);
        }
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Un_cambio_en_la_tabla_se_ve_al_refrescar_sin_tocar_el_codigo()
    {
        var catalogos = new CatalogosSunatRepository(_contexto, _cache);
        var fecha = new DateOnly(2027, 3, 1);
        Assert.That(await catalogos.EsValidoAsync("10", "02", fecha), Is.True);

        var item = await _contexto.CatalogosItems.FirstAsync(i => i.Catalogo.Numero == "10" && i.Codigo == "02");
        item.Activo = false;
        await _contexto.SaveChangesAsync();

        Assert.That(await catalogos.EsValidoAsync("10", "02", fecha), Is.True, "Sigue en caché hasta refrescar.");
        catalogos.Refrescar();
        Assert.That(await catalogos.EsValidoAsync("10", "02", fecha), Is.False);
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="codigo">Valor de entrada 'codigo'.</param>
    /// <param name="esperado">Valor de entrada 'esperado'.</param>
    /// <returns>El resultado de la operación.</returns>
    [TestCase("10101502", true)]
    [TestCase("10101500", true)]
    [TestCase("00000000", true)]
    [TestCase("99999999", true)]
    [TestCase("10100000", false)]
    [TestCase("12345678", false)]
    [TestCase("1010150A", false)]
    [TestCase(null, false)]
    public async Task Valida_el_codigo_de_producto_contra_la_tabla(string codigo, bool esperado)
    {
        var productos = new ProductosSunatRepository(_contexto);

        Assert.That(await productos.EsValidoAsync(codigo), Is.EqualTo(esperado));
    }

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    public async Task Busca_productos_por_inicio_de_codigo()
    {
        var productos = new ProductosSunatRepository(_contexto);

        var resultados = await productos.BuscarAsync("101015");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultados, Is.Not.Empty);
            Assert.That(resultados.All(r => r.Key.StartsWith("101015", StringComparison.Ordinal)), Is.True);
            Assert.That(await productos.DescripcionAsync("10101502"), Is.EqualTo("Perros"));
        }
    }
}