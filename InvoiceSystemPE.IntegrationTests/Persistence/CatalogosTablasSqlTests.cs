using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Initializers;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace InvoiceSystemPE.IntegrationTests.Persistence;

/// <summary>Comprueba la carga repetida de catálogos contra columnas CHAR de SQL Server.</summary>
[TestFixture]
public sealed class CatalogosTablasSqlTests
{
    /// <summary>La segunda carga reconoce el código corto rellenado por SQL Server y no intenta insertarlo nuevamente.</summary>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Carga_repetida_reconoce_codigo_char_rellenado()
    {
        var nombre = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var cadena = $"Server=(localdb)\\MSSQLLocalDB;Database={nombre};Integrated Security=true;TrustServerCertificate=true";
        var opciones = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(cadena).Options;
        await using var db = new AppDbContext(opciones, new EmpresaActual());
        try
        {
            await db.Database.MigrateAsync();
            var inicializador = new CatalogosInitializer(db, NullLogger<CatalogosInitializer>.Instance);
            await inicializador.CargarAsync();
            db.ChangeTracker.Clear();

            var repetida = await inicializador.CargarAsync();

            Assert.That(repetida, Is.EqualTo(new CatalogosInitializer.Resultado(0, 0, 0, 0)));
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
}