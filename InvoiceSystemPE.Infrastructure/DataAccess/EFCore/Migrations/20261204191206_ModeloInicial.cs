using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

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
                columns: table => new
                {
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
                    Fecha = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Resultado = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false, defaultValue: "exito"),
                    Correlacion = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Auditoria", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Catalogo",
                columns: table => new
                {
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
                columns: table => new
                {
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
                name: "EntidadFinanciera",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdPublico = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Codigo = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: false),
                    Nombre = table.Column<string>(type: "varchar(150)", unicode: false, maxLength: 150, nullable: false),
                    Activa = table.Column<bool>(type: "bit", nullable: false),
                    CreadoEl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<int>(type: "int", nullable: true),
                    ModificadoEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EntidadFinanciera", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "EventoTecnico",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Fecha = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Origen = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    Tipo = table.Column<string>(type: "varchar(40)", unicode: false, maxLength: 40, nullable: false),
                    Ruta = table.Column<string>(type: "varchar(200)", unicode: false, maxLength: 200, nullable: true),
                    Metodo = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: true),
                    Codigo = table.Column<int>(type: "int", nullable: true),
                    DuracionMs = table.Column<int>(type: "int", nullable: true),
                    Mensaje = table.Column<string>(type: "varchar(500)", unicode: false, maxLength: 500, nullable: true),
                    Detalle = table.Column<string>(type: "varchar(4000)", unicode: false, maxLength: 4000, nullable: true),
                    Correlacion = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: true),
                    UsuarioIdPublico = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    EmpresaIdPublico = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EventoTecnico", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Plan",
                columns: table => new
                {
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
                columns: table => new
                {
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
                name: "Secreto",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nombre = table.Column<string>(type: "varchar(150)", unicode: false, maxLength: 150, nullable: false),
                    ValorCifrado = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                    CreadoEl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<int>(type: "int", nullable: true),
                    ModificadoEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Secreto", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Ubigeo",
                columns: table => new
                {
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
                columns: table => new
                {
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
                    ClaveCambiadaEl = table.Column<DateTime>(type: "datetime2", nullable: true),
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
                columns: table => new
                {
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
                columns: table => new
                {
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
                columns: table => new
                {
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
                name: "SolicitudPlanPersonalizado",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdPublico = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CuentaId = table.Column<int>(type: "int", nullable: false),
                    ClaveIdempotencia = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SolicitadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Empresas = table.Column<int>(type: "int", nullable: false),
                    Usuarios = table.Column<int>(type: "int", nullable: false),
                    ComprobantesMensuales = table.Column<int>(type: "int", nullable: false),
                    RequiereApi = table.Column<bool>(type: "bit", nullable: false),
                    Detalle = table.Column<string>(type: "varchar(1000)", unicode: false, maxLength: 1000, nullable: true),
                    SolicitadoEl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RetiradaEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RetiradaPor = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CerradaEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CerradaPor = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    MotivoCierre = table.Column<string>(type: "varchar(500)", unicode: false, maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SolicitudPlanPersonalizado", x => x.Id);
                    table.CheckConstraint("CK_SolicitudPlanPersonalizado_Cantidades", "[Empresas] > 0 AND [Usuarios] > 0 AND [ComprobantesMensuales] > 0");
                    table.ForeignKey(
                        name: "FK_SolicitudPlanPersonalizado_Cuenta_CuentaId",
                        column: x => x.CuentaId,
                        principalTable: "Cuenta",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TarjetaPago",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdPublico = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CuentaId = table.Column<int>(type: "int", nullable: false),
                    ClaveIdempotencia = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AceptadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AceptadoEl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    VersionCondiciones = table.Column<string>(type: "varchar(40)", unicode: false, maxLength: 40, nullable: false),
                    TextoCondicionesUtf8 = table.Column<byte[]>(type: "varbinary(max)", nullable: true),
                    HuellaCondiciones = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: true),
                    UrlCondiciones = table.Column<string>(type: "varchar(2048)", unicode: false, maxLength: 2048, nullable: true),
                    Estado = table.Column<byte>(type: "tinyint", nullable: false),
                    ClienteProtegido = table.Column<string>(type: "varchar(1024)", unicode: false, maxLength: 1024, nullable: true),
                    TarjetaProtegida = table.Column<string>(type: "varchar(1024)", unicode: false, maxLength: 1024, nullable: true),
                    Marca = table.Column<string>(type: "varchar(40)", unicode: false, maxLength: 40, nullable: true),
                    UltimosCuatro = table.Column<string>(type: "varchar(4)", unicode: false, maxLength: 4, nullable: true),
                    RetiradaEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EliminacionSolicitadaEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EliminacionConfirmadaEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreadoEl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<int>(type: "int", nullable: true),
                    ModificadoEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TarjetaPago", x => x.Id);
                    table.CheckConstraint("CK_TarjetaPago_Activa", "[Estado] <> 2 OR ([ClienteProtegido] IS NOT NULL AND [TarjetaProtegida] IS NOT NULL AND [Marca] IS NOT NULL AND [UltimosCuatro] IS NOT NULL AND LEN([UltimosCuatro]) = 4 AND [UltimosCuatro] NOT LIKE '%[^0-9]%')");
                    table.CheckConstraint("CK_TarjetaPago_Estado", "[Estado] IN (1, 2, 3, 4)");
                    table.ForeignKey(
                        name: "FK_TarjetaPago_Cuenta_CuentaId",
                        column: x => x.CuentaId,
                        principalTable: "Cuenta",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DestinoTransferencia",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdPublico = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EntidadFinancieraId = table.Column<int>(type: "int", nullable: false),
                    Entidad = table.Column<string>(type: "varchar(150)", unicode: false, maxLength: 150, nullable: false),
                    Titular = table.Column<string>(type: "varchar(200)", unicode: false, maxLength: 200, nullable: false),
                    Moneda = table.Column<string>(type: "varchar(3)", unicode: false, maxLength: 3, nullable: false),
                    NumeroCuenta = table.Column<string>(type: "varchar(34)", unicode: false, maxLength: 34, nullable: false),
                    Cci = table.Column<string>(type: "varchar(34)", unicode: false, maxLength: 34, nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    CreadoEl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<int>(type: "int", nullable: true),
                    ModificadoEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DestinoTransferencia", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DestinoTransferencia_EntidadFinanciera_EntidadFinancieraId",
                        column: x => x.EntidadFinancieraId,
                        principalTable: "EntidadFinanciera",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CuponPromocional",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdPublico = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Codigo = table.Column<string>(type: "varchar(40)", unicode: false, maxLength: 40, nullable: false),
                    Porcentaje = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    VigenteDesde = table.Column<DateTime>(type: "datetime2", nullable: false),
                    VigenteHasta = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DuracionDias = table.Column<int>(type: "int", nullable: true),
                    DuracionMeses = table.Column<int>(type: "int", nullable: true),
                    MaxUsos = table.Column<int>(type: "int", nullable: true),
                    PlanId = table.Column<short>(type: "smallint", nullable: true),
                    CuentaId = table.Column<int>(type: "int", nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    CreadoEl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<int>(type: "int", nullable: true),
                    ModificadoEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CuponPromocional", x => x.Id);
                    table.CheckConstraint("CK_CuponPromocional_Reglas", "[Porcentaje] > 0 AND [Porcentaje] <= 100 AND ([VigenteHasta] IS NULL OR [VigenteHasta] > [VigenteDesde]) AND ([DuracionDias] IS NULL OR [DuracionDias] > 0) AND ([DuracionMeses] IS NULL OR [DuracionMeses] > 0) AND ([DuracionDias] IS NULL OR [DuracionMeses] IS NULL) AND ([MaxUsos] IS NULL OR [MaxUsos] > 0)");
                    table.ForeignKey(
                        name: "FK_CuponPromocional_Cuenta_CuentaId",
                        column: x => x.CuentaId,
                        principalTable: "Cuenta",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CuponPromocional_Plan_PlanId",
                        column: x => x.PlanId,
                        principalTable: "Plan",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PlanBeneficio",
                columns: table => new
                {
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
                columns: table => new
                {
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
                name: "ClaveAnterior",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    PasswordHash = table.Column<string>(type: "varchar(200)", unicode: false, maxLength: 200, nullable: false),
                    ReemplazadaEl = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClaveAnterior", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ClaveAnterior_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CodigoRecuperacionMfa",
                columns: table => new
                {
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
                columns: table => new
                {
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
                columns: table => new
                {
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
                columns: table => new
                {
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
                name: "PermisoPlataformaUsuario",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    Codigo = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    ExpiraEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreadoEl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<int>(type: "int", nullable: true),
                    ModificadoEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PermisoPlataformaUsuario", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PermisoPlataformaUsuario_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ApiKey",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdPublico = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CuentaId = table.Column<int>(type: "int", nullable: false),
                    EmpresaId = table.Column<int>(type: "int", nullable: true),
                    Nombre = table.Column<string>(type: "varchar(80)", unicode: false, maxLength: 80, nullable: false),
                    Prefijo = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    HashClave = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false),
                    Ambiente = table.Column<byte>(type: "tinyint", nullable: false),
                    PermiteConsulta = table.Column<bool>(type: "bit", nullable: false),
                    PermiteEmision = table.Column<bool>(type: "bit", nullable: false),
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
                columns: table => new
                {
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
                columns: table => new
                {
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
                columns: table => new
                {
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
                columns: table => new
                {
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
                    HuellaIdempotencia = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: true),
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
                columns: table => new
                {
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
                columns: table => new
                {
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
                columns: table => new
                {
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
                columns: table => new
                {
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
                columns: table => new
                {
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
                columns: table => new
                {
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

            migrationBuilder.CreateTable(
                name: "PropuestaPlanPersonalizado",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdPublico = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SolicitudId = table.Column<long>(type: "bigint", nullable: false),
                    PlanBaseId = table.Column<short>(type: "smallint", nullable: false),
                    CodigoPlanBase = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    NombrePlanBase = table.Column<string>(type: "varchar(60)", unicode: false, maxLength: 60, nullable: false),
                    Precio = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    PrecioRenovacion = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    Moneda = table.Column<string>(type: "varchar(3)", unicode: false, maxLength: 3, nullable: false),
                    Ciclo = table.Column<int>(type: "int", nullable: false),
                    MaxEmpresas = table.Column<int>(type: "int", nullable: true),
                    MaxUsuarios = table.Column<int>(type: "int", nullable: true),
                    MaxComprobantes = table.Column<int>(type: "int", nullable: true),
                    PermiteApi = table.Column<bool>(type: "bit", nullable: false),
                    Condiciones = table.Column<string>(type: "varchar(2000)", unicode: false, maxLength: 2000, nullable: false),
                    VenceEl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoEl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    ReemplazadaEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AceptadoEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AceptadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PropuestaPlanPersonalizado", x => x.Id);
                    table.CheckConstraint("CK_PropuestaPlanPersonalizado_Limites", "[Precio] >= 0 AND ([PrecioRenovacion] IS NULL OR [PrecioRenovacion] > 0) AND ([MaxEmpresas] IS NULL OR [MaxEmpresas] > 0) AND ([MaxUsuarios] IS NULL OR [MaxUsuarios] > 0) AND ([MaxComprobantes] IS NULL OR [MaxComprobantes] > 0)");
                    table.ForeignKey(
                        name: "FK_PropuestaPlanPersonalizado_Plan_PlanBaseId",
                        column: x => x.PlanBaseId,
                        principalTable: "Plan",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PropuestaPlanPersonalizado_SolicitudPlanPersonalizado_SolicitudId",
                        column: x => x.SolicitudId,
                        principalTable: "SolicitudPlanPersonalizado",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Comprobante",
                columns: table => new
                {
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
                    HuellaIdempotencia = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: true),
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
                columns: table => new
                {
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
                columns: table => new
                {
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
                columns: table => new
                {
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
                name: "OrdenContratacion",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdPublico = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CuentaId = table.Column<int>(type: "int", nullable: false),
                    PlanId = table.Column<short>(type: "smallint", nullable: false),
                    CodigoPlan = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false),
                    NombrePlan = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false),
                    Ciclo = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    Importe = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    PropuestaPersonalizadaId = table.Column<long>(type: "bigint", nullable: true),
                    PeriodoOrigenId = table.Column<long>(type: "bigint", nullable: true),
                    CambioAlFinalizar = table.Column<bool>(type: "bit", nullable: true),
                    InicioPropuesto = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FinPropuesto = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreditoPropuesto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    DescuentoPromocional = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    CostoPropuesto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    CotizacionVenceEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PrecioPeriodoPropuesto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    CambioAceptadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CambioAceptadoEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    MaxEmpresas = table.Column<int>(type: "int", nullable: true),
                    MaxUsuarios = table.Column<int>(type: "int", nullable: true),
                    MaxComprobantesMes = table.Column<int>(type: "int", nullable: true),
                    PermiteApi = table.Column<bool>(type: "bit", nullable: false),
                    ClaveIdempotencia = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreadoEl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<int>(type: "int", nullable: true),
                    ModificadoEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrdenContratacion", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OrdenContratacion_Cuenta_CuentaId",
                        column: x => x.CuentaId,
                        principalTable: "Cuenta",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrdenContratacion_Plan_PlanId",
                        column: x => x.PlanId,
                        principalTable: "Plan",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrdenContratacion_PropuestaPlanPersonalizado_PropuestaPersonalizadaId",
                        column: x => x.PropuestaPersonalizadaId,
                        principalTable: "PropuestaPlanPersonalizado",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ComprobanteAnticipo",
                columns: table => new
                {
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
                columns: table => new
                {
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
                columns: table => new
                {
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
                columns: table => new
                {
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
                columns: table => new
                {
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
                columns: table => new
                {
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
                columns: table => new
                {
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

            migrationBuilder.CreateTable(
                name: "IntentoPago",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdPublico = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrdenContratacionId = table.Column<long>(type: "bigint", nullable: false),
                    Medio = table.Column<byte>(type: "tinyint", nullable: false, defaultValue: (byte)1),
                    Estado = table.Column<byte>(type: "tinyint", nullable: false),
                    ReferenciaProveedor = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: true),
                    HuellaAutenticacion = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: true),
                    ExpiraEl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    AceptadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    AceptadoEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreadoEl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<int>(type: "int", nullable: true),
                    ModificadoEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IntentoPago", x => x.Id);
                    table.ForeignKey(
                        name: "FK_IntentoPago_OrdenContratacion_OrdenContratacionId",
                        column: x => x.OrdenContratacionId,
                        principalTable: "OrdenContratacion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RedencionCupon",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CuponId = table.Column<long>(type: "bigint", nullable: false),
                    CuentaId = table.Column<int>(type: "int", nullable: false),
                    OrdenId = table.Column<long>(type: "bigint", nullable: false),
                    Estado = table.Column<byte>(type: "tinyint", nullable: false),
                    ReservaVenceEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Porcentaje = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    Descuento = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CreadoEl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<int>(type: "int", nullable: true),
                    ModificadoEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RedencionCupon", x => x.Id);
                    table.CheckConstraint("CK_RedencionCupon_Reglas", "[Estado] IN (1,2,3) AND [Porcentaje] > 0 AND [Porcentaje] <= 100 AND [Descuento] >= 0");
                    table.ForeignKey(
                        name: "FK_RedencionCupon_Cuenta_CuentaId",
                        column: x => x.CuentaId,
                        principalTable: "Cuenta",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RedencionCupon_CuponPromocional_CuponId",
                        column: x => x.CuponId,
                        principalTable: "CuponPromocional",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RedencionCupon_OrdenContratacion_OrdenId",
                        column: x => x.OrdenId,
                        principalTable: "OrdenContratacion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "VoucherTransferencia",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdPublico = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CuentaId = table.Column<int>(type: "int", nullable: false),
                    OrdenContratacionId = table.Column<long>(type: "bigint", nullable: false),
                    DestinoTransferenciaId = table.Column<int>(type: "int", nullable: false),
                    Ruta = table.Column<string>(type: "varchar(200)", unicode: false, maxLength: 200, nullable: false),
                    HashSha256 = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    TipoContenido = table.Column<string>(type: "varchar(40)", unicode: false, maxLength: 40, nullable: false),
                    Tamano = table.Column<long>(type: "bigint", nullable: false),
                    EnviadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PendienteRevision = table.Column<bool>(type: "bit", nullable: false),
                    Aprobado = table.Column<bool>(type: "bit", nullable: true),
                    ResueltoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ResueltoEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    MotivoResolucion = table.Column<string>(type: "varchar(500)", unicode: false, maxLength: 500, nullable: true),
                    HashReferenciaBancaria = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: true),
                    EntidadFinancieraId = table.Column<int>(type: "int", nullable: true),
                    CreadoEl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<int>(type: "int", nullable: true),
                    ModificadoEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VoucherTransferencia", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VoucherTransferencia_Cuenta_CuentaId",
                        column: x => x.CuentaId,
                        principalTable: "Cuenta",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VoucherTransferencia_DestinoTransferencia_DestinoTransferenciaId",
                        column: x => x.DestinoTransferenciaId,
                        principalTable: "DestinoTransferencia",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VoucherTransferencia_EntidadFinanciera_EntidadFinancieraId",
                        column: x => x.EntidadFinancieraId,
                        principalTable: "EntidadFinanciera",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VoucherTransferencia_OrdenContratacion_OrdenContratacionId",
                        column: x => x.OrdenContratacionId,
                        principalTable: "OrdenContratacion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PagoVerificado",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdPublico = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IntentoPagoId = table.Column<long>(type: "bigint", nullable: false),
                    ReferenciaProveedor = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false),
                    Importe = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Moneda = table.Column<string>(type: "varchar(3)", unicode: false, maxLength: 3, nullable: false),
                    VerificadoEl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CentimosDevueltos = table.Column<long>(type: "bigint", nullable: false),
                    DisputaDetectada = table.Column<bool>(type: "bit", nullable: false),
                    ReversionDetectada = table.Column<bool>(type: "bit", nullable: false),
                    RevisionRequerida = table.Column<bool>(type: "bit", nullable: false),
                    CreadoEl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<int>(type: "int", nullable: true),
                    ModificadoEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PagoVerificado", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PagoVerificado_IntentoPago_IntentoPagoId",
                        column: x => x.IntentoPagoId,
                        principalTable: "IntentoPago",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SesionIzipay",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IntentoPagoId = table.Column<long>(type: "bigint", nullable: false),
                    Transaccion = table.Column<string>(type: "varchar(40)", unicode: false, maxLength: 40, nullable: false),
                    NumeroOrden = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    ExpiraEl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoEl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<int>(type: "int", nullable: true),
                    ModificadoEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SesionIzipay", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SesionIzipay_IntentoPago_IntentoPagoId",
                        column: x => x.IntentoPagoId,
                        principalTable: "IntentoPago",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PeriodoContratado",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PagoVerificadoId = table.Column<long>(type: "bigint", nullable: true),
                    VoucherTransferenciaId = table.Column<long>(type: "bigint", nullable: true),
                    OrdenCambioSinCobroId = table.Column<long>(type: "bigint", nullable: true),
                    PropuestaPersonalizadaId = table.Column<long>(type: "bigint", nullable: true),
                    SuscripcionId = table.Column<int>(type: "int", nullable: false),
                    CuentaId = table.Column<int>(type: "int", nullable: false),
                    CodigoPlan = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false),
                    NombrePlan = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false),
                    Ciclo = table.Column<int>(type: "int", nullable: false),
                    Importe = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ValorParaCredito = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    PrecioReferenciaCiclo = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    Moneda = table.Column<string>(type: "varchar(3)", unicode: false, maxLength: 3, nullable: false),
                    MaxEmpresas = table.Column<int>(type: "int", nullable: true),
                    MaxUsuarios = table.Column<int>(type: "int", nullable: true),
                    MaxComprobantesMes = table.Column<int>(type: "int", nullable: true),
                    PermiteApi = table.Column<bool>(type: "bit", nullable: false),
                    BloqueadoPorPago = table.Column<bool>(type: "bit", nullable: false),
                    Inicio = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Fin = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoEl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<int>(type: "int", nullable: true),
                    ModificadoEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PeriodoContratado", x => x.Id);
                    table.CheckConstraint("CK_PeriodoContratado_Origen", "([PagoVerificadoId] IS NOT NULL AND [VoucherTransferenciaId] IS NULL AND [OrdenCambioSinCobroId] IS NULL) OR ([PagoVerificadoId] IS NULL AND [VoucherTransferenciaId] IS NOT NULL AND [OrdenCambioSinCobroId] IS NULL) OR ([PagoVerificadoId] IS NULL AND [VoucherTransferenciaId] IS NULL AND [OrdenCambioSinCobroId] IS NOT NULL AND [Importe] = 0)");
                    table.ForeignKey(
                        name: "FK_PeriodoContratado_Cuenta_CuentaId",
                        column: x => x.CuentaId,
                        principalTable: "Cuenta",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PeriodoContratado_OrdenContratacion_OrdenCambioSinCobroId",
                        column: x => x.OrdenCambioSinCobroId,
                        principalTable: "OrdenContratacion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PeriodoContratado_PagoVerificado_PagoVerificadoId",
                        column: x => x.PagoVerificadoId,
                        principalTable: "PagoVerificado",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_PeriodoContratado_PropuestaPlanPersonalizado_PropuestaPersonalizadaId",
                        column: x => x.PropuestaPersonalizadaId,
                        principalTable: "PropuestaPlanPersonalizado",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PeriodoContratado_Suscripcion_SuscripcionId",
                        column: x => x.SuscripcionId,
                        principalTable: "Suscripcion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PeriodoContratado_VoucherTransferencia_VoucherTransferenciaId",
                        column: x => x.VoucherTransferenciaId,
                        principalTable: "VoucherTransferencia",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AutorizacionRenovacion",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdPublico = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CuentaId = table.Column<int>(type: "int", nullable: false),
                    TarjetaPagoId = table.Column<long>(type: "bigint", nullable: false),
                    PeriodoContratadoId = table.Column<long>(type: "bigint", nullable: false),
                    CodigoPlan = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false),
                    Ciclo = table.Column<int>(type: "int", nullable: false),
                    ImporteMaximo = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Moneda = table.Column<string>(type: "varchar(3)", unicode: false, maxLength: 3, nullable: false),
                    VersionCondiciones = table.Column<string>(type: "varchar(40)", unicode: false, maxLength: 40, nullable: false),
                    TextoCondicionesUtf8 = table.Column<byte[]>(type: "varbinary(max)", nullable: true),
                    HuellaCondiciones = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: true),
                    UrlCondiciones = table.Column<string>(type: "varchar(2048)", unicode: false, maxLength: 2048, nullable: true),
                    AceptadoPor = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AceptadoEl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RevocadaEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RevocadaPor = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreadoEl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<int>(type: "int", nullable: true),
                    ModificadoEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AutorizacionRenovacion", x => x.Id);
                    table.CheckConstraint("CK_AutorizacionRenovacion_Importe", "[ImporteMaximo] > 0");
                    table.ForeignKey(
                        name: "FK_AutorizacionRenovacion_Cuenta_CuentaId",
                        column: x => x.CuentaId,
                        principalTable: "Cuenta",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AutorizacionRenovacion_PeriodoContratado_PeriodoContratadoId",
                        column: x => x.PeriodoContratadoId,
                        principalTable: "PeriodoContratado",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AutorizacionRenovacion_TarjetaPago_TarjetaPagoId",
                        column: x => x.TarjetaPagoId,
                        principalTable: "TarjetaPago",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ReservaRenovacion",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdPublico = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CuentaId = table.Column<int>(type: "int", nullable: false),
                    AutorizacionRenovacionId = table.Column<long>(type: "bigint", nullable: false),
                    PeriodoOrigenId = table.Column<long>(type: "bigint", nullable: false),
                    InicioPropuesto = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FinPropuesto = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PrecioPeriodo = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Descuento = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Importe = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ReservadaEl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IntentoPagoId = table.Column<long>(type: "bigint", nullable: true),
                    CreadoEl = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPor = table.Column<int>(type: "int", nullable: true),
                    ModificadoEl = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPor = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReservaRenovacion", x => x.Id);
                    table.CheckConstraint("CK_ReservaRenovacion_Importes", "[PrecioPeriodo] > 0 AND [Descuento] >= 0 AND [Importe] >= 0 AND [Importe] = [PrecioPeriodo] - [Descuento] AND [FinPropuesto] > [InicioPropuesto]");
                    table.ForeignKey(
                        name: "FK_ReservaRenovacion_AutorizacionRenovacion_AutorizacionRenovacionId",
                        column: x => x.AutorizacionRenovacionId,
                        principalTable: "AutorizacionRenovacion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReservaRenovacion_Cuenta_CuentaId",
                        column: x => x.CuentaId,
                        principalTable: "Cuenta",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReservaRenovacion_IntentoPago_IntentoPagoId",
                        column: x => x.IntentoPagoId,
                        principalTable: "IntentoPago",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReservaRenovacion_PeriodoContratado_PeriodoOrigenId",
                        column: x => x.PeriodoOrigenId,
                        principalTable: "PeriodoContratado",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "Plan",
                columns: ["Id", "Activo", "Codigo", "CreadoEl", "CreadoPor", "Descripcion", "MaxComprobantesMes", "MaxEmpresas", "MaxUsuarios", "ModificadoEl", "ModificadoPor", "Nombre", "Orden", "PermiteApi", "PrecioAnual", "PrecioMensual", "Recomendado"],
                values: new object[,]
                {
                    { (short)1, true, "PRUEBA", new DateTime(2026, 11, 16, 0, 0, 0, 0, DateTimeKind.Utc), null, "Conoce el panel con hasta tres empresas antes de elegir un plan.", 100, 3, 2, null, null, "Período de prueba", (short)1, false, 0m, 0m, false },
                    { (short)2, true, "BASICO", new DateTime(2026, 11, 17, 0, 0, 0, 0, DateTimeKind.Utc), null, "Para un negocio que emite desde el panel.", 1000, 1, 2, null, null, "Básico", (short)2, false, 390m, 39m, false },
                    { (short)3, true, "PRO", new DateTime(2026, 11, 17, 0, 0, 0, 0, DateTimeKind.Utc), null, "Para integrar la facturación a tu propio sistema.", 1500, 1, 5, null, null, "Pro API", (short)3, true, 590m, 59m, true },
                    { (short)4, true, "MULTI", new DateTime(2026, 11, 17, 0, 0, 0, 0, DateTimeKind.Utc), null, "Para estudios contables y equipos con varias empresas.", 5000, 5, 15, null, null, "Multiempresa", (short)4, true, 1490m, 149m, false }
                });

            migrationBuilder.InsertData(
                table: "PlanBeneficio",
                columns: ["Id", "Orden", "PlanId", "Texto"],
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
                columns: ["CuentaId", "Fecha"]);

            migrationBuilder.CreateIndex(
                name: "IX_Auditoria_EmpresaId_Accion_Fecha",
                table: "Auditoria",
                columns: ["EmpresaId", "Accion", "Fecha"]);

            migrationBuilder.CreateIndex(
                name: "IX_Auditoria_EmpresaId_Fecha",
                table: "Auditoria",
                columns: ["EmpresaId", "Fecha"]);

            migrationBuilder.CreateIndex(
                name: "IX_Auditoria_UsuarioId_Fecha_Id",
                table: "Auditoria",
                columns: ["UsuarioId", "Fecha", "Id"]);

            migrationBuilder.CreateIndex(
                name: "IX_AutorizacionRenovacion_CuentaId",
                table: "AutorizacionRenovacion",
                column: "CuentaId",
                unique: true,
                filter: "[RevocadaEl] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AutorizacionRenovacion_IdPublico",
                table: "AutorizacionRenovacion",
                column: "IdPublico",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AutorizacionRenovacion_PeriodoContratadoId",
                table: "AutorizacionRenovacion",
                column: "PeriodoContratadoId");

            migrationBuilder.CreateIndex(
                name: "IX_AutorizacionRenovacion_TarjetaPagoId",
                table: "AutorizacionRenovacion",
                column: "TarjetaPagoId");

            migrationBuilder.CreateIndex(
                name: "IX_Catalogo_Numero",
                table: "Catalogo",
                column: "Numero",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CatalogoItem_CatalogoId_Codigo",
                table: "CatalogoItem",
                columns: ["CatalogoId", "Codigo"],
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClaveAnterior_UsuarioId_ReemplazadaEl",
                table: "ClaveAnterior",
                columns: ["UsuarioId", "ReemplazadaEl"]);

            migrationBuilder.CreateIndex(
                name: "IX_Cliente_EmpresaId_TipoDocumentoIdentidad_NumeroDocumento",
                table: "Cliente",
                columns: ["EmpresaId", "TipoDocumentoIdentidad", "NumeroDocumento"],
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
                columns: ["UsuarioId", "Proposito", "Expira"]);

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
                columns: ["EmpresaId", "ClaveIdempotencia"],
                unique: true,
                filter: "[ClaveIdempotencia] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Comprobante_EmpresaId_Estado",
                table: "Comprobante",
                columns: ["EmpresaId", "Estado"]);

            migrationBuilder.CreateIndex(
                name: "IX_Comprobante_EmpresaId_FechaEmision",
                table: "Comprobante",
                columns: ["EmpresaId", "FechaEmision"]);

            migrationBuilder.CreateIndex(
                name: "IX_Comprobante_EmpresaId_TipoDocumento_Serie_Numero",
                table: "Comprobante",
                columns: ["EmpresaId", "TipoDocumento", "Serie", "Numero"],
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Comprobante_Estado_ProximoIntento",
                table: "Comprobante",
                columns: ["Estado", "ProximoIntento"]);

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
                columns: ["ComprobanteId", "Orden"],
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ComprobanteCuota_ComprobanteId_Numero",
                table: "ComprobanteCuota",
                columns: ["ComprobanteId", "Numero"],
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ComprobanteItem_ComprobanteId_Orden",
                table: "ComprobanteItem",
                columns: ["ComprobanteId", "Orden"],
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ComprobanteItem_ProductoId",
                table: "ComprobanteItem",
                column: "ProductoId");

            migrationBuilder.CreateIndex(
                name: "IX_ComunicacionBaja_EmpresaId_Identificador",
                table: "ComunicacionBaja",
                columns: ["EmpresaId", "Identificador"],
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ComunicacionBaja_Estado_ProximoIntento",
                table: "ComunicacionBaja",
                columns: ["Estado", "ProximoIntento"]);

            migrationBuilder.CreateIndex(
                name: "IX_ComunicacionBajaDetalle_ComprobanteId",
                table: "ComunicacionBajaDetalle",
                column: "ComprobanteId");

            migrationBuilder.CreateIndex(
                name: "IX_ComunicacionBajaDetalle_ComunicacionBajaId_ComprobanteId",
                table: "ComunicacionBajaDetalle",
                columns: ["ComunicacionBajaId", "ComprobanteId"],
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Cuenta_IdPublico",
                table: "Cuenta",
                column: "IdPublico",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CuentaUsuario_CuentaId_UsuarioId",
                table: "CuentaUsuario",
                columns: ["CuentaId", "UsuarioId"],
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CuentaUsuario_UsuarioId",
                table: "CuentaUsuario",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_CuponPromocional_Codigo",
                table: "CuponPromocional",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CuponPromocional_CuentaId",
                table: "CuponPromocional",
                column: "CuentaId");

            migrationBuilder.CreateIndex(
                name: "IX_CuponPromocional_IdPublico",
                table: "CuponPromocional",
                column: "IdPublico",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CuponPromocional_PlanId",
                table: "CuponPromocional",
                column: "PlanId");

            migrationBuilder.CreateIndex(
                name: "IX_DesafioMfa_IdPublico",
                table: "DesafioMfa",
                column: "IdPublico",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DesafioMfa_UsuarioId_Expira",
                table: "DesafioMfa",
                columns: ["UsuarioId", "Expira"]);

            migrationBuilder.CreateIndex(
                name: "IX_DestinoTransferencia_EntidadFinancieraId",
                table: "DestinoTransferencia",
                column: "EntidadFinancieraId");

            migrationBuilder.CreateIndex(
                name: "IX_DestinoTransferencia_IdPublico",
                table: "DestinoTransferencia",
                column: "IdPublico",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Empresa_CuentaId_Ruc",
                table: "Empresa",
                columns: ["CuentaId", "Ruc"],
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
                columns: ["EmpresaId", "UsuarioId"],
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
                columns: ["EmpresaId", "ComprobanteId", "ExpiraEl"]);

            migrationBuilder.CreateIndex(
                name: "IX_EnlaceCompartirComprobante_HashToken",
                table: "EnlaceCompartirComprobante",
                column: "HashToken",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EntidadFinanciera_Codigo",
                table: "EntidadFinanciera",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EntidadFinanciera_IdPublico",
                table: "EntidadFinanciera",
                column: "IdPublico",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EntidadFinanciera_Nombre",
                table: "EntidadFinanciera",
                column: "Nombre",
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
                columns: ["EmpresaId", "Fecha"]);

            migrationBuilder.CreateIndex(
                name: "IX_EnvioSunat_ResumenDiarioId",
                table: "EnvioSunat",
                column: "ResumenDiarioId");

            migrationBuilder.CreateIndex(
                name: "IX_EventoTecnico_Tipo_Id",
                table: "EventoTecnico",
                columns: ["Tipo", "Id"]);

            migrationBuilder.CreateIndex(
                name: "IX_GuiaRemision_EmpresaId_ClaveIdempotencia",
                table: "GuiaRemision",
                columns: ["EmpresaId", "ClaveIdempotencia"],
                unique: true,
                filter: "[ClaveIdempotencia] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_GuiaRemision_EmpresaId_Tipo_Serie_Numero",
                table: "GuiaRemision",
                columns: ["EmpresaId", "Tipo", "Serie", "Numero"],
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GuiaRemision_IdPublico",
                table: "GuiaRemision",
                column: "IdPublico",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GuiaRemisionDocumento_EmpresaId_GuiaRemisionId_Orden",
                table: "GuiaRemisionDocumento",
                columns: ["EmpresaId", "GuiaRemisionId", "Orden"],
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GuiaRemisionDocumento_GuiaRemisionId",
                table: "GuiaRemisionDocumento",
                column: "GuiaRemisionId");

            migrationBuilder.CreateIndex(
                name: "IX_GuiaRemisionItem_EmpresaId_GuiaRemisionId_Orden",
                table: "GuiaRemisionItem",
                columns: ["EmpresaId", "GuiaRemisionId", "Orden"],
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GuiaRemisionItem_GuiaRemisionId",
                table: "GuiaRemisionItem",
                column: "GuiaRemisionId");

            migrationBuilder.CreateIndex(
                name: "IX_IntentoPago_IdPublico",
                table: "IntentoPago",
                column: "IdPublico",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_IntentoPago_OrdenContratacionId",
                table: "IntentoPago",
                column: "OrdenContratacionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_IntentoPago_ReferenciaProveedor",
                table: "IntentoPago",
                column: "ReferenciaProveedor",
                unique: true,
                filter: "[ReferenciaProveedor] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_OrdenContratacion_CuentaId_ClaveIdempotencia",
                table: "OrdenContratacion",
                columns: ["CuentaId", "ClaveIdempotencia"],
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrdenContratacion_IdPublico",
                table: "OrdenContratacion",
                column: "IdPublico",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrdenContratacion_PlanId",
                table: "OrdenContratacion",
                column: "PlanId");

            migrationBuilder.CreateIndex(
                name: "IX_OrdenContratacion_PropuestaPersonalizadaId",
                table: "OrdenContratacion",
                column: "PropuestaPersonalizadaId");

            migrationBuilder.CreateIndex(
                name: "IX_PagoVerificado_IdPublico",
                table: "PagoVerificado",
                column: "IdPublico",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PagoVerificado_IntentoPagoId",
                table: "PagoVerificado",
                column: "IntentoPagoId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PagoVerificado_ReferenciaProveedor",
                table: "PagoVerificado",
                column: "ReferenciaProveedor",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Perfil_CuentaId_Nombre",
                table: "Perfil",
                columns: ["CuentaId", "Nombre"],
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Perfil_IdPublico",
                table: "Perfil",
                column: "IdPublico",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PerfilPermiso_PerfilId_Permiso",
                table: "PerfilPermiso",
                columns: ["PerfilId", "Permiso"],
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PeriodoContratado_CuentaId_Inicio",
                table: "PeriodoContratado",
                columns: ["CuentaId", "Inicio"]);

            migrationBuilder.CreateIndex(
                name: "IX_PeriodoContratado_OrdenCambioSinCobroId",
                table: "PeriodoContratado",
                column: "OrdenCambioSinCobroId",
                unique: true,
                filter: "[OrdenCambioSinCobroId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PeriodoContratado_PagoVerificadoId",
                table: "PeriodoContratado",
                column: "PagoVerificadoId",
                unique: true,
                filter: "[PagoVerificadoId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PeriodoContratado_PropuestaPersonalizadaId",
                table: "PeriodoContratado",
                column: "PropuestaPersonalizadaId");

            migrationBuilder.CreateIndex(
                name: "IX_PeriodoContratado_SuscripcionId",
                table: "PeriodoContratado",
                column: "SuscripcionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PeriodoContratado_VoucherTransferenciaId",
                table: "PeriodoContratado",
                column: "VoucherTransferenciaId",
                unique: true,
                filter: "[VoucherTransferenciaId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PermisoPlataformaUsuario_UsuarioId_Codigo",
                table: "PermisoPlataformaUsuario",
                columns: ["UsuarioId", "Codigo"],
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
                columns: ["EmpresaId", "Codigo"],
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
                name: "IX_PropuestaPlanPersonalizado_IdPublico",
                table: "PropuestaPlanPersonalizado",
                column: "IdPublico",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PropuestaPlanPersonalizado_PlanBaseId",
                table: "PropuestaPlanPersonalizado",
                column: "PlanBaseId");

            migrationBuilder.CreateIndex(
                name: "IX_PropuestaPlanPersonalizado_SolicitudId",
                table: "PropuestaPlanPersonalizado",
                column: "SolicitudId",
                unique: true,
                filter: "[ReemplazadaEl] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PropuestaPlanPersonalizado_SolicitudId_Version",
                table: "PropuestaPlanPersonalizado",
                columns: ["SolicitudId", "Version"],
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RedencionCupon_CuentaId",
                table: "RedencionCupon",
                column: "CuentaId");

            migrationBuilder.CreateIndex(
                name: "IX_RedencionCupon_CuponId_Estado_ReservaVenceEl",
                table: "RedencionCupon",
                columns: ["CuponId", "Estado", "ReservaVenceEl"]);

            migrationBuilder.CreateIndex(
                name: "IX_RedencionCupon_OrdenId",
                table: "RedencionCupon",
                column: "OrdenId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ReservaRenovacion_AutorizacionRenovacionId",
                table: "ReservaRenovacion",
                column: "AutorizacionRenovacionId");

            migrationBuilder.CreateIndex(
                name: "IX_ReservaRenovacion_CuentaId",
                table: "ReservaRenovacion",
                column: "CuentaId");

            migrationBuilder.CreateIndex(
                name: "IX_ReservaRenovacion_IdPublico",
                table: "ReservaRenovacion",
                column: "IdPublico",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ReservaRenovacion_IntentoPagoId",
                table: "ReservaRenovacion",
                column: "IntentoPagoId",
                unique: true,
                filter: "[IntentoPagoId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ReservaRenovacion_PeriodoOrigenId",
                table: "ReservaRenovacion",
                column: "PeriodoOrigenId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ResumenDiario_EmpresaId_Identificador",
                table: "ResumenDiario",
                columns: ["EmpresaId", "Identificador"],
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ResumenDiario_Estado_ProximoIntento",
                table: "ResumenDiario",
                columns: ["Estado", "ProximoIntento"]);

            migrationBuilder.CreateIndex(
                name: "IX_ResumenDiarioDetalle_ComprobanteId",
                table: "ResumenDiarioDetalle",
                column: "ComprobanteId");

            migrationBuilder.CreateIndex(
                name: "IX_ResumenDiarioDetalle_ResumenDiarioId_ComprobanteId",
                table: "ResumenDiarioDetalle",
                columns: ["ResumenDiarioId", "ComprobanteId"],
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Secreto_Nombre",
                table: "Secreto",
                column: "Nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Serie_EmpresaId_TipoDocumento_Codigo",
                table: "Serie",
                columns: ["EmpresaId", "TipoDocumento", "Codigo"],
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SesionIzipay_IntentoPagoId",
                table: "SesionIzipay",
                column: "IntentoPagoId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SesionIzipay_NumeroOrden",
                table: "SesionIzipay",
                column: "NumeroOrden",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SesionIzipay_Transaccion",
                table: "SesionIzipay",
                column: "Transaccion",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudPlanPersonalizado_CuentaId_ClaveIdempotencia",
                table: "SolicitudPlanPersonalizado",
                columns: ["CuentaId", "ClaveIdempotencia"],
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudPlanPersonalizado_IdPublico",
                table: "SolicitudPlanPersonalizado",
                column: "IdPublico",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Suscripcion_CuentaId_Estado",
                table: "Suscripcion",
                columns: ["CuentaId", "Estado"]);

            migrationBuilder.CreateIndex(
                name: "IX_Suscripcion_PlanId",
                table: "Suscripcion",
                column: "PlanId");

            migrationBuilder.CreateIndex(
                name: "IX_TarjetaPago_CuentaId_ClaveIdempotencia",
                table: "TarjetaPago",
                columns: ["CuentaId", "ClaveIdempotencia"],
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TarjetaPago_CuentaId_Estado",
                table: "TarjetaPago",
                columns: ["CuentaId", "Estado"]);

            migrationBuilder.CreateIndex(
                name: "IX_TarjetaPago_IdPublico",
                table: "TarjetaPago",
                column: "IdPublico",
                unique: true);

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
                columns: ["Sesion", "RevocadoEl"]);

            migrationBuilder.CreateIndex(
                name: "IX_TokenRefresco_UsuarioId_RevocadoEl",
                table: "TokenRefresco",
                columns: ["UsuarioId", "RevocadoEl"]);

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
                name: "IX_VoucherTransferencia_CuentaId_PendienteRevision",
                table: "VoucherTransferencia",
                columns: ["CuentaId", "PendienteRevision"]);

            migrationBuilder.CreateIndex(
                name: "IX_VoucherTransferencia_DestinoTransferenciaId",
                table: "VoucherTransferencia",
                column: "DestinoTransferenciaId");

            migrationBuilder.CreateIndex(
                name: "IX_VoucherTransferencia_EntidadFinancieraId",
                table: "VoucherTransferencia",
                column: "EntidadFinancieraId");

            migrationBuilder.CreateIndex(
                name: "IX_VoucherTransferencia_HashReferenciaBancaria",
                table: "VoucherTransferencia",
                column: "HashReferenciaBancaria",
                unique: true,
                filter: "[HashReferenciaBancaria] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_VoucherTransferencia_IdPublico",
                table: "VoucherTransferencia",
                column: "IdPublico",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VoucherTransferencia_OrdenContratacionId",
                table: "VoucherTransferencia",
                column: "OrdenContratacionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Webhook_EmpresaId_Activo",
                table: "Webhook",
                columns: ["EmpresaId", "Activo"]);

            migrationBuilder.CreateIndex(
                name: "IX_Webhook_IdPublico",
                table: "Webhook",
                column: "IdPublico",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WebhookEntrega_Estado_ProximoIntento",
                table: "WebhookEntrega",
                columns: ["Estado", "ProximoIntento"]);

            migrationBuilder.CreateIndex(
                name: "IX_WebhookEntrega_IdPublico",
                table: "WebhookEntrega",
                column: "IdPublico",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WebhookEntrega_WebhookId_IdEvento",
                table: "WebhookEntrega",
                columns: ["WebhookId", "IdEvento"],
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
                name: "ClaveAnterior");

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
                name: "EventoTecnico");

            migrationBuilder.DropTable(
                name: "GuiaRemisionDocumento");

            migrationBuilder.DropTable(
                name: "GuiaRemisionItem");

            migrationBuilder.DropTable(
                name: "PerfilPermiso");

            migrationBuilder.DropTable(
                name: "PermisoPlataformaUsuario");

            migrationBuilder.DropTable(
                name: "PlanBeneficio");

            migrationBuilder.DropTable(
                name: "ProductoSunat");

            migrationBuilder.DropTable(
                name: "RedencionCupon");

            migrationBuilder.DropTable(
                name: "ReservaRenovacion");

            migrationBuilder.DropTable(
                name: "ResumenDiarioDetalle");

            migrationBuilder.DropTable(
                name: "Secreto");

            migrationBuilder.DropTable(
                name: "Serie");

            migrationBuilder.DropTable(
                name: "SesionIzipay");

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
                name: "CuponPromocional");

            migrationBuilder.DropTable(
                name: "AutorizacionRenovacion");

            migrationBuilder.DropTable(
                name: "Comprobante");

            migrationBuilder.DropTable(
                name: "ResumenDiario");

            migrationBuilder.DropTable(
                name: "Usuario");

            migrationBuilder.DropTable(
                name: "Webhook");

            migrationBuilder.DropTable(
                name: "PeriodoContratado");

            migrationBuilder.DropTable(
                name: "TarjetaPago");

            migrationBuilder.DropTable(
                name: "ApiKey");

            migrationBuilder.DropTable(
                name: "Cliente");

            migrationBuilder.DropTable(
                name: "PagoVerificado");

            migrationBuilder.DropTable(
                name: "Suscripcion");

            migrationBuilder.DropTable(
                name: "VoucherTransferencia");

            migrationBuilder.DropTable(
                name: "Empresa");

            migrationBuilder.DropTable(
                name: "IntentoPago");

            migrationBuilder.DropTable(
                name: "DestinoTransferencia");

            migrationBuilder.DropTable(
                name: "OrdenContratacion");

            migrationBuilder.DropTable(
                name: "EntidadFinanciera");

            migrationBuilder.DropTable(
                name: "PropuestaPlanPersonalizado");

            migrationBuilder.DropTable(
                name: "Plan");

            migrationBuilder.DropTable(
                name: "SolicitudPlanPersonalizado");

            migrationBuilder.DropTable(
                name: "Cuenta");
        }
    }
}