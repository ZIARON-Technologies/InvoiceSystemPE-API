using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Seed;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Migrations
{
    /// <summary>
    /// Carga los datos de referencia con los scripts de <c>database/seed</c>: catálogos de SUNAT, productos, ubigeo,
    /// códigos de retorno, idiomas y textos, permisos y perfiles predefinidos, y planes de suscripción. Los scripts solo agregan lo que falta.
    /// </summary>
    public partial class ReferenceData : Migration
    {
        /// <summary>
        /// Scripts en el orden en que se ejecutan.
        /// </summary>
        private static readonly string[] Scripts =
        [
            "01-sunat-catalogs.sql",
            "02-sunat-products.sql",
            "03-ubigeo.sql",
            "04-sunat-response-codes.sql",
            "05-localization.sql",
            "06-security.sql",
            "07-subscription-plans.sql",
        ];

        /// <summary>
        /// Ejecuta los scripts de semilla.
        /// </summary>
        /// <param name="migrationBuilder">Constructor de la migración.</param>
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var script in Scripts)
            {
                migrationBuilder.Sql(SeedScript.Read(script));
            }
        }

        /// <summary>
        /// Quita los datos de referencia, en el orden inverso a sus dependencias.
        /// </summary>
        /// <param name="migrationBuilder">Constructor de la migración.</param>
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DELETE FROM [Platform].[PlanBenefit];
                DELETE FROM [Platform].[SubscriptionPlan] WHERE NOT EXISTS (SELECT 1 FROM [Platform].[Subscription] AS s WHERE s.[PlanId] = [Platform].[SubscriptionPlan].[Id]);
                DELETE FROM [Security].[RoleTemplatePermission];
                DELETE FROM [Security].[RoleTemplate];
                DELETE FROM [Security].[Permission];
                DELETE FROM [Security].[PermissionGroup];
                DELETE FROM [Localization].[TextTranslation];
                DELETE FROM [Localization].[TextEntry];
                DELETE FROM [Localization].[Language];
                DELETE FROM [Catalog].[SunatResponseCode];
                DELETE FROM [Catalog].[Ubigeo];
                DELETE FROM [Catalog].[SunatProduct];
                DELETE FROM [Catalog].[SunatCatalogItem];
                DELETE FROM [Catalog].[SunatCatalog];
                """);
        }
    }
}