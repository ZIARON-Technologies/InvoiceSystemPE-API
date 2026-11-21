using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Migrations
{
    /// <inheritdoc />
    public partial class ModeloInicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Auditoria",
                columns: table => new {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CuentaId = table.Column<int>(type: "int", nullable: true),
                    EmpresaId = table.Column<int>(type: "int", nullable: true),
                    UsuarioId = table.Column<int>(type: "int", nullable: true),
                    ApiKeyId = table.Column<int>(type: "int", nullable: true),
                    Accion = table.Column<string>(type: "varchar(80)", unicode: false, maxLength: 80, nullable: false),
                    Entidad = table.Column<string>(type: "varchar(80)", unicode: false, maxLength: 80, nullable: true),
                    EntidadId = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: true),
                    Detalle = table.Column<string>(type: "varchar(max)", unicode: false, nullable: true),
                    Ip = table.Column<string>(type: "varchar(45)", unicode: false, maxLength: 45, nullable: true),
                    Fecha = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Auditoria", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Catalogo",
                columns: table => new {
                    Id = table.Column<short>(type: "smallint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Numero = table.Column<string>(type: "varchar(5)", unicode: false, maxLength: 5, nullable: false),
                    Nombre = table.Column<string>(type: "varchar(150)", unicode: false, maxLength: 150, nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    CreadoEl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<int>(type: "int", nullable: true),
                    ModificadoEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Catalogo", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Cuenta",
                columns: table => new {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdPublico = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Nombre = table.Column<string>(type: "varchar(150)", unicode: false, maxLength: 150, nullable: false),
                    CorreoContacto = table.Column<string>(type: "varchar(254)", unicode: false, maxLength: 254, nullable: false),
                    Telefono = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    CreadoEl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<int>(type: "int", nullable: true),
                    ModificadoEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Cuenta", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Plan",
                columns: table => new {
                    Id = table.Column<short>(type: "smallint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    Nombre = table.Column<string>(type: "varchar(60)", unicode: false, maxLength: 60, nullable: false),
                    PrecioMensual = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    PrecioAnual = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Descripcion = table.Column<string>(type: "varchar(180)", unicode: false, maxLength: 180, nullable: false),
                    Orden = table.Column<short>(type: "smallint", nullable: false),
                    Recomendado = table.Column<bool>(type: "bit", nullable: false),
                    MaxEmpresas = table.Column<int>(type: "int", nullable: true),
                    MaxUsuarios = table.Column<int>(type: "int", nullable: true),
                    MaxComprobantesMes = table.Column<int>(type: "int", nullable: true),
                    PermiteApi = table.Column<bool>(type: "bit", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    CreadoEl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<int>(type: "int", nullable: true),
                    ModificadoEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Plan", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ProductoSunat",
                columns: table => new {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "char(8)", unicode: false, fixedLength: true, maxLength: 8, nullable: false),
                    Descripcion = table.Column<string>(type: "varchar(300)", unicode: false, maxLength: 300, nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    CreadoEl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<int>(type: "int", nullable: true),
                    ModificadoEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductoSunat", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Ubigeo",
                columns: table => new {
                    Codigo = table.Column<string>(type: "char(6)", unicode: false, fixedLength: true, maxLength: 6, nullable: false),
                    Departamento = table.Column<string>(type: "varchar(60)", unicode: false, maxLength: 60, nullable: false),
                    Provincia = table.Column<string>(type: "varchar(60)", unicode: false, maxLength: 60, nullable: false),
                    Distrito = table.Column<string>(type: "varchar(60)", unicode: false, maxLength: 60, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ubigeo", x => x.Codigo);
                });

            migrationBuilder.CreateTable(
                name: "Usuario",
                columns: table => new {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdPublico = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Correo = table.Column<string>(type: "varchar(254)", unicode: false, maxLength: 254, nullable: false),
                    Nombres = table.Column<string>(type: "varchar(80)", unicode: false, maxLength: 80, nullable: false),
                    ApellidoPaterno = table.Column<string>(type: "varchar(80)", unicode: false, maxLength: 80, nullable: false),
                    ApellidoMaterno = table.Column<string>(type: "varchar(80)", unicode: false, maxLength: 80, nullable: false),
                    Telefono = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: true),
                    PasswordHash = table.Column<string>(type: "varchar(200)", unicode: false, maxLength: 200, nullable: false),
                    CorreoConfirmado = table.Column<bool>(type: "bit", nullable: false),
                    HashTokenConfirmacionCorreo = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: true),
                    TokenConfirmacionCorreoExpira = table.Column<DateTime>(type: "datetime2", nullable: true),
                    HashTokenRecuperacionClave = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: true),
                    TokenRecuperacionClaveExpira = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DebeCambiarClave = table.Column<bool>(type: "bit", nullable: false),
                    IntentosFallidos = table.Column<int>(type: "int", nullable: false),
                    BloqueosConsecutivos = table.Column<int>(type: "int", nullable: false),
                    UltimoIntentoFallido = table.Column<DateTime>(type: "datetime2", nullable: true),
                    TelefonoVerificado = table.Column<bool>(type: "bit", nullable: false),
                    EnviosCorreoDesde = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EnviosCorreo = table.Column<int>(type: "int", nullable: false),
                    MfaHabilitado = table.Column<bool>(type: "bit", nullable: false),
                    SecretoTotpProtegido = table.Column<string>(type: "varchar(1000)", unicode: false, maxLength: 1000, nullable: true),
                    SecretoTotpPendienteProtegido = table.Column<string>(type: "varchar(1000)", unicode: false, maxLength: 1000, nullable: true),
                    TotpPendienteExpira = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UltimoIntervaloTotpAceptado = table.Column<long>(type: "bigint", nullable: true),
                    BloqueadoHasta = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UltimoAcceso = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    CreadoEl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<int>(type: "int", nullable: true),
                    ModificadoEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Usuario", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CatalogoItem",
                columns: table => new {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CatalogoId = table.Column<short>(type: "smallint", nullable: false),
                    Codigo = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    Descripcion = table.Column<string>(type: "varchar(500)", unicode: false, maxLength: 500, nullable: false),
                    Extras = table.Column<string>(type: "varchar(1000)", unicode: false, maxLength: 1000, nullable: true),
                    VigenteDesde = table.Column<DateOnly>(type: "date", nullable: true),
                    VigenteHasta = table.Column<DateOnly>(type: "date", nullable: true),
                    Orden = table.Column<int>(type: "int", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    CreadoEl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<int>(type: "int", nullable: true),
                    ModificadoEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CatalogoItem", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CatalogoItem_Catalogo_CatalogoId",
                        column: x => x.CatalogoId,
                        principalTable: "Catalogo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Empresa",
                columns: table => new {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdPublico = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CuentaId = table.Column<int>(type: "int", nullable: false),
                    Ruc = table.Column<string>(type: "char(11)", unicode: false, fixedLength: true, maxLength: 11, nullable: false),
                    RazonSocial = table.Column<string>(type: "varchar(200)", unicode: false, maxLength: 200, nullable: false),
                    NombreComercial = table.Column<string>(type: "varchar(200)", unicode: false, maxLength: 200, nullable: true),
                    Direccion = table.Column<string>(type: "varchar(250)", unicode: false, maxLength: 250, nullable: false),
                    Urbanizacion = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: true),
                    Departamento = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: false),
                    Provincia = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: false),
                    Distrito = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: false),
                    Ubigeo = table.Column<string>(type: "char(6)", unicode: false, fixedLength: true, maxLength: 6, nullable: false),
                    CodigoEstablecimiento = table.Column<string>(type: "char(4)", unicode: false, fixedLength: true, maxLength: 4, nullable: false),
                    CuentaDetracciones = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: true),
                    Correo = table.Column<string>(type: "varchar(254)", unicode: false, maxLength: 254, nullable: true),
                    Telefono = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: true),
                    SitioWeb = table.Column<string>(type: "varchar(200)", unicode: false, maxLength: 200, nullable: true),
                    LogoRuta = table.Column<string>(type: "varchar(300)", unicode: false, maxLength: 300, nullable: true),
                    Ambiente = table.Column<byte>(type: "tinyint", nullable: false),
                    ModoEnvio = table.Column<byte>(type: "tinyint", nullable: false),
                    FormatoImpresion = table.Column<byte>(type: "tinyint", nullable: false),
                    ConfiguracionCompleta = table.Column<bool>(type: "bit", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    CreadoEl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<int>(type: "int", nullable: true),
                    ModificadoEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Empresa", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Empresa_Cuenta_CuentaId",
                        column: x => x.CuentaId,
                        principalTable: "Cuenta",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Perfil",
                columns: table => new {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdPublico = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CuentaId = table.Column<int>(type: "int", nullable: false),
                    Nombre = table.Column<string>(type: "varchar(60)", unicode: false, maxLength: 60, nullable: false),
                    Descripcion = table.Column<string>(type: "varchar(200)", unicode: false, maxLength: 200, nullable: true),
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
                name: "PlanBeneficio",
                columns: table => new {
                    Id = table.Column<short>(type: "smallint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PlanId = table.Column<short>(type: "smallint", nullable: false),
                    Texto = table.Column<string>(type: "varchar(160)", unicode: false, maxLength: 160, nullable: false),
                    Orden = table.Column<short>(type: "smallint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlanBeneficio", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PlanBeneficio_Plan_PlanId",
                        column: x => x.PlanId,
                        principalTable: "Plan",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Suscripcion",
                columns: table => new {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CuentaId = table.Column<int>(type: "int", nullable: false),
                    PlanId = table.Column<short>(type: "smallint", nullable: false),
                    Estado = table.Column<byte>(type: "tinyint", nullable: false),
                    FechaInicio = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaFin = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FinPrueba = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LimitePruebaComprobantes = table.Column<int>(type: "int", nullable: true),
                    CreadoEl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<int>(type: "int", nullable: true),
                    ModificadoEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Suscripcion", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Suscripcion_Cuenta_CuentaId",
                        column: x => x.CuentaId,
                        principalTable: "Cuenta",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Suscripcion_Plan_PlanId",
                        column: x => x.PlanId,
                        principalTable: "Plan",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CodigoRecuperacionMfa",
                columns: table => new {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    HashCodigo = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    UsadoEl = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CodigoRecuperacionMfa", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CodigoRecuperacionMfa_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CodigoVerificacion",
                columns: table => new {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    Proposito = table.Column<byte>(type: "tinyint", nullable: false),
                    HashCodigo = table.Column<string>(type: "varchar(200)", unicode: false, maxLength: 200, nullable: false),
                    CreadoEl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Expira = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Intentos = table.Column<int>(type: "int", nullable: false),
                    ConsumidoEl = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CodigoVerificacion", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CodigoVerificacion_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CuentaUsuario",
                columns: table => new {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CuentaId = table.Column<int>(type: "int", nullable: false),
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    EsPropietario = table.Column<bool>(type: "bit", nullable: false),
                    CreadoEl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<int>(type: "int", nullable: true),
                    ModificadoEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CuentaUsuario", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CuentaUsuario_Cuenta_CuentaId",
                        column: x => x.CuentaId,
                        principalTable: "Cuenta",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CuentaUsuario_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DesafioMfa",
                columns: table => new {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdPublico = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    Expira = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Intentos = table.Column<int>(type: "int", nullable: false),
                    CodigoTelefonoEnviado = table.Column<bool>(type: "bit", nullable: false),
                    ConsumidoEl = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DesafioMfa", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DesafioMfa_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ApiKey",
                columns: table => new {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdPublico = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CuentaId = table.Column<int>(type: "int", nullable: false),
                    EmpresaId = table.Column<int>(type: "int", nullable: true),
                    Nombre = table.Column<string>(type: "varchar(80)", unicode: false, maxLength: 80, nullable: false),
                    Prefijo = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    HashClave = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false),
                    Ambiente = table.Column<byte>(type: "tinyint", nullable: false),
                    Expira = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UltimoUso = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Revocada = table.Column<bool>(type: "bit", nullable: false),
                    CreadoEl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<int>(type: "int", nullable: true),
                    ModificadoEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApiKey", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ApiKey_Cuenta_CuentaId",
                        column: x => x.CuentaId,
                        principalTable: "Cuenta",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ApiKey_Empresa_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "Empresa",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Cliente",
                columns: table => new {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdPublico = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpresaId = table.Column<int>(type: "int", nullable: false),
                    TipoDocumentoIdentidad = table.Column<string>(type: "char(1)", unicode: false, fixedLength: true, maxLength: 1, nullable: false),
                    NumeroDocumento = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    Nombre = table.Column<string>(type: "varchar(200)", unicode: false, maxLength: 200, nullable: false),
                    Direccion = table.Column<string>(type: "varchar(250)", unicode: false, maxLength: 250, nullable: true),
                    Correo = table.Column<string>(type: "varchar(254)", unicode: false, maxLength: 254, nullable: true),
                    Telefono = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    CreadoEl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<int>(type: "int", nullable: true),
                    ModificadoEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Cliente", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Cliente_Empresa_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "Empresa",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ComunicacionBaja",
                columns: table => new {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EmpresaId = table.Column<int>(type: "int", nullable: false),
                    Identificador = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    FechaReferencia = table.Column<DateOnly>(type: "date", nullable: false),
                    FechaGeneracion = table.Column<DateOnly>(type: "date", nullable: false),
                    Correlativo = table.Column<int>(type: "int", nullable: false),
                    Ticket = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: true),
                    Estado = table.Column<byte>(type: "tinyint", nullable: false),
                    SunatCodigo = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: true),
                    SunatMensaje = table.Column<string>(type: "varchar(1000)", unicode: false, maxLength: 1000, nullable: true),
                    RutaXml = table.Column<string>(type: "varchar(300)", unicode: false, maxLength: 300, nullable: true),
                    RutaCdr = table.Column<string>(type: "varchar(300)", unicode: false, maxLength: 300, nullable: true),
                    FechaEnvio = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaRespuesta = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IntentosConsulta = table.Column<int>(type: "int", nullable: false),
                    ProximoIntento = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreadoEl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<int>(type: "int", nullable: true),
                    ModificadoEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ComunicacionBaja", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ComunicacionBaja_Empresa_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "Empresa",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EmpresaCredencial",
                columns: table => new {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EmpresaId = table.Column<int>(type: "int", nullable: false),
                    UsuarioSol = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: true),
                    SecretoClaveSol = table.Column<string>(type: "varchar(150)", unicode: false, maxLength: 150, nullable: true),
                    SecretoCertificado = table.Column<string>(type: "varchar(150)", unicode: false, maxLength: 150, nullable: true),
                    CertificadoVence = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CertificadoTitular = table.Column<string>(type: "varchar(200)", unicode: false, maxLength: 200, nullable: true),
                    OseUrl = table.Column<string>(type: "varchar(300)", unicode: false, maxLength: 300, nullable: true),
                    CreadoEl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<int>(type: "int", nullable: true),
                    ModificadoEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmpresaCredencial", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EmpresaCredencial_Empresa_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "Empresa",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "GuiaRemision",
                columns: table => new {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdPublico = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpresaId = table.Column<int>(type: "int", nullable: false),
                    Tipo = table.Column<byte>(type: "tinyint", nullable: false),
                    Serie = table.Column<string>(type: "char(4)", unicode: false, fixedLength: true, maxLength: 4, nullable: false),
                    Numero = table.Column<int>(type: "int", nullable: false),
                    FechaEmision = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaInicioTraslado = table.Column<DateTime>(type: "datetime2", nullable: false),
                    MotivoTraslado = table.Column<string>(type: "char(2)", unicode: false, fixedLength: true, maxLength: 2, nullable: false),
                    DescripcionMotivo = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: true),
                    Observaciones = table.Column<string>(type: "varchar(250)", unicode: false, maxLength: 250, nullable: true),
                    VehiculoM1L = table.Column<bool>(type: "bit", nullable: false),
                    ModalidadTransporte = table.Column<string>(type: "char(2)", unicode: false, fixedLength: true, maxLength: 2, nullable: false),
                    DestinatarioTipoDocumento = table.Column<string>(type: "char(1)", unicode: false, fixedLength: true, maxLength: 1, nullable: false),
                    DestinatarioNumeroDocumento = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    DestinatarioNombre = table.Column<string>(type: "varchar(300)", unicode: false, maxLength: 300, nullable: false),
                    DireccionPartida = table.Column<string>(type: "varchar(500)", unicode: false, maxLength: 500, nullable: false),
                    UbigeoPartida = table.Column<string>(type: "char(6)", unicode: false, fixedLength: true, maxLength: 6, nullable: false),
                    DireccionLlegada = table.Column<string>(type: "varchar(500)", unicode: false, maxLength: 500, nullable: false),
                    UbigeoLlegada = table.Column<string>(type: "char(6)", unicode: false, fixedLength: true, maxLength: 6, nullable: false),
                    TransportistaRuc = table.Column<string>(type: "varchar(11)", unicode: false, maxLength: 11, nullable: true),
                    TransportistaRazonSocial = table.Column<string>(type: "varchar(300)", unicode: false, maxLength: 300, nullable: true),
                    TransportistaRegistroMtc = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: true),
                    ProveedorTipoDocumento = table.Column<string>(type: "char(1)", unicode: false, fixedLength: true, maxLength: 1, nullable: true),
                    ProveedorNumeroDocumento = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: true),
                    ProveedorNombre = table.Column<string>(type: "varchar(300)", unicode: false, maxLength: 300, nullable: true),
                    CompradorTipoDocumento = table.Column<string>(type: "char(1)", unicode: false, fixedLength: true, maxLength: 1, nullable: true),
                    CompradorNumeroDocumento = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: true),
                    CompradorNombre = table.Column<string>(type: "varchar(300)", unicode: false, maxLength: 300, nullable: true),
                    RemitenteTipoDocumento = table.Column<string>(type: "char(1)", unicode: false, fixedLength: true, maxLength: 1, nullable: true),
                    RemitenteNumeroDocumento = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: true),
                    RemitenteNombre = table.Column<string>(type: "varchar(300)", unicode: false, maxLength: 300, nullable: true),
                    PagadorFlete = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: true),
                    PagadorTipoDocumento = table.Column<string>(type: "char(1)", unicode: false, fixedLength: true, maxLength: 1, nullable: true),
                    PagadorNumeroDocumento = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: true),
                    PagadorNombre = table.Column<string>(type: "varchar(300)", unicode: false, maxLength: 300, nullable: true),
                    CodigoEstablecimientoPartida = table.Column<string>(type: "char(4)", unicode: false, fixedLength: true, maxLength: 4, nullable: true),
                    CodigoEstablecimientoLlegada = table.Column<string>(type: "char(4)", unicode: false, fixedLength: true, maxLength: 4, nullable: true),
                    VehiculoPlaca = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: true),
                    ConductorTipoDocumento = table.Column<string>(type: "char(1)", unicode: false, fixedLength: true, maxLength: 1, nullable: true),
                    ConductorNumeroDocumento = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: true),
                    ConductorNombres = table.Column<string>(type: "varchar(250)", unicode: false, maxLength: 250, nullable: true),
                    ConductorApellidos = table.Column<string>(type: "varchar(250)", unicode: false, maxLength: 250, nullable: true),
                    ConductorLicencia = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: true),
                    PesoBruto = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    UnidadPeso = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false),
                    Estado = table.Column<byte>(type: "tinyint", nullable: false),
                    CodigoHash = table.Column<string>(type: "varchar(200)", unicode: false, maxLength: 200, nullable: true),
                    RutaXml = table.Column<string>(type: "varchar(500)", unicode: false, maxLength: 500, nullable: true),
                    RutaCdr = table.Column<string>(type: "varchar(500)", unicode: false, maxLength: 500, nullable: true),
                    RutaPdf = table.Column<string>(type: "varchar(500)", unicode: false, maxLength: 500, nullable: true),
                    SunatCodigo = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: true),
                    SunatMensaje = table.Column<string>(type: "varchar(1000)", unicode: false, maxLength: 1000, nullable: true),
                    TicketSunat = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: true),
                    FechaEnvio = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaRespuesta = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IntentosEnvio = table.Column<int>(type: "int", nullable: false),
                    ProximoIntento = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ClaveIdempotencia = table.Column<string>(type: "varchar(80)", unicode: false, maxLength: 80, nullable: true),
                    EnlaceQr = table.Column<string>(type: "varchar(500)", unicode: false, maxLength: 500, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    CreadoEl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<int>(type: "int", nullable: true),
                    ModificadoEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GuiaRemision", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GuiaRemision_Empresa_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "Empresa",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Producto",
                columns: table => new {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdPublico = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpresaId = table.Column<int>(type: "int", nullable: false),
                    Codigo = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false),
                    Descripcion = table.Column<string>(type: "varchar(500)", unicode: false, maxLength: 500, nullable: false),
                    UnidadMedida = table.Column<string>(type: "varchar(3)", unicode: false, maxLength: 3, nullable: false),
                    PrecioUnitario = table.Column<decimal>(type: "decimal(18,10)", precision: 18, scale: 10, nullable: false),
                    Moneda = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false),
                    TipoAfectacionIgv = table.Column<string>(type: "char(2)", unicode: false, fixedLength: true, maxLength: 2, nullable: false),
                    AfectoIcbper = table.Column<bool>(type: "bit", nullable: false),
                    CodigoProductoSunat = table.Column<string>(type: "varchar(8)", unicode: false, maxLength: 8, nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    CreadoEl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<int>(type: "int", nullable: true),
                    ModificadoEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Producto", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Producto_Empresa_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "Empresa",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ResumenDiario",
                columns: table => new {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EmpresaId = table.Column<int>(type: "int", nullable: false),
                    Identificador = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    FechaReferencia = table.Column<DateOnly>(type: "date", nullable: false),
                    FechaGeneracion = table.Column<DateOnly>(type: "date", nullable: false),
                    Correlativo = table.Column<int>(type: "int", nullable: false),
                    Ticket = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: true),
                    Estado = table.Column<byte>(type: "tinyint", nullable: false),
                    SunatCodigo = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: true),
                    SunatMensaje = table.Column<string>(type: "varchar(1000)", unicode: false, maxLength: 1000, nullable: true),
                    RutaXml = table.Column<string>(type: "varchar(300)", unicode: false, maxLength: 300, nullable: true),
                    RutaCdr = table.Column<string>(type: "varchar(300)", unicode: false, maxLength: 300, nullable: true),
                    FechaEnvio = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaRespuesta = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IntentosConsulta = table.Column<int>(type: "int", nullable: false),
                    ProximoIntento = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreadoEl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<int>(type: "int", nullable: true),
                    ModificadoEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ResumenDiario", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ResumenDiario_Empresa_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "Empresa",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Serie",
                columns: table => new {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EmpresaId = table.Column<int>(type: "int", nullable: false),
                    TipoDocumento = table.Column<string>(type: "char(2)", unicode: false, fixedLength: true, maxLength: 2, nullable: false),
                    Codigo = table.Column<string>(type: "char(4)", unicode: false, fixedLength: true, maxLength: 4, nullable: false),
                    UltimoNumero = table.Column<int>(type: "int", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    CreadoEl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<int>(type: "int", nullable: true),
                    ModificadoEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Serie", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Serie_Empresa_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "Empresa",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TokenRefresco",
                columns: table => new {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    Sesion = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    HashToken = table.Column<string>(type: "char(64)", unicode: false, fixedLength: true, maxLength: 64, nullable: false),
                    Expira = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RevocadoEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    MotivoRevocacion = table.Column<byte>(type: "tinyint", nullable: true),
                    EmpresaId = table.Column<int>(type: "int", nullable: true),
                    Ip = table.Column<string>(type: "varchar(45)", unicode: false, maxLength: 45, nullable: true),
                    Navegador = table.Column<string>(type: "varchar(300)", unicode: false, maxLength: 300, nullable: true),
                    CreadoEl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<int>(type: "int", nullable: true),
                    ModificadoEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TokenRefresco", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TokenRefresco_Empresa_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "Empresa",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_TokenRefresco_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Webhook",
                columns: table => new {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdPublico = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpresaId = table.Column<int>(type: "int", nullable: false),
                    Url = table.Column<string>(type: "varchar(2048)", unicode: false, maxLength: 2048, nullable: false),
                    SecretoProtegido = table.Column<string>(type: "varchar(2000)", unicode: false, maxLength: 2000, nullable: false),
                    Eventos = table.Column<string>(type: "varchar(1000)", unicode: false, maxLength: 1000, nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    UltimaEntregaEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreadoEl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<int>(type: "int", nullable: true),
                    ModificadoEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Webhook", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Webhook_Empresa_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "Empresa",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EmpresaUsuario",
                columns: table => new {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EmpresaId = table.Column<int>(type: "int", nullable: false),
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    PerfilId = table.Column<int>(type: "int", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    BajaEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UltimoUso = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreadoEl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<int>(type: "int", nullable: true),
                    ModificadoEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmpresaUsuario", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EmpresaUsuario_Empresa_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "Empresa",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EmpresaUsuario_Perfil_PerfilId",
                        column: x => x.PerfilId,
                        principalTable: "Perfil",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EmpresaUsuario_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PerfilPermiso",
                columns: table => new {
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

            migrationBuilder.CreateTable(
                name: "Comprobante",
                columns: table => new {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdPublico = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpresaId = table.Column<int>(type: "int", nullable: false),
                    TipoDocumento = table.Column<string>(type: "char(2)", unicode: false, fixedLength: true, maxLength: 2, nullable: false),
                    Serie = table.Column<string>(type: "char(4)", unicode: false, fixedLength: true, maxLength: 4, nullable: false),
                    Numero = table.Column<int>(type: "int", nullable: false),
                    FechaEmision = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaVencimiento = table.Column<DateOnly>(type: "date", nullable: true),
                    Moneda = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false),
                    TipoCambio = table.Column<decimal>(type: "decimal(9,3)", precision: 9, scale: 3, nullable: true),
                    TipoOperacion = table.Column<string>(type: "char(4)", unicode: false, fixedLength: true, maxLength: 4, nullable: false),
                    ClienteId = table.Column<int>(type: "int", nullable: true),
                    ClienteTipoDocumento = table.Column<string>(type: "char(1)", unicode: false, fixedLength: true, maxLength: 1, nullable: false),
                    ClienteNumeroDocumento = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    ClienteNombre = table.Column<string>(type: "varchar(200)", unicode: false, maxLength: 200, nullable: false),
                    ClienteDireccion = table.Column<string>(type: "varchar(250)", unicode: false, maxLength: 250, nullable: true),
                    ClienteCorreo = table.Column<string>(type: "varchar(254)", unicode: false, maxLength: 254, nullable: true),
                    TotalGravado = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TotalExonerado = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TotalInafecto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TotalGratuito = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TotalExportacion = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    DescuentoGlobal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TotalDescuentos = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TotalIgv = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TotalIcbper = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TotalImpuestos = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    PorcentajeIgv = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    Total = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    MontoEnLetras = table.Column<string>(type: "varchar(300)", unicode: false, maxLength: 300, nullable: false),
                    FormaPago = table.Column<byte>(type: "tinyint", nullable: false),
                    Observaciones = table.Column<string>(type: "varchar(500)", unicode: false, maxLength: 500, nullable: true),
                    TotalPrecioVenta = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    EsAnticipo = table.Column<bool>(type: "bit", nullable: false),
                    TotalAnticipos = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    AnticiposGravado = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    AnticiposExonerado = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    AnticiposInafecto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    DetraccionCodigo = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: true),
                    DetraccionPorcentaje = table.Column<decimal>(type: "decimal(6,3)", precision: 6, scale: 3, nullable: true),
                    DetraccionMonto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    DetraccionCuenta = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: true),
                    DetraccionMedioPago = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: true),
                    PercepcionCodigo = table.Column<string>(type: "char(2)", unicode: false, fixedLength: true, maxLength: 2, nullable: true),
                    PercepcionPorcentaje = table.Column<decimal>(type: "decimal(6,3)", precision: 6, scale: 3, nullable: true),
                    PercepcionBase = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    PercepcionMonto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    PercepcionTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    RetencionPorcentaje = table.Column<decimal>(type: "decimal(6,3)", precision: 6, scale: 3, nullable: true),
                    RetencionBase = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    RetencionMonto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    DocumentoModificadoId = table.Column<long>(type: "bigint", nullable: true),
                    DocModificadoTipo = table.Column<string>(type: "char(2)", unicode: false, fixedLength: true, maxLength: 2, nullable: true),
                    DocModificadoSerie = table.Column<string>(type: "char(4)", unicode: false, fixedLength: true, maxLength: 4, nullable: true),
                    DocModificadoNumero = table.Column<int>(type: "int", nullable: true),
                    MotivoCodigo = table.Column<string>(type: "char(2)", unicode: false, fixedLength: true, maxLength: 2, nullable: true),
                    MotivoDescripcion = table.Column<string>(type: "varchar(500)", unicode: false, maxLength: 500, nullable: true),
                    Estado = table.Column<byte>(type: "tinyint", nullable: false),
                    CodigoHash = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: true),
                    RutaXml = table.Column<string>(type: "varchar(300)", unicode: false, maxLength: 300, nullable: true),
                    RutaCdr = table.Column<string>(type: "varchar(300)", unicode: false, maxLength: 300, nullable: true),
                    RutaPdf = table.Column<string>(type: "varchar(300)", unicode: false, maxLength: 300, nullable: true),
                    SunatCodigo = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: true),
                    SunatMensaje = table.Column<string>(type: "varchar(1000)", unicode: false, maxLength: 1000, nullable: true),
                    SunatObservaciones = table.Column<string>(type: "varchar(max)", unicode: false, nullable: true),
                    FechaEnvio = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaRespuesta = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IntentosEnvio = table.Column<int>(type: "int", nullable: false),
                    ProximoIntento = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Origen = table.Column<byte>(type: "tinyint", nullable: false),
                    ApiKeyId = table.Column<int>(type: "int", nullable: true),
                    ClaveIdempotencia = table.Column<string>(type: "varchar(80)", unicode: false, maxLength: 80, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    CreadoEl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<int>(type: "int", nullable: true),
                    ModificadoEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Comprobante", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Comprobante_ApiKey_ApiKeyId",
                        column: x => x.ApiKeyId,
                        principalTable: "ApiKey",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Comprobante_Cliente_ClienteId",
                        column: x => x.ClienteId,
                        principalTable: "Cliente",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Comprobante_Comprobante_DocumentoModificadoId",
                        column: x => x.DocumentoModificadoId,
                        principalTable: "Comprobante",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Comprobante_Empresa_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "Empresa",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "GuiaRemisionDocumento",
                columns: table => new {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    GuiaRemisionId = table.Column<long>(type: "bigint", nullable: false),
                    EmpresaId = table.Column<int>(type: "int", nullable: false),
                    Orden = table.Column<short>(type: "smallint", nullable: false),
                    TipoDocumento = table.Column<string>(type: "char(2)", unicode: false, fixedLength: true, maxLength: 2, nullable: false),
                    Numero = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false),
                    RucEmisor = table.Column<string>(type: "char(11)", unicode: false, fixedLength: true, maxLength: 11, nullable: true),
                    CreadoEl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<int>(type: "int", nullable: true),
                    ModificadoEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GuiaRemisionDocumento", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GuiaRemisionDocumento_GuiaRemision_GuiaRemisionId",
                        column: x => x.GuiaRemisionId,
                        principalTable: "GuiaRemision",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "GuiaRemisionItem",
                columns: table => new {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    GuiaRemisionId = table.Column<long>(type: "bigint", nullable: false),
                    EmpresaId = table.Column<int>(type: "int", nullable: false),
                    Orden = table.Column<short>(type: "smallint", nullable: false),
                    Codigo = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: true),
                    Descripcion = table.Column<string>(type: "varchar(500)", unicode: false, maxLength: 500, nullable: false),
                    UnidadMedida = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false),
                    Cantidad = table.Column<decimal>(type: "decimal(18,10)", precision: 18, scale: 10, nullable: false),
                    CreadoEl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<int>(type: "int", nullable: true),
                    ModificadoEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GuiaRemisionItem", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GuiaRemisionItem_GuiaRemision_GuiaRemisionId",
                        column: x => x.GuiaRemisionId,
                        principalTable: "GuiaRemision",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "WebhookEntrega",
                columns: table => new {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdPublico = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpresaId = table.Column<int>(type: "int", nullable: false),
                    WebhookId = table.Column<long>(type: "bigint", nullable: false),
                    Evento = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false),
                    IdEvento = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false),
                    Carga = table.Column<string>(type: "varchar(max)", unicode: false, maxLength: 16000, nullable: false),
                    Estado = table.Column<byte>(type: "tinyint", nullable: false),
                    Intentos = table.Column<int>(type: "int", nullable: false),
                    ProximoIntento = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EntregadaEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CodigoRespuesta = table.Column<int>(type: "int", nullable: true),
                    Respuesta = table.Column<string>(type: "varchar(2000)", unicode: false, maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WebhookEntrega", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WebhookEntrega_Webhook_WebhookId",
                        column: x => x.WebhookId,
                        principalTable: "Webhook",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ComprobanteAnticipo",
                columns: table => new {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ComprobanteId = table.Column<long>(type: "bigint", nullable: false),
                    EmpresaId = table.Column<int>(type: "int", nullable: false),
                    AnticipoId = table.Column<long>(type: "bigint", nullable: false),
                    Orden = table.Column<int>(type: "int", nullable: false),
                    TipoDocumento = table.Column<string>(type: "char(2)", unicode: false, fixedLength: true, maxLength: 2, nullable: false),
                    SerieNumero = table.Column<string>(type: "varchar(13)", unicode: false, maxLength: 13, nullable: false),
                    FechaPago = table.Column<DateOnly>(type: "date", nullable: false),
                    Total = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Gravado = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Exonerado = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Inafecto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CreadoEl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<int>(type: "int", nullable: true),
                    ModificadoEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ComprobanteAnticipo", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ComprobanteAnticipo_Comprobante_AnticipoId",
                        column: x => x.AnticipoId,
                        principalTable: "Comprobante",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ComprobanteAnticipo_Comprobante_ComprobanteId",
                        column: x => x.ComprobanteId,
                        principalTable: "Comprobante",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ComprobanteCuota",
                columns: table => new {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EmpresaId = table.Column<int>(type: "int", nullable: false),
                    ComprobanteId = table.Column<long>(type: "bigint", nullable: false),
                    Numero = table.Column<int>(type: "int", nullable: false),
                    Monto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    FechaVencimiento = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ComprobanteCuota", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ComprobanteCuota_Comprobante_ComprobanteId",
                        column: x => x.ComprobanteId,
                        principalTable: "Comprobante",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ComprobanteItem",
                columns: table => new {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EmpresaId = table.Column<int>(type: "int", nullable: false),
                    ComprobanteId = table.Column<long>(type: "bigint", nullable: false),
                    Orden = table.Column<int>(type: "int", nullable: false),
                    ProductoId = table.Column<int>(type: "int", nullable: true),
                    Codigo = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: true),
                    Descripcion = table.Column<string>(type: "varchar(500)", unicode: false, maxLength: 500, nullable: false),
                    UnidadMedida = table.Column<string>(type: "varchar(3)", unicode: false, maxLength: 3, nullable: false),
                    CodigoProductoSunat = table.Column<string>(type: "varchar(8)", unicode: false, maxLength: 8, nullable: true),
                    Cantidad = table.Column<decimal>(type: "decimal(18,10)", precision: 18, scale: 10, nullable: false),
                    ValorUnitario = table.Column<decimal>(type: "decimal(18,10)", precision: 18, scale: 10, nullable: false),
                    PrecioUnitario = table.Column<decimal>(type: "decimal(18,10)", precision: 18, scale: 10, nullable: false),
                    TipoAfectacionIgv = table.Column<string>(type: "char(2)", unicode: false, fixedLength: true, maxLength: 2, nullable: false),
                    PorcentajeIgv = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    Descuento = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ValorVenta = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Igv = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Icbper = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Total = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ComprobanteItem", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ComprobanteItem_Comprobante_ComprobanteId",
                        column: x => x.ComprobanteId,
                        principalTable: "Comprobante",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ComprobanteItem_Producto_ProductoId",
                        column: x => x.ProductoId,
                        principalTable: "Producto",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ComunicacionBajaDetalle",
                columns: table => new {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EmpresaId = table.Column<int>(type: "int", nullable: false),
                    ComunicacionBajaId = table.Column<long>(type: "bigint", nullable: false),
                    ComprobanteId = table.Column<long>(type: "bigint", nullable: false),
                    Motivo = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ComunicacionBajaDetalle", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ComunicacionBajaDetalle_Comprobante_ComprobanteId",
                        column: x => x.ComprobanteId,
                        principalTable: "Comprobante",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ComunicacionBajaDetalle_ComunicacionBaja_ComunicacionBajaId",
                        column: x => x.ComunicacionBajaId,
                        principalTable: "ComunicacionBaja",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EnlaceCompartirComprobante",
                columns: table => new {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EmpresaId = table.Column<int>(type: "int", nullable: false),
                    ComprobanteId = table.Column<long>(type: "bigint", nullable: false),
                    HashToken = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    ExpiraEl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RevocadoEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RevocadoPor = table.Column<int>(type: "int", nullable: true),
                    UltimoAccesoEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Accesos = table.Column<int>(type: "int", nullable: false),
                    CreadoEl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<int>(type: "int", nullable: true),
                    ModificadoEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EnlaceCompartirComprobante", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EnlaceCompartirComprobante_Comprobante_ComprobanteId",
                        column: x => x.ComprobanteId,
                        principalTable: "Comprobante",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EnvioSunat",
                columns: table => new {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EmpresaId = table.Column<int>(type: "int", nullable: false),
                    ComprobanteId = table.Column<long>(type: "bigint", nullable: true),
                    ResumenDiarioId = table.Column<long>(type: "bigint", nullable: true),
                    ComunicacionBajaId = table.Column<long>(type: "bigint", nullable: true),
                    Operacion = table.Column<byte>(type: "tinyint", nullable: false),
                    Fecha = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Exitoso = table.Column<bool>(type: "bit", nullable: false),
                    Codigo = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: true),
                    Mensaje = table.Column<string>(type: "varchar(1000)", unicode: false, maxLength: 1000, nullable: true),
                    DuracionMs = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EnvioSunat", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EnvioSunat_Comprobante_ComprobanteId",
                        column: x => x.ComprobanteId,
                        principalTable: "Comprobante",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_EnvioSunat_ComunicacionBaja_ComunicacionBajaId",
                        column: x => x.ComunicacionBajaId,
                        principalTable: "ComunicacionBaja",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_EnvioSunat_ResumenDiario_ResumenDiarioId",
                        column: x => x.ResumenDiarioId,
                        principalTable: "ResumenDiario",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ResumenDiarioDetalle",
                columns: table => new {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EmpresaId = table.Column<int>(type: "int", nullable: false),
                    ResumenDiarioId = table.Column<long>(type: "bigint", nullable: false),
                    ComprobanteId = table.Column<long>(type: "bigint", nullable: false),
                    Condicion = table.Column<byte>(type: "tinyint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ResumenDiarioDetalle", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ResumenDiarioDetalle_Comprobante_ComprobanteId",
                        column: x => x.ComprobanteId,
                        principalTable: "Comprobante",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ResumenDiarioDetalle_ResumenDiario_ResumenDiarioId",
                        column: x => x.ResumenDiarioId,
                        principalTable: "ResumenDiario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "Plan",
                columns: new[] { "Id", "Activo", "Codigo", "CreadoEl", "CreadoPor", "Descripcion", "MaxComprobantesMes", "MaxEmpresas", "MaxUsuarios", "ModificadoEl", "ModificadoPor", "Nombre", "Orden", "PermiteApi", "PrecioAnual", "PrecioMensual", "Recomendado" },
                values: new object[,]
                {
                    { (short)1, true, "PRUEBA", new DateTime(2026, 11, 16, 0, 0, 0, 0, DateTimeKind.Utc), null, "Conoce el panel con hasta tres empresas antes de elegir un plan.", 100, 3, 2, null, null, "Período de prueba", (short)1, false, 0m, 0m, false },
                    { (short)2, true, "BASICO", new DateTime(2026, 11, 17, 0, 0, 0, 0, DateTimeKind.Utc), null, "Para un negocio que emite desde el panel.", 1000, 1, 2, null, null, "Básico", (short)2, false, 390m, 39m, false },
                    { (short)3, true, "PRO", new DateTime(2026, 11, 17, 0, 0, 0, 0, DateTimeKind.Utc), null, "Para integrar la facturación a tu propio sistema.", 1500, 1, 5, null, null, "Pro API", (short)3, true, 590m, 59m, true },
                    { (short)4, true, "MULTI", new DateTime(2026, 11, 17, 0, 0, 0, 0, DateTimeKind.Utc), null, "Para estudios contables y equipos con varias empresas.", 5000, 5, 15, null, null, "Multiempresa", (short)4, true, 1490m, 149m, false }
                });

            migrationBuilder.InsertData(
                table: "PlanBeneficio",
                columns: new[] { "Id", "Orden", "PlanId", "Texto" },
                values: new object[,]
                {
                    { (short)1, (short)1, (short)1, "30 días para conocer el sistema" },
                    { (short)2, (short)2, (short)1, "Hasta 3 empresas, 2 usuarios y 100 comprobantes" },
                    { (short)3, (short)3, (short)1, "Todas las pantallas del panel" },
                    { (short)4, (short)1, (short)2, "1 empresa y 1,000 comprobantes por mes" },
                    { (short)5, (short)2, (short)2, "Facturas, boletas y notas electrónicas" },
                    { (short)6, (short)3, (short)2, "PDF, XML, CDR, clientes y reportes" },
                    { (short)7, (short)1, (short)3, "1 empresa y 1,500 comprobantes por mes" },
                    { (short)8, (short)2, (short)3, "API pública para integrar tu sistema" },
                    { (short)9, (short)3, (short)3, "Hasta 5 usuarios" },
                    { (short)10, (short)1, (short)4, "Hasta 5 empresas y 5,000 comprobantes" },
                    { (short)11, (short)2, (short)4, "Panel central para estudios contables" },
                    { (short)12, (short)3, (short)4, "API pública y hasta 15 usuarios" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_ApiKey_CuentaId",
                table: "ApiKey",
                column: "CuentaId");

            migrationBuilder.CreateIndex(
                name: "IX_ApiKey_EmpresaId",
                table: "ApiKey",
                column: "EmpresaId");

            migrationBuilder.CreateIndex(
                name: "IX_ApiKey_HashClave",
                table: "ApiKey",
                column: "HashClave",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ApiKey_IdPublico",
                table: "ApiKey",
                column: "IdPublico",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Auditoria_CuentaId_Fecha",
                table: "Auditoria",
                columns: new[] { "CuentaId", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_Auditoria_EmpresaId_Fecha",
                table: "Auditoria",
                columns: new[] { "EmpresaId", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_Catalogo_Numero",
                table: "Catalogo",
                column: "Numero",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CatalogoItem_CatalogoId_Codigo",
                table: "CatalogoItem",
                columns: new[] { "CatalogoId", "Codigo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Cliente_EmpresaId_TipoDocumentoIdentidad_NumeroDocumento",
                table: "Cliente",
                columns: new[] { "EmpresaId", "TipoDocumentoIdentidad", "NumeroDocumento" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Cliente_IdPublico",
                table: "Cliente",
                column: "IdPublico",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CodigoRecuperacionMfa_HashCodigo",
                table: "CodigoRecuperacionMfa",
                column: "HashCodigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CodigoRecuperacionMfa_UsuarioId",
                table: "CodigoRecuperacionMfa",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_CodigoVerificacion_UsuarioId_Proposito_Expira",
                table: "CodigoVerificacion",
                columns: new[] { "UsuarioId", "Proposito", "Expira" });

            migrationBuilder.CreateIndex(
                name: "IX_Comprobante_ApiKeyId",
                table: "Comprobante",
                column: "ApiKeyId");

            migrationBuilder.CreateIndex(
                name: "IX_Comprobante_ClienteId",
                table: "Comprobante",
                column: "ClienteId");

            migrationBuilder.CreateIndex(
                name: "IX_Comprobante_DocumentoModificadoId",
                table: "Comprobante",
                column: "DocumentoModificadoId");

            migrationBuilder.CreateIndex(
                name: "IX_Comprobante_EmpresaId_ClaveIdempotencia",
                table: "Comprobante",
                columns: new[] { "EmpresaId", "ClaveIdempotencia" },
                unique: true,
                filter: "[ClaveIdempotencia] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Comprobante_EmpresaId_Estado",
                table: "Comprobante",
                columns: new[] { "EmpresaId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_Comprobante_EmpresaId_FechaEmision",
                table: "Comprobante",
                columns: new[] { "EmpresaId", "FechaEmision" });

            migrationBuilder.CreateIndex(
                name: "IX_Comprobante_EmpresaId_TipoDocumento_Serie_Numero",
                table: "Comprobante",
                columns: new[] { "EmpresaId", "TipoDocumento", "Serie", "Numero" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Comprobante_Estado_ProximoIntento",
                table: "Comprobante",
                columns: new[] { "Estado", "ProximoIntento" });

            migrationBuilder.CreateIndex(
                name: "IX_Comprobante_IdPublico",
                table: "Comprobante",
                column: "IdPublico",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ComprobanteAnticipo_AnticipoId",
                table: "ComprobanteAnticipo",
                column: "AnticipoId");

            migrationBuilder.CreateIndex(
                name: "IX_ComprobanteAnticipo_ComprobanteId_Orden",
                table: "ComprobanteAnticipo",
                columns: new[] { "ComprobanteId", "Orden" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ComprobanteCuota_ComprobanteId_Numero",
                table: "ComprobanteCuota",
                columns: new[] { "ComprobanteId", "Numero" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ComprobanteItem_ComprobanteId_Orden",
                table: "ComprobanteItem",
                columns: new[] { "ComprobanteId", "Orden" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ComprobanteItem_ProductoId",
                table: "ComprobanteItem",
                column: "ProductoId");

            migrationBuilder.CreateIndex(
                name: "IX_ComunicacionBaja_EmpresaId_Identificador",
                table: "ComunicacionBaja",
                columns: new[] { "EmpresaId", "Identificador" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ComunicacionBaja_Estado_ProximoIntento",
                table: "ComunicacionBaja",
                columns: new[] { "Estado", "ProximoIntento" });

            migrationBuilder.CreateIndex(
                name: "IX_ComunicacionBajaDetalle_ComprobanteId",
                table: "ComunicacionBajaDetalle",
                column: "ComprobanteId");

            migrationBuilder.CreateIndex(
                name: "IX_ComunicacionBajaDetalle_ComunicacionBajaId_ComprobanteId",
                table: "ComunicacionBajaDetalle",
                columns: new[] { "ComunicacionBajaId", "ComprobanteId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Cuenta_IdPublico",
                table: "Cuenta",
                column: "IdPublico",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CuentaUsuario_CuentaId_UsuarioId",
                table: "CuentaUsuario",
                columns: new[] { "CuentaId", "UsuarioId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CuentaUsuario_UsuarioId",
                table: "CuentaUsuario",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_DesafioMfa_IdPublico",
                table: "DesafioMfa",
                column: "IdPublico",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DesafioMfa_UsuarioId_Expira",
                table: "DesafioMfa",
                columns: new[] { "UsuarioId", "Expira" });

            migrationBuilder.CreateIndex(
                name: "IX_Empresa_CuentaId_Ruc",
                table: "Empresa",
                columns: new[] { "CuentaId", "Ruc" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Empresa_IdPublico",
                table: "Empresa",
                column: "IdPublico",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EmpresaCredencial_EmpresaId",
                table: "EmpresaCredencial",
                column: "EmpresaId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EmpresaUsuario_EmpresaId_UsuarioId",
                table: "EmpresaUsuario",
                columns: new[] { "EmpresaId", "UsuarioId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EmpresaUsuario_PerfilId",
                table: "EmpresaUsuario",
                column: "PerfilId");

            migrationBuilder.CreateIndex(
                name: "IX_EmpresaUsuario_UsuarioId",
                table: "EmpresaUsuario",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_EnlaceCompartirComprobante_ComprobanteId",
                table: "EnlaceCompartirComprobante",
                column: "ComprobanteId");

            migrationBuilder.CreateIndex(
                name: "IX_EnlaceCompartirComprobante_EmpresaId_ComprobanteId_ExpiraEl",
                table: "EnlaceCompartirComprobante",
                columns: new[] { "EmpresaId", "ComprobanteId", "ExpiraEl" });

            migrationBuilder.CreateIndex(
                name: "IX_EnlaceCompartirComprobante_HashToken",
                table: "EnlaceCompartirComprobante",
                column: "HashToken",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EnvioSunat_ComprobanteId",
                table: "EnvioSunat",
                column: "ComprobanteId");

            migrationBuilder.CreateIndex(
                name: "IX_EnvioSunat_ComunicacionBajaId",
                table: "EnvioSunat",
                column: "ComunicacionBajaId");

            migrationBuilder.CreateIndex(
                name: "IX_EnvioSunat_EmpresaId_Fecha",
                table: "EnvioSunat",
                columns: new[] { "EmpresaId", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_EnvioSunat_ResumenDiarioId",
                table: "EnvioSunat",
                column: "ResumenDiarioId");

            migrationBuilder.CreateIndex(
                name: "IX_GuiaRemision_EmpresaId_ClaveIdempotencia",
                table: "GuiaRemision",
                columns: new[] { "EmpresaId", "ClaveIdempotencia" },
                unique: true,
                filter: "[ClaveIdempotencia] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_GuiaRemision_EmpresaId_Tipo_Serie_Numero",
                table: "GuiaRemision",
                columns: new[] { "EmpresaId", "Tipo", "Serie", "Numero" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GuiaRemision_IdPublico",
                table: "GuiaRemision",
                column: "IdPublico",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GuiaRemisionDocumento_EmpresaId_GuiaRemisionId_Orden",
                table: "GuiaRemisionDocumento",
                columns: new[] { "EmpresaId", "GuiaRemisionId", "Orden" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GuiaRemisionDocumento_GuiaRemisionId",
                table: "GuiaRemisionDocumento",
                column: "GuiaRemisionId");

            migrationBuilder.CreateIndex(
                name: "IX_GuiaRemisionItem_EmpresaId_GuiaRemisionId_Orden",
                table: "GuiaRemisionItem",
                columns: new[] { "EmpresaId", "GuiaRemisionId", "Orden" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GuiaRemisionItem_GuiaRemisionId",
                table: "GuiaRemisionItem",
                column: "GuiaRemisionId");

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

            migrationBuilder.CreateIndex(
                name: "IX_Plan_Codigo",
                table: "Plan",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PlanBeneficio_PlanId",
                table: "PlanBeneficio",
                column: "PlanId");

            migrationBuilder.CreateIndex(
                name: "IX_Producto_EmpresaId_Codigo",
                table: "Producto",
                columns: new[] { "EmpresaId", "Codigo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Producto_IdPublico",
                table: "Producto",
                column: "IdPublico",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductoSunat_Codigo",
                table: "ProductoSunat",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ResumenDiario_EmpresaId_Identificador",
                table: "ResumenDiario",
                columns: new[] { "EmpresaId", "Identificador" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ResumenDiario_Estado_ProximoIntento",
                table: "ResumenDiario",
                columns: new[] { "Estado", "ProximoIntento" });

            migrationBuilder.CreateIndex(
                name: "IX_ResumenDiarioDetalle_ComprobanteId",
                table: "ResumenDiarioDetalle",
                column: "ComprobanteId");

            migrationBuilder.CreateIndex(
                name: "IX_ResumenDiarioDetalle_ResumenDiarioId_ComprobanteId",
                table: "ResumenDiarioDetalle",
                columns: new[] { "ResumenDiarioId", "ComprobanteId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Serie_EmpresaId_TipoDocumento_Codigo",
                table: "Serie",
                columns: new[] { "EmpresaId", "TipoDocumento", "Codigo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Suscripcion_CuentaId_Estado",
                table: "Suscripcion",
                columns: new[] { "CuentaId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_Suscripcion_PlanId",
                table: "Suscripcion",
                column: "PlanId");

            migrationBuilder.CreateIndex(
                name: "IX_TokenRefresco_EmpresaId",
                table: "TokenRefresco",
                column: "EmpresaId");

            migrationBuilder.CreateIndex(
                name: "IX_TokenRefresco_HashToken",
                table: "TokenRefresco",
                column: "HashToken",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TokenRefresco_Sesion_RevocadoEl",
                table: "TokenRefresco",
                columns: new[] { "Sesion", "RevocadoEl" });

            migrationBuilder.CreateIndex(
                name: "IX_TokenRefresco_UsuarioId_RevocadoEl",
                table: "TokenRefresco",
                columns: new[] { "UsuarioId", "RevocadoEl" });

            migrationBuilder.CreateIndex(
                name: "IX_Usuario_Correo",
                table: "Usuario",
                column: "Correo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Usuario_HashTokenConfirmacionCorreo",
                table: "Usuario",
                column: "HashTokenConfirmacionCorreo",
                unique: true,
                filter: "[HashTokenConfirmacionCorreo] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Usuario_HashTokenRecuperacionClave",
                table: "Usuario",
                column: "HashTokenRecuperacionClave",
                unique: true,
                filter: "[HashTokenRecuperacionClave] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Usuario_IdPublico",
                table: "Usuario",
                column: "IdPublico",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Webhook_EmpresaId_Activo",
                table: "Webhook",
                columns: new[] { "EmpresaId", "Activo" });

            migrationBuilder.CreateIndex(
                name: "IX_Webhook_IdPublico",
                table: "Webhook",
                column: "IdPublico",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WebhookEntrega_Estado_ProximoIntento",
                table: "WebhookEntrega",
                columns: new[] { "Estado", "ProximoIntento" });

            migrationBuilder.CreateIndex(
                name: "IX_WebhookEntrega_IdPublico",
                table: "WebhookEntrega",
                column: "IdPublico",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WebhookEntrega_WebhookId_IdEvento",
                table: "WebhookEntrega",
                columns: new[] { "WebhookId", "IdEvento" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Auditoria");

            migrationBuilder.DropTable(
                name: "CatalogoItem");

            migrationBuilder.DropTable(
                name: "CodigoRecuperacionMfa");

            migrationBuilder.DropTable(
                name: "CodigoVerificacion");

            migrationBuilder.DropTable(
                name: "ComprobanteAnticipo");

            migrationBuilder.DropTable(
                name: "ComprobanteCuota");

            migrationBuilder.DropTable(
                name: "ComprobanteItem");

            migrationBuilder.DropTable(
                name: "ComunicacionBajaDetalle");

            migrationBuilder.DropTable(
                name: "CuentaUsuario");

            migrationBuilder.DropTable(
                name: "DesafioMfa");

            migrationBuilder.DropTable(
                name: "EmpresaCredencial");

            migrationBuilder.DropTable(
                name: "EmpresaUsuario");

            migrationBuilder.DropTable(
                name: "EnlaceCompartirComprobante");

            migrationBuilder.DropTable(
                name: "EnvioSunat");

            migrationBuilder.DropTable(
                name: "GuiaRemisionDocumento");

            migrationBuilder.DropTable(
                name: "GuiaRemisionItem");

            migrationBuilder.DropTable(
                name: "PerfilPermiso");

            migrationBuilder.DropTable(
                name: "PlanBeneficio");

            migrationBuilder.DropTable(
                name: "ProductoSunat");

            migrationBuilder.DropTable(
                name: "ResumenDiarioDetalle");

            migrationBuilder.DropTable(
                name: "Serie");

            migrationBuilder.DropTable(
                name: "Suscripcion");

            migrationBuilder.DropTable(
                name: "TokenRefresco");

            migrationBuilder.DropTable(
                name: "Ubigeo");

            migrationBuilder.DropTable(
                name: "WebhookEntrega");

            migrationBuilder.DropTable(
                name: "Catalogo");

            migrationBuilder.DropTable(
                name: "Producto");

            migrationBuilder.DropTable(
                name: "ComunicacionBaja");

            migrationBuilder.DropTable(
                name: "GuiaRemision");

            migrationBuilder.DropTable(
                name: "Perfil");

            migrationBuilder.DropTable(
                name: "Comprobante");

            migrationBuilder.DropTable(
                name: "ResumenDiario");

            migrationBuilder.DropTable(
                name: "Plan");

            migrationBuilder.DropTable(
                name: "Usuario");

            migrationBuilder.DropTable(
                name: "Webhook");

            migrationBuilder.DropTable(
                name: "ApiKey");

            migrationBuilder.DropTable(
                name: "Cliente");

            migrationBuilder.DropTable(
                name: "Empresa");

            migrationBuilder.DropTable(
                name: "Cuenta");
        }
    }
}