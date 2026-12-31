using System.Data.Common;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.UnitTests.Seed;
using Microsoft.EntityFrameworkCore;

namespace InvoiceSystemPE.IntegrationTests.Persistence;

/// <summary>
/// Aplica las migraciones contra SQL Server real (la migración ReferenceData ejecuta los scripts de semilla) y vuelve a
/// ejecutar los scripts: sintaxis, tipos, acentos en las columnas UTF-8 e idempotencia.
/// </summary>
[TestFixture]
public sealed class CatalogTablesSqlTests
{
    /// <summary>
    /// Scripts en el orden en que se ejecutan.
    /// </summary>
    private static readonly string[] Scripts =
    [
        SeedData.CatalogsFile, SeedData.ProductsFile, SeedData.UbigeoFile, SeedData.ResponseCodesFile, SeedData.LocalizationFile,
        SeedData.SecurityFile, SeedData.PlansFile,
    ];

    /// <summary>
    /// La migración carga todas las filas y, al repetir los scripts, no se duplican ni se pisa lo editado en las tablas.
    /// </summary>
    /// <returns>El resultado de la operación.</returns>
    [Test]
    [Explicit("Requiere SQL Server LocalDB y crea una base temporal aislada.")]
    public async Task Seed_scripts_load_everything_once_and_keep_edited_rows()
    {
        var name = $"InvoiceSystemPE_Test_{Guid.NewGuid():N}";
        var text = $"Server=(localdb)\\MSSQLLocalDB;Database={name};Integrated Security=true;TrustServerCertificate=true";
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(text).Options;
        await using var db = new AppDbContext(options, new CurrentCompany());
        try
        {
            await db.Database.MigrateAsync();
            var connection = db.Database.GetDbConnection();
            await connection.OpenAsync();

            await ExecuteAsync(connection, "UPDATE [Catalog].[SunatCatalogItem] SET [Description] = N'Factura (editada)' WHERE [Code] = N'01' AND [CatalogId] = (SELECT [Id] FROM [Catalog].[SunatCatalog] WHERE [Number] = N'01');");
            await RunScriptsAsync(connection);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(await CountAsync(connection, "[Catalog].[SunatCatalog]"), Is.EqualTo(SeedData.Catalogs.Count));
                Assert.That(await CountAsync(connection, "[Catalog].[SunatCatalogItem]"), Is.EqualTo(SeedData.Catalogs.Sum(c => c.Items.Count)));
                Assert.That(await CountAsync(connection, "[Catalog].[SunatProduct]"), Is.EqualTo(SeedData.Products.Count));
                Assert.That(await CountAsync(connection, "[Catalog].[Ubigeo]"), Is.EqualTo(SeedData.Ubigeos.Count));
                Assert.That(await CountAsync(connection, "[Catalog].[SunatResponseCode]"), Is.EqualTo(SeedData.ResponseCodes.Count));
                Assert.That(await CountAsync(connection, "[Localization].[TextTranslation]"), Is.EqualTo(SeedData.Translations.Count));
                Assert.That(await CountAsync(connection, "[Security].[RoleTemplatePermission]"), Is.EqualTo(SeedData.RoleTemplatePermissions.Count));
                Assert.That(await CountAsync(connection, "[Platform].[PlanBenefit]"), Is.EqualTo(SeedData.PlanBenefits.Count));
                Assert.That(await ScalarAsync(connection, "SELECT [Name] FROM [Catalog].[SunatCatalog] WHERE [Number] = N'01'"), Is.EqualTo("Código de tipo de documento"));
                Assert.That(await ScalarAsync(connection, "SELECT [Description] FROM [Catalog].[SunatCatalogItem] WHERE [Code] = N'01' AND [CatalogId] = (SELECT [Id] FROM [Catalog].[SunatCatalog] WHERE [Number] = N'01')"), Is.EqualTo("Factura (editada)"));
            }
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    /// <summary>
    /// Ejecuta los scripts en orden.
    /// </summary>
    /// <param name="connection">Conexión abierta.</param>
    /// <returns>Una tarea que termina al ejecutar todos.</returns>
    private static async Task RunScriptsAsync(DbConnection connection)
    {
        foreach (var script in Scripts)
        {
            await ExecuteAsync(connection, SeedScripts.Text(script));
        }
    }

    /// <summary>
    /// Ejecuta un lote SQL sin parámetros.
    /// </summary>
    /// <param name="connection">Conexión abierta.</param>
    /// <param name="sql">Valor de entrada 'sql'.</param>
    /// <returns>Una tarea que termina al ejecutar el lote.</returns>
    private static async Task ExecuteAsync(DbConnection connection, string sql)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.CommandTimeout = 300;
        await command.ExecuteNonQueryAsync();
    }

    /// <summary>
    /// Cantidad de filas de una tabla.
    /// </summary>
    /// <param name="connection">Conexión abierta.</param>
    /// <param name="table">Tabla con su esquema.</param>
    /// <returns>La cantidad de filas.</returns>
    private static async Task<int> CountAsync(DbConnection connection, string table)
    {
        return Convert.ToInt32(await ScalarAsync(connection, $"SELECT COUNT(*) FROM {table}"), System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Primer valor de una consulta.
    /// </summary>
    /// <param name="connection">Conexión abierta.</param>
    /// <param name="sql">Valor de entrada 'sql'.</param>
    /// <returns>El valor.</returns>
    private static async Task<object> ScalarAsync(DbConnection connection, string sql)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;

        return await command.ExecuteScalarAsync();
    }
}