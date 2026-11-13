using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Migrations
{
    /// <summary>
    /// Sesión única por usuario: identificador de la sesión (claim <c>sid</c> del token de acceso) y motivo por el
    /// que se cerró cada token de refresco.
    /// </summary>
    public partial class SesionUnica : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte>(
                name: "MotivoRevocacion",
                table: "TokenRefresco",
                type: "tinyint",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "Sesion",
                table: "TokenRefresco",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            // Las sesiones ya abiertas reciben cada una su propio identificador (no pueden compartir el vacío).
            migrationBuilder.Sql("UPDATE TokenRefresco SET Sesion = NEWID();");

            migrationBuilder.CreateIndex(
                name: "IX_TokenRefresco_Sesion_RevocadoEl",
                table: "TokenRefresco",
                columns: new[] { "Sesion", "RevocadoEl" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_TokenRefresco_Sesion_RevocadoEl",
                table: "TokenRefresco");

            migrationBuilder.DropColumn(
                name: "MotivoRevocacion",
                table: "TokenRefresco");

            migrationBuilder.DropColumn(
                name: "Sesion",
                table: "TokenRefresco");
        }
    }
}