using InvoiceSystemPE.Application.Autenticacion;
using InvoiceSystemPE.Domain.Seguridad;

using Microsoft.Extensions.Logging.Abstractions;

namespace InvoiceSystemPE.UnitTests.Autenticacion;

[TestFixture]
public class AutenticacionServiceTests
{
    private static readonly ClienteSesion Navegador = new("127.0.0.1", "Pruebas");
    private const string Clave = "Factura2027";

    private RelojFijo _reloj = null!;
    private RepositorioEnMemoria _repo = null!;
    private EmisorFalso _emisor = null!;
    private AutenticacionService _servicio = null!;

    [SetUp]
    public void SetUp()
    {
        _reloj = new RelojFijo(new DateTime(2027, 1, 15, 14, 0, 0, DateTimeKind.Utc));
        _repo = new RepositorioEnMemoria();
        _emisor = new EmisorFalso(_reloj);
        _servicio = new AutenticacionService(_repo, new HasherFalso(), _emisor, new OpcionesSesion { DiasRefresco = 7 }, _reloj,
            NullLogger<AutenticacionService>.Instance);
    }

    private Task<ResultadoAutenticacion<Sesion>> RegistrarAsync(string correo = "  Wilmer@Ejemplo.PE ") =>
        _servicio.RegistrarAsync(new SolicitudRegistro(" Wilmer ", " Gómez Prado ", correo, Clave), Navegador);

    [Test]
    public async Task Registrar_crea_usuario_y_cuenta_y_abre_la_sesion()
    {
        var resultado = await RegistrarAsync();

        Assert.That(resultado.Exito, Is.True);
        var usuario = _repo.Usuarios.Single();
        Assert.Multiple(() =>
        {
            Assert.That(usuario.Correo, Is.EqualTo("wilmer@ejemplo.pe"));
            Assert.That(usuario.Nombres, Is.EqualTo("Wilmer"));
            Assert.That(usuario.PasswordHash, Is.Not.EqualTo(Clave));
            Assert.That(usuario.CorreoConfirmado, Is.False);
            Assert.That(_repo.Cuentas.Single().Nombre, Is.EqualTo("Wilmer Gómez Prado"));
            Assert.That(_repo.Cuentas.Single().Perfiles.Select(p => p.Nombre), Is.EquivalentTo(new[] { "Administrador", "Emisor", "Solo lectura" }));
            Assert.That(resultado.Valor!.Empresa, Is.Null);
            Assert.That(resultado.Valor.TokenRefrescoExpira, Is.EqualTo(_reloj.Ahora.AddDays(7)));
            // En la base solo queda el hash del token de refresco.
            Assert.That(_repo.Tokens.Single().HashToken, Is.Not.EqualTo(resultado.Valor.TokenRefresco).And.Length.EqualTo(64));
        });
    }

    [Test]
    public async Task Registrar_rechaza_datos_invalidos_con_errores_por_campo()
    {
        var resultado = await _servicio.RegistrarAsync(new SolicitudRegistro("", "Gómez", "no-es-correo", "corta"), Navegador);

        Assert.Multiple(() =>
        {
            Assert.That(resultado.Error, Is.EqualTo(ErrorAutenticacion.DatosInvalidos));
            Assert.That(resultado.Errores.Keys, Is.EquivalentTo(new[] { "nombres", "correo", "clave" }));
            Assert.That(_repo.Usuarios, Is.Empty);
        });
    }

    [Test]
    public async Task Registrar_rechaza_un_correo_ya_registrado_sin_importar_mayusculas()
    {
        await RegistrarAsync("wilmer@ejemplo.pe");

        var resultado = await RegistrarAsync("WILMER@ejemplo.pe");

        Assert.That(resultado.Error, Is.EqualTo(ErrorAutenticacion.CorreoRegistrado));
    }

    [Test]
    public async Task Iniciar_sesion_entra_con_la_empresa_usada_mas_recientemente()
    {
        await RegistrarAsync();
        var usuarioId = _repo.Usuarios[0].Id;
        var antigua = new AccesoEmpresa(1, Guid.NewGuid(), "20601234565", "Antigua S.A.C.", "Emisor", ["comprobantes.ver"]);
        var reciente = new AccesoEmpresa(2, Guid.NewGuid(), "20512345671", "Reciente S.A.C.", "Administrador", ["comprobantes.ver", "seguridad.administrar"]);
        _repo.Accesos.Add((usuarioId, antigua, _reloj.Ahora.AddDays(-5)));
        _repo.Accesos.Add((usuarioId, reciente, _reloj.Ahora.AddDays(-1)));

        var resultado = await _servicio.IniciarSesionAsync(new SolicitudInicioSesion("WILMER@ejemplo.pe", Clave), Navegador);

        Assert.That(resultado.Exito, Is.True);
        Assert.That(resultado.Valor!.Empresa!.RazonSocial, Is.EqualTo("Reciente S.A.C."));
        Assert.That(_emisor.UltimaEmpresa, Is.EqualTo(reciente));
    }

    [Test]
    public async Task Iniciar_sesion_con_correo_inexistente_da_el_mismo_error_que_una_clave_incorrecta()
    {
        await RegistrarAsync();

        var noExiste = await _servicio.IniciarSesionAsync(new SolicitudInicioSesion("otro@ejemplo.pe", Clave), Navegador);
        var claveMala = await _servicio.IniciarSesionAsync(new SolicitudInicioSesion("wilmer@ejemplo.pe", "Otra2027"), Navegador);

        Assert.That(noExiste.Error, Is.EqualTo(ErrorAutenticacion.CredencialesInvalidas));
        Assert.That(claveMala.Error, Is.EqualTo(ErrorAutenticacion.CredencialesInvalidas));
    }

    [Test]
    public async Task Cinco_intentos_fallidos_bloquean_la_cuenta_15_minutos()
    {
        await RegistrarAsync();
        var mala = new SolicitudInicioSesion("wilmer@ejemplo.pe", "Otra2027");
        for (var i = 0; i < 4; i++)
        {
            Assert.That((await _servicio.IniciarSesionAsync(mala, Navegador)).Error, Is.EqualTo(ErrorAutenticacion.CredencialesInvalidas));
        }

        var quinto = await _servicio.IniciarSesionAsync(mala, Navegador);
        var conLaClaveCorrecta = await _servicio.IniciarSesionAsync(new SolicitudInicioSesion("wilmer@ejemplo.pe", Clave), Navegador);
        _reloj.Ahora = _reloj.Ahora.AddMinutes(16);
        var despues = await _servicio.IniciarSesionAsync(new SolicitudInicioSesion("wilmer@ejemplo.pe", Clave), Navegador);

        Assert.Multiple(() =>
        {
            Assert.That(quinto.Error, Is.EqualTo(ErrorAutenticacion.CuentaBloqueada));
            Assert.That(quinto.BloqueadoHasta, Is.EqualTo(_reloj.Ahora.AddMinutes(-16).AddMinutes(15)));
            Assert.That(conLaClaveCorrecta.Error, Is.EqualTo(ErrorAutenticacion.CuentaBloqueada));
            Assert.That(despues.Exito, Is.True);
            Assert.That(_repo.Usuarios[0].IntentosFallidos, Is.Zero);
        });
    }

    [Test]
    public async Task Renovar_cambia_el_token_y_revoca_el_anterior()
    {
        var sesion = (await RegistrarAsync()).Valor!;

        var renovada = await _servicio.RenovarAsync(sesion.TokenRefresco, Navegador);

        Assert.That(renovada.Exito, Is.True);
        Assert.That(renovada.Valor!.TokenRefresco, Is.Not.EqualTo(sesion.TokenRefresco));
        Assert.That(_repo.Tokens.Count(t => t.RevocadoEl is null), Is.EqualTo(1));
    }

    [Test]
    public async Task Reusar_un_token_ya_renovado_cierra_todas_las_sesiones()
    {
        var sesion = (await RegistrarAsync()).Valor!;
        var renovada = (await _servicio.RenovarAsync(sesion.TokenRefresco, Navegador)).Valor!;

        var reuso = await _servicio.RenovarAsync(sesion.TokenRefresco, Navegador);
        var conElNuevo = await _servicio.RenovarAsync(renovada.TokenRefresco, Navegador);

        Assert.That(reuso.Error, Is.EqualTo(ErrorAutenticacion.SesionInvalida));
        Assert.That(conElNuevo.Error, Is.EqualTo(ErrorAutenticacion.SesionInvalida));
        Assert.That(_repo.Tokens.All(t => t.RevocadoEl is not null), Is.True);
    }

    [Test]
    public async Task Renovar_falla_si_el_token_vencio_o_no_existe()
    {
        var sesion = (await RegistrarAsync()).Valor!;
        _reloj.Ahora = _reloj.Ahora.AddDays(8);

        Assert.That((await _servicio.RenovarAsync(sesion.TokenRefresco, Navegador)).Error, Is.EqualTo(ErrorAutenticacion.SesionInvalida));
        Assert.That((await _servicio.RenovarAsync("inventado", Navegador)).Error, Is.EqualTo(ErrorAutenticacion.SesionInvalida));
        Assert.That((await _servicio.RenovarAsync(null, Navegador)).Error, Is.EqualTo(ErrorAutenticacion.SesionInvalida));
    }

    [Test]
    public async Task Cerrar_sesion_revoca_el_token()
    {
        var sesion = (await RegistrarAsync()).Valor!;

        await _servicio.CerrarSesionAsync(sesion.TokenRefresco);

        Assert.That((await _servicio.RenovarAsync(sesion.TokenRefresco, Navegador)).Exito, Is.False);
    }

    [Test]
    public async Task Cambiar_empresa_solo_a_una_del_usuario_y_la_marca_como_reciente()
    {
        var sesion = (await RegistrarAsync()).Valor!;
        var usuarioId = _repo.Usuarios[0].Id;
        var propia = new AccesoEmpresa(5, Guid.NewGuid(), "20601234565", "Propia S.A.C.", "Administrador", ["seguridad.administrar"]);
        _repo.Accesos.Add((usuarioId, propia, null));

        var ajena = await _servicio.CambiarEmpresaAsync(sesion.TokenRefresco, Guid.NewGuid(), Navegador);
        var cambio = await _servicio.CambiarEmpresaAsync(sesion.TokenRefresco, propia.IdPublico, Navegador);
        var renovada = await _servicio.RenovarAsync(cambio.Valor!.TokenRefresco, Navegador);

        Assert.Multiple(() =>
        {
            Assert.That(ajena.Error, Is.EqualTo(ErrorAutenticacion.EmpresaNoPermitida));
            Assert.That(cambio.Valor.Empresa!.IdPublico, Is.EqualTo(propia.IdPublico));
            Assert.That(_repo.Accesos.Single().UltimoUso, Is.EqualTo(_reloj.Ahora));
            // La renovación conserva la empresa de la sesión.
            Assert.That(renovada.Valor!.Empresa!.IdPublico, Is.EqualTo(propia.IdPublico));
        });
    }
}