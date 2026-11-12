using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Migrations
{
    /// <inheritdoc />
    public partial class SeguridadEmpresas : Migration
    {
        /// <summary>Perfiles Administrador, Emisor y Solo lectura para cada cuenta existente (Common.Seguridad.Permisos).</summary>
        private const string PerfilesPredefinidosSql = """
            INSERT INTO Perfil (IdPublico, CuentaId, Nombre, Descripcion, EsAdministrador, EsPredefinido, CreadoEl)
            SELECT NEWID(), c.Id, v.Nombre, v.Descripcion, v.EsAdministrador, 1, SYSUTCDATETIME()
            FROM Cuenta c
            CROSS JOIN (VALUES
                (N'Administrador', N'Acceso total, incluida la seguridad y los datos de la empresa.', 1),
                (N'Emisor', N'Emite comprobantes y registra clientes y productos.', 0),
                (N'Solo lectura', N'Consulta comprobantes, clientes, productos y reportes, sin modificar nada.', 0)
            ) AS v (Nombre, Descripcion, EsAdministrador);

            INSERT INTO PerfilPermiso (PerfilId, Permiso)
            SELECT p.Id, v.Permiso
            FROM Perfil p
            JOIN (VALUES
                (N'Emisor', 'comprobantes.ver'), (N'Emisor', 'comprobantes.emitir'), (N'Emisor', 'clientes.ver'),
                (N'Emisor', 'clientes.editar'), (N'Emisor', 'productos.ver'), (N'Emisor', 'productos.editar'),
                (N'Emisor', 'reportes.ver'),
                (N'Solo lectura', 'comprobantes.ver'), (N'Solo lectura', 'clientes.ver'), (N'Solo lectura', 'productos.ver'),
                (N'Solo lectura', 'reportes.ver')
            ) AS v (Nombre, Permiso) ON v.Nombre = p.Nombre;
            """;

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {

            migrationBuilder.AddColumn<bool>(
                name: "DebeCambiarClave",
                table: "Usuario",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Telefono",
                table: "Usuario",
                type: "varchar(20)",
                unicode: false,
                maxLength: 20,
                nullable: true);


            migrationBuilder.CreateTable(
                name: "Perfil",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdPublico = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CuentaId = table.Column<int>(type: "int", nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    EsAdministrador = table.Column<bool>(type: "bit", nullable: false),
                    EsPredefinido = table.Column<bool>(type: "bit", nullable: false),
                    CreadoEl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<int>(type: "int", nullable: true),
                    ModificadoEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Perfil", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Perfil_Cuenta_CuentaId",
                        column: x => x.CuentaId,
                        principalTable: "Cuenta",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Ubigeo",
                columns: table => new
                {
                    Codigo = table.Column<string>(type: "char(6)", unicode: false, fixedLength: true, maxLength: 6, nullable: false),
                    Departamento = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Provincia = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Distrito = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ubigeo", x => x.Codigo);
                });

            migrationBuilder.CreateTable(
                name: "PerfilPermiso",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PerfilId = table.Column<int>(type: "int", nullable: false),
                    Permiso = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PerfilPermiso", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PerfilPermiso_Perfil_PerfilId",
                        column: x => x.PerfilId,
                        principalTable: "Perfil",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });


            migrationBuilder.CreateIndex(
                name: "IX_Perfil_CuentaId_Nombre",
                table: "Perfil",
                columns: new[] { "CuentaId", "Nombre" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Perfil_IdPublico",
                table: "Perfil",
                column: "IdPublico",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PerfilPermiso_PerfilId_Permiso",
                table: "PerfilPermiso",
                columns: new[] { "PerfilId", "Permiso" },
                unique: true);

            // Datos: cada cuenta recibe sus perfiles predefinidos y cada acceso pasa de su rol (1 Administrador,
            // 2 Emisor, 3 Solo lectura) al perfil del mismo nombre en la cuenta dueña de la empresa.
            migrationBuilder.Sql(PerfilesPredefinidosSql);

            migrationBuilder.AddColumn<int>(
                name: "PerfilId",
                table: "EmpresaUsuario",
                type: "int",
                nullable: true);

            // EXEC: la columna recién agregada solo existe para el siguiente lote (también si se genera el script).
            migrationBuilder.Sql("""
                EXEC(N'UPDATE eu SET PerfilId = p.Id
                FROM EmpresaUsuario eu
                JOIN Empresa e ON e.Id = eu.EmpresaId
                JOIN Perfil p ON p.CuentaId = e.CuentaId
                 AND p.Nombre = CASE eu.Rol WHEN 1 THEN N''Administrador'' WHEN 2 THEN N''Emisor'' ELSE N''Solo lectura'' END;');
                """);

            migrationBuilder.AlterColumn<int>(
                name: "PerfilId",
                table: "EmpresaUsuario",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.DropColumn(
                name: "Rol",
                table: "EmpresaUsuario");

            migrationBuilder.CreateIndex(
                name: "IX_EmpresaUsuario_PerfilId",
                table: "EmpresaUsuario",
                column: "PerfilId");

            migrationBuilder.AddForeignKey(
                name: "FK_EmpresaUsuario_Perfil_PerfilId",
                table: "EmpresaUsuario",
                column: "PerfilId",
                principalTable: "Perfil",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte>(
                name: "Rol",
                table: "EmpresaUsuario",
                type: "tinyint",
                nullable: false,
                defaultValue: (byte)3);

            migrationBuilder.Sql("""
                EXEC(N'UPDATE eu SET Rol = CASE WHEN p.EsAdministrador = 1 THEN 1 WHEN p.Nombre = N''Emisor'' THEN 2 ELSE 3 END
                FROM EmpresaUsuario eu JOIN Perfil p ON p.Id = eu.PerfilId;');
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_EmpresaUsuario_Perfil_PerfilId",
                table: "EmpresaUsuario");

            migrationBuilder.DropTable(
                name: "PerfilPermiso");

            migrationBuilder.DropTable(
                name: "Ubigeo");

            migrationBuilder.DropTable(
                name: "Perfil");

            migrationBuilder.DropIndex(
                name: "IX_EmpresaUsuario_PerfilId",
                table: "EmpresaUsuario");

            migrationBuilder.DropColumn(
                name: "DebeCambiarClave",
                table: "Usuario");

            migrationBuilder.DropColumn(
                name: "Telefono",
                table: "Usuario");

            migrationBuilder.DropColumn(
                name: "PerfilId",
                table: "EmpresaUsuario");
        }
    }
}