using InvoiceSystemPE.Application.Autenticacion;
using InvoiceSystemPE.Application.Comprobantes;
using InvoiceSystemPE.Application.Seguridad;
using InvoiceSystemPE.Common.Seguridad;
using InvoiceSystemPE.Domain.Correo;
using InvoiceSystemPE.Domain.Entities;
using InvoiceSystemPE.Domain.Interfaces;
using InvoiceSystemPE.Infrastructure.Correo;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Contexts;
using InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Initializers;
using InvoiceSystemPE.Infrastructure.Seguridad;
using InvoiceSystemPE.WebAPI.Seguridad;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace InvoiceSystemPE.IntegrationTests.Infraestructura;

/// <summary>
/// Permisos separados (27/12/2026): actualización de los perfiles existentes, permisos que pide cada emisión e
/// invitación por correo a quien no tiene cuenta.
/// </summary>
[TestFixture]
public sealed class PermisosYPerfilesTests
{
    private static readonly string[] PerfilesActualizados = ["Administrador", "Vendedor", "Caja", "Supervisor", "Contador", "Solo lectura"];

    private static readonly string[] PermisosVendedorActualizado =
    [
        Permisos.ComprobantesVer, Permisos.ComprobantesEmitir, Permisos.ProductosEditar,
        Permisos.NotasEmitir, Permisos.GuiasEmitir, Permisos.GuiasVer
    ];

    private static readonly string[] PermisosCajaActualizado =
    [
        Permisos.EmpresaEditar, Permisos.SeguridadAdministrar,
        Permisos.EmpresaCredenciales, Permisos.IntegracionesAdministrar, Permisos.AuditoriaVer
    ];

    private static readonly string[] SoloEmitir = [Permisos.ComprobantesEmitir];

    private static readonly string[] SoloNotas = [Permisos.NotasEmitir];

    private static readonly string[] NotasYAnular = [Permisos.NotasEmitir, Permisos.ComprobantesAnular];

    /// <summary>
    /// Un perfil existente recibe los permisos nuevos equivalentes, "Emisor" pasa a "Vendedor" sin perder lo que tenía y
    /// se agregan los perfiles predefinidos que faltan; una segunda ejecución no cambia nada.
    /// </summary>
    [Test]
    public async Task Los_perfiles_existentes_se_actualizan_sin_perder_acceso()
    {
        await using var db = Contexto();
        var cuenta = new Cuenta
        {
            Nombre = "Cuenta antigua",
            CorreoContacto = "duena@ejemplo.pe",
            Perfiles =
            [
                Perfil("Administrador", true, true),
                Perfil("Emisor", false, true, Permisos.ComprobantesVer, Permisos.ComprobantesEmitir, Permisos.ProductosEditar),
                Perfil("Caja", false, false, Permisos.EmpresaEditar, Permisos.SeguridadAdministrar)
            ]
        };
        db.Cuentas.Add(cuenta);
        await db.SaveChangesAsync();

        var inicializador = new PerfilesInitializer(db);
        var primera = await inicializador.ActualizarAsync();
        var segunda = await inicializador.ActualizarAsync();
        var perfiles = await db.Perfiles.Include(p => p.Permisos).ToListAsync();
        string[] CodigosDe(string nombre) => [.. perfiles.Single(p => p.Nombre == nombre).Permisos.Select(p => p.Permiso).Order()];

        using (Assert.EnterMultipleScope())
        {
            Assert.That(primera, Is.EqualTo(1));
            Assert.That(segunda, Is.Zero, "Una cuenta ya actualizada no se vuelve a tocar.");
            Assert.That(perfiles.Select(p => p.Nombre), Is.EquivalentTo(PerfilesActualizados));
            Assert.That(CodigosDe("Vendedor"), Is.EquivalentTo(PermisosVendedorActualizado), "El antiguo Emisor conserva lo que tenía y recibe notas y guías.");
            Assert.That(CodigosDe("Caja"), Is.EquivalentTo(PermisosCajaActualizado));
        }
    }

    /// <summary>Facturas y boletas, notas y notas que anulan una venta piden permisos distintos.</summary>
    [Test]
    public void Cada_emision_pide_su_permiso()
    {
        static IReadOnlyList<string> Requeridos(string tipo, string motivo = null) =>
            PermisosEmision.Requeridos(new DatosEmision(tipo, "X001", null, null, [], 0, null, null, null, null, null, null,
                Nota: motivo is null ? null : new DatosNota(Guid.NewGuid(), motivo, "Prueba")));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Requeridos("01"), Is.EqualTo(SoloEmitir));
            Assert.That(Requeridos("03"), Is.EqualTo(SoloEmitir));
            Assert.That(Requeridos("07", "04"), Is.EqualTo(SoloNotas), "Un descuento no anula la venta.");
            Assert.That(Requeridos("07", "01"), Is.EqualTo(NotasYAnular));
            Assert.That(Requeridos("07", "06"), Is.EqualTo(NotasYAnular));
            Assert.That(Requeridos("08", "01"), Is.EqualTo(SoloNotas));
        }
    }

    /// <summary>
    /// La invitación deja en el usuario solo el hash del enlace, con su vencimiento, y el correo lleva el token en el
    /// fragmento, el nombre de la empresa y de quien invita (escapados).
    /// </summary>
    [Test]
    public void La_invitacion_lleva_un_enlace_de_un_solo_uso()
    {
        var usuario = new Usuario { Correo = "luis@ejemplo.pe", Nombres = "Luis" };
        var invitaciones = new InvitacionesUsuario(new CorreoNulo(), new OpcionesCorreo { MinutosVigenciaToken = 1440 }, TimeProvider.System, NullLogger<InvitacionesUsuario>.Instance);

        var token = invitaciones.Preparar(usuario);
        var plantillas = new PlantillasCorreo(new OpcionesEnvioCorreo { NombreRemitente = "InvoiceSystem", UrlAplicacion = "https://app.ejemplo.pe", CorreoSoporte = "soporte@ejemplo.pe" });
        var correo = plantillas.Armar(new CorreoInvitacion(usuario.Correo, "Luis", "Ferretería <El Martillo>", "Ana Díaz", token, 1440));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(usuario.HashTokenRecuperacionClave, Is.EqualTo(TokensUnSoloUso.Hash(token)));
            Assert.That(usuario.TokenRecuperacionClaveExpira, Is.GreaterThan(DateTime.UtcNow.AddHours(23)));
            Assert.That(correo.Asunto, Does.Contain("Ferretería <El Martillo>"));
            Assert.That(correo.Texto, Does.Contain($"https://app.ejemplo.pe/auth/reset-password#token={token}"));
            Assert.That(correo.Html, Does.Contain("&lt;El Martillo&gt;").And.Not.Contain("<El Martillo>"));
            Assert.That(correo.Texto, Does.Contain("Ana Díaz").And.Contain("Ferretería <El Martillo>"));
            Assert.That(correo.Html, Does.Not.Contain("?token="));
        }
    }

    /// <summary>Perfil con sus permisos.</summary>
    /// <param name="nombre">Nombre.</param>
    /// <param name="administrador">Es el administrador.</param>
    /// <param name="predefinido">Es predefinido.</param>
    /// <param name="permisos">Códigos de permiso.</param>
    /// <returns>El perfil.</returns>
    private static Perfil Perfil(string nombre, bool administrador, bool predefinido, params string[] permisos)
    {
        return new Perfil
        {
            Nombre = nombre,
            EsAdministrador = administrador,
            EsPredefinido = predefinido,
            Permisos = [.. permisos.Select(p => new PerfilPermiso { Permiso = p })]
        };
    }

    /// <summary>Contexto en memoria.</summary>
    /// <returns>El contexto.</returns>
    private static AppDbContext Contexto()
    {
        var empresaActual = new EmpresaActual();
        empresaActual.Establecer(1);
        return new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options, empresaActual);
    }

    /// <summary>Correo que no envía nada.</summary>
    private sealed class CorreoNulo : IServicioCorreo
    {
        /// <inheritdoc />
        public bool Disponible => true;

        /// <inheritdoc />
        public Task EnviarAsync(MensajeCorreo mensaje, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }
    }
}