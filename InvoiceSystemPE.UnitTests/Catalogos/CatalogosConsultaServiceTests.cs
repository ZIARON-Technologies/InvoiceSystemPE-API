using InvoiceSystemPE.Common.Catalogs;
using InvoiceSystemPE.Application.Catalogos;
using InvoiceSystemPE.Common;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;

namespace InvoiceSystemPE.UnitTests.Catalogos;

/// <summary>Verifica las reglas y mensajes de las consultas de catálogos.</summary>
[TestFixture]
public sealed class CatalogosConsultaServiceTests
{
    /// <summary>Una búsqueda corta devuelve el error catalogado sin consultar productos.</summary>
    [Test]
    public async Task Buscar_productos_corto_devuelve_error_catalogado()
    {
        var productos = new Productos();
        var servicio = new CatalogosConsultaService(productos, new Ubigeos(), null);

        var resultado = await servicio.BuscarProductosAsync("ab", 20, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.Status, Is.False);
            Assert.That(resultado.HttpStatusCode, Is.EqualTo(400));
            Assert.That(resultado.Message, Is.EqualTo(AppResponseMessages.Error.SearchTextTooShort));
            Assert.That(resultado.MessageCode, Is.EqualTo(AppResponseCodes.Messages.Error.SearchTextTooShort));
            Assert.That(productos.Consultas, Is.Zero);
        }
    }

    /// <summary>Las búsquedas exitosas incluyen datos y mensaje de la operación.</summary>
    [Test]
    public async Task Buscar_catalogos_devuelve_datos_y_mensajes()
    {
        var ubigeos = new Ubigeos();
        var servicio = new CatalogosConsultaService(new Productos(), ubigeos, null);
        var productos = await servicio.BuscarProductosAsync("arroz", 20, CancellationToken.None);
        var ubicaciones = await servicio.BuscarUbigeosAsync("lima", 100, CancellationToken.None);
        var corta = await servicio.BuscarUbigeosAsync("l", 10, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(productos.Value.Single().Codigo, Is.EqualTo("12345678"));
            Assert.That(productos.MessageCode, Is.EqualTo(AppResponseCodes.Messages.EndpointOperations.CatalogoProductosBuscarProductos));
            Assert.That(ubicaciones.Value.Single().Distrito, Is.EqualTo("LIMA"));
            Assert.That(ubicaciones.MessageCode, Is.EqualTo(AppResponseCodes.Messages.EndpointOperations.CatalogoUbigeosBuscarUbigeos));
            Assert.That(ubigeos.Maximo, Is.EqualTo(50));
            Assert.That(corta.Value, Is.Empty);
            Assert.That(ubigeos.Consultas, Is.EqualTo(1));
        }
    }

    /// <summary>Un catálogo inexistente conserva el estado y código de error.</summary>
    [Test]
    public async Task Catalogo_inexistente_devuelve_404()
    {
        var servicio = new CatalogosConsultaService(new Productos(), new Ubigeos(), new Catalogos());
        var resultado = await servicio.ObtenerAsync("99", CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(resultado.Status, Is.False);
            Assert.That(resultado.HttpStatusCode, Is.EqualTo(404));
            Assert.That(resultado.Message, Is.EqualTo(AppResponseMessages.PublicApi.SunatCatalogNotFound("99")));
            Assert.That(resultado.MessageCode, Is.EqualTo(AppResponseCodes.Messages.PublicApi.SunatCatalogNotFound));
        }
    }

    private sealed class Catalogos : ICatalogosSunat
    {
        public Task<CatalogoSunat> ObtenerAsync(string numero, CancellationToken cancellationToken = default) => Task.FromResult<CatalogoSunat>(null);
        public Task<CatalogoSunatItem> BuscarAsync(string numero, string codigo, CancellationToken cancellationToken = default) => Task.FromResult<CatalogoSunatItem>(null);
        public Task<bool> EsValidoAsync(string numero, string codigo, DateOnly fecha, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public void Refrescar() { }
    }

    private sealed class Productos : IProductosSunat
    {
        public int Consultas { get; private set; }
        public Task<bool> EsValidoAsync(string codigo, CancellationToken cancellationToken = default) => Task.FromResult(true);
        public Task<string> DescripcionAsync(string codigo, CancellationToken cancellationToken = default) => Task.FromResult("Arroz");
        public Task<IReadOnlyList<KeyValuePair<string, string>>> BuscarAsync(string texto, int maximo = 20, CancellationToken cancellationToken = default)
        {
            Consultas++;
            return Task.FromResult<IReadOnlyList<KeyValuePair<string, string>>>([new("12345678", "Arroz")]);
        }
    }

    private sealed class Ubigeos : IUbigeos
    {
        public int Consultas { get; private set; }
        public int Maximo { get; private set; }
        public Task<Ubigeo> ObtenerAsync(string codigo, CancellationToken cancellationToken = default) => Task.FromResult<Ubigeo>(null);
        public Task<IReadOnlyList<Ubigeo>> BuscarAsync(string texto, int maximo, CancellationToken cancellationToken = default)
        {
            Consultas++;
            Maximo = maximo;
            return Task.FromResult<IReadOnlyList<Ubigeo>>([new() { Codigo = "150101", Departamento = "LIMA", Provincia = "LIMA", Distrito = "LIMA" }]);
        }
    }
}