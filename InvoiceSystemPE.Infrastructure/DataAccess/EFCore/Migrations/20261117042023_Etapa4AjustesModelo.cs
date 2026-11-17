using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Migrations
{
    /// <inheritdoc />
    public partial class Etapa4AjustesModelo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "IdPublico",
                table: "ApiKey",
                type: "uniqueidentifier",
                nullable: false,
                defaultValueSql: "NEWID()");

            migrationBuilder.InsertData(
                table: "Plan",
                columns: new[] { "Id", "Activo", "Codigo", "CreadoEl", "CreadoPor", "MaxComprobantesMes", "MaxEmpresas", "MaxUsuarios", "ModificadoEl", "ModificadoPor", "Nombre", "PermiteApi" },
                values: new object[] { (short)1, true, "PRUEBA", new DateTime(2026, 11, 16, 0, 0, 0, 0, DateTimeKind.Utc), null, 50, 1, 2, null, null, "Prueba", true });

            migrationBuilder.CreateIndex(
                name: "IX_ApiKey_IdPublico",
                table: "ApiKey",
                column: "IdPublico",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ApiKey_IdPublico",
                table: "ApiKey");

            migrationBuilder.DeleteData(
                table: "Plan",
                keyColumn: "Id",
                keyValue: (short)1);

            migrationBuilder.DropColumn(
                name: "IdPublico",
                table: "ApiKey");
        }
    }
}